using System.Text.Json;
using CIS.Cryptography;
using Spoleto.Common;
using Spoleto.Common.Helpers;
using Spoleto.RestClient;
using Spoleto.TrueApi.Auth.Clients;
using Spoleto.TrueApi.Auth.Providers;
using Spoleto.TrueApi.Oms.Extensions;
using Spoleto.TrueApi.Oms.Helpers;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Провайдер СУЗ (Станции управления заказами, OMS - Order Management Station).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Токен СУЗ выдаёт True API (<see cref="ITrueApiOmsTokenProvider"/>), в запрос он уходит заголовком «clientToken».
    /// Тело запроса подписывается откреплённой подписью сертификата организации, подпись уходит заголовком «X-Signature».
    /// </para>
    /// <para>
    /// Если СУЗ ответила, что токен истёк, клиент сбрасывает токен этой организации и повторяет запрос с новым один раз,
    /// как у провайдеров True API после 401. Подпись тела при повторе та же: тело не меняется, а подпись - это обращение к КриптоПро.
    /// </para>
    /// <para>
    /// Неуспешный ответ - <see cref="HttpRequestException"/> с кодом ответа, текст - ошибки СУЗ.
    /// Провайдер ничего не пишет в лог: ошибку записывает тот, кто её обработал.
    /// </para>
    /// </remarks>
    public class OmsProvider : IOmsProvider, IDisposable
    {
        private const string SignatureHeader = "X-Signature";

        private readonly HttpClient _httpClient;
        private readonly bool _disposeHttpClient;
        private readonly ITrueApiOmsTokenProvider _tokenProvider;
        private readonly bool _disposeTokenProvider;

        public OmsProvider() : this(new HttpClient(), true)
        {
            _httpClient.ConfigureHttpClient();
        }

        public OmsProvider(HttpClient httpClient, bool disposeHttpClient)
            : this(httpClient, disposeHttpClient, new TrueApiOmsTokenProvider(httpClient, false), true)
        {
        }

        /// <param name="httpClient">Клиент HTTP.</param>
        /// <param name="disposeHttpClient">Освободить клиент HTTP вместе с провайдером.</param>
        /// <param name="tokenProvider">Провайдер токенов СУЗ. Один на приложение: он хранит токены всех организаций.</param>
        public OmsProvider(HttpClient httpClient, bool disposeHttpClient, ITrueApiOmsTokenProvider tokenProvider)
            : this(httpClient, disposeHttpClient, tokenProvider, false)
        {
        }

        private OmsProvider(HttpClient httpClient, bool disposeHttpClient, ITrueApiOmsTokenProvider tokenProvider, bool disposeTokenProvider)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _disposeHttpClient = disposeHttpClient;
            _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
            _disposeTokenProvider = disposeTokenProvider;
        }

        #region IDisposable
        bool _disposed;

        protected virtual void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                if (_disposeTokenProvider && _tokenProvider is IDisposable tokenProvider)
                {
                    tokenProvider.Dispose();
                }

                if (_disposeHttpClient)
                {
                    _httpClient.Dispose();
                }
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        #endregion

        public async Task<OmsCisOrderCreatingResultModel> CreateCisOrderAsync(OmsProviderOption settings, OmsCisOrderCreatingModel cisOrderCreatingModel)
        {
            ArgumentNullException.ThrowIfNull(cisOrderCreatingModel);

            var uri = CreateUri(settings, "order");

            return await InvokeAsync<OmsCisOrderCreatingResultModel>(settings, RestHttpMethod.Post, uri, JsonHelper.ToJson(cisOrderCreatingModel)).ConfigureAwait(false);
        }

        public async Task<OmsCisInfoModel> GetCisInfoAsync(OmsProviderOption settings, OmsCisOrderSearchInfoModel searchInfoModel)
        {
            ArgumentNullException.ThrowIfNull(searchInfoModel);

            var uri = CreateUri(settings, "codes", HttpHelper.ToQueryString(searchInfoModel));

            return await InvokeAsync<OmsCisInfoModel>(settings, RestHttpMethod.Get, uri).ConfigureAwait(false);
        }

        public async Task<bool> SignAsync(OmsProviderOption settings, Guid docId, string docJsonContent)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrEmpty(docJsonContent);

            var uri = CreateUri(settings, "documents/sign");

            var signDocumentModel = new OmsSignDocumentModel
            {
                DocumentId = docId.ToString(),
                Signature = SignDetached(ToBase64(docJsonContent), settings.CertificateThumbprint)
            };

            var result = await InvokeAsync<OmsSignResultModel>(settings, RestHttpMethod.Post, uri, JsonHelper.ToJson(signDocumentModel)).ConfigureAwait(false);

            return result.Success;
        }

        /// <summary>
        /// Адрес метода СУЗ: адрес API, путь метода, omsId и параметры запроса.
        /// </summary>
        private static Uri CreateUri(OmsProviderOption settings, string path, string? query = null)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrEmpty(settings.ServiceUrl, nameof(settings.ServiceUrl));
            ArgumentException.ThrowIfNullOrEmpty(settings.OmsId, nameof(settings.OmsId));
            ArgumentNullException.ThrowIfNull(settings.TokenOption, nameof(settings.TokenOption));

            var queryString = $"omsId={Uri.EscapeDataString(settings.OmsId)}";
            if (!string.IsNullOrEmpty(query))
            {
                queryString += "&" + query.TrimStart('?', '&');
            }

            return new Uri($"{UriHelper.UrlCombine(settings.ServiceUrl, path)}?{queryString}");
        }

        /// <summary>
        /// Клиент на вызов: токен берётся по настройкам вызова. Ошибки и повтор запроса на истёкший токен - в <see cref="OmsRestClient"/> и <see cref="OmsAuthenticator"/>.
        /// </summary>
        private OmsRestClient CreateRestClient(OmsProviderOption settings)
            => new(_httpClient, new OmsAuthenticator(_tokenProvider, settings.TokenOption));

        private async Task<T> InvokeAsync<T>(OmsProviderOption settings, RestHttpMethod method, Uri uri, string? requestJsonContent = null)
        {
            using var restClient = CreateRestClient(settings);

            var content = requestJsonContent == null ? null : new StringContent(requestJsonContent, DefaultSettings.Encoding, DefaultSettings.ContentType);
            var request = TrueApiRestClient.CreateRequest(method, uri, content);
            if (requestJsonContent != null)
            {
                request.Headers[SignatureHeader] = SignDetached(ToBase64(requestJsonContent), settings.CertificateThumbprint);
            }

            var response = await restClient.ExecuteAsStringAsync(request).ConfigureAwait(false);

            try
            {
                return JsonHelper.FromJson<T>(response.Content) ?? throw new JsonException("Пустой ответ.");
            }
            catch (JsonException ex)
            {
                // Тот же тип, что у TrueApiOmsTokenProvider на ответ без токена: ответ получен, но разобрать его нельзя.
                throw new InvalidDataException($"СУЗ вернула ответ, который не разбирается как {typeof(T).Name}: {Truncate(response.Content)}", ex);
            }
        }

        /// <summary>
        /// Начало ответа для текста ошибки: страница прокси может быть большой.
        /// </summary>
        private static string Truncate(string? content)
            => string.IsNullOrEmpty(content) ? "пустой ответ" : content.Length <= MaxContentInMessage ? content : content[..MaxContentInMessage] + "...";

        private const int MaxContentInMessage = 1000;

        private static string ToBase64(string value) => Convert.ToBase64String(DefaultSettings.Encoding.GetBytes(value));

        /// <summary>
        /// Откреплённая подпись данных сертификатом организации.
        /// </summary>
        /// <param name="base64Data">Данные в base64.</param>
        /// <param name="certificateThumbprint">Отпечаток сертификата.</param>
        protected virtual string SignDetached(string base64Data, string certificateThumbprint)
            => CryptographyHelper.SignBase64Data(base64Data, detached: true, thumbprint: certificateThumbprint);
    }
}
