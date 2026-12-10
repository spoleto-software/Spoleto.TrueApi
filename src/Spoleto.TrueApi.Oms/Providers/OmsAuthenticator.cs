using Spoleto.RestClient;
using Spoleto.RestClient.Authentication;
using Spoleto.TrueApi.Auth.Models.Options;
using Spoleto.TrueApi.Auth.Providers;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Токен СУЗ для запросов <see cref="OmsRestClient"/>: токен берётся у <see cref="ITrueApiOmsTokenProvider"/> по настройкам вызова
    /// и уходит заголовком «clientToken».
    /// </summary>
    /// <remarks>
    /// Токен хранит провайдер токенов, а аутентификатор только передаёт его в запрос, как <see cref="Auth.Clients.TrueApiAuthenticator"/>.
    /// СУЗ сообщает об истёкшем токене не кодом 401, а ошибкой <see cref="TokenExpiredErrorCode"/> в теле ответа. На неё клиент сбрасывает
    /// токен этой организации и повторяет запрос с новым один раз, повторная такая же ошибка становится исключением.
    /// </remarks>
    internal sealed class OmsAuthenticator : IDynamicAuthenticator
    {
        /// <summary>
        /// Время действия маркера безопасности (токена) истекло.
        /// </summary>
        public const int TokenExpiredErrorCode = 1160;

        private const string TokenHeader = "clientToken";

        private readonly ITrueApiOmsTokenProvider _tokenProvider;
        private readonly TrueApiOmsTokenProviderOption _settings;

        /// <param name="tokenProvider">Провайдер токенов.</param>
        /// <param name="settings">Настройки, по которым запрашивается токен.</param>
        public OmsAuthenticator(ITrueApiOmsTokenProvider tokenProvider, TrueApiOmsTokenProviderOption settings)
        {
            _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <inheritdoc />
        public async Task Authenticate(IRestClient client, HttpRequestMessage request)
        {
            var token = await _tokenProvider.GetTokenAsync(_settings).ConfigureAwait(false);
            request.Headers.TryAddWithoutValidation(TokenHeader, token.Token);
        }

        /// <inheritdoc />
        public async Task<bool> IsExpired(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode
                || response.Content.Headers.ContentType?.MediaType != Common.ContentTypes.ApplicationJson)
            {
                return false;
            }

            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            return OmsRestClient.ReadError(content)?.HasErrorCode(TokenExpiredErrorCode) == true;
        }

        /// <inheritdoc />
        public void SetExpired() => _tokenProvider.SetTokenExpired(_settings);

        /// <summary>
        /// Токен остаётся у провайдера токенов: освобождать нечего.
        /// </summary>
        public void Dispose()
        {
        }
    }
}
