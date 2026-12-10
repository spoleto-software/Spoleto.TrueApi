using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using CIS.Cryptography;
using Spoleto.RestClient;
using Spoleto.TrueApi.Auth.Clients;
using Spoleto.TrueApi.Auth.Extensions;
using Spoleto.TrueApi.Auth.Helpers;
using Spoleto.TrueApi.Auth.Models;
using Spoleto.TrueApi.Auth.Models.Options;

namespace Spoleto.TrueApi.Auth.Providers
{
    /// <summary>
    /// Токен аутентификации в СУЗ через True API (раздел 11.1): ключ - «/auth/key», токен - «/auth/simpleSignIn/{omsConnection}».
    /// </summary>
    /// <remarks>
    /// <para>
    /// Это токен СУЗ, а не токен методов True API, поэтому провайдер отдельный от <see cref="TrueApiTokenProvider"/>.
    /// </para>
    /// <para>
    /// Токены хранятся отдельно для каждых настроек (адрес, сертификат, соединение, ИНН), пока не истекли. Поэтому одного
    /// экземпляра хватает на все организации: настройки организации передаются в каждом вызове, держать провайдер на сертификат не нужно.
    /// Каждый новый токен - это подпись в КриптоПро.
    /// </para>
    /// </remarks>
    public class TrueApiOmsTokenProvider : ITrueApiOmsTokenProvider, IDisposable
    {
        /// <summary>
        /// Срок действия токена по описанию метода.
        /// </summary>
        public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(10);

        /// <summary>
        /// Токен обновляется раньше срока: запрос в СУЗ не должен уйти с токеном на исходе.
        /// </summary>
        private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(10);

        private readonly HttpClient _httpClient;
        private readonly bool _disposeHttpClient;

        // Запросы самого токена идут без токена: у клиента нет аутентификатора.
        private readonly TrueApiRestClient _restClient;

        private readonly ConcurrentDictionary<TrueApiOmsTokenProviderOption, TokenEntry> _tokens = new();

        public TrueApiOmsTokenProvider() : this(new HttpClient(), true)
        {
            _httpClient.ConfigureHttpClient();
        }

        public TrueApiOmsTokenProvider(HttpClient httpClient, bool disposeHttpClient)
        {
            _httpClient = httpClient;
            _disposeHttpClient = disposeHttpClient;
            _restClient = new TrueApiRestClient(httpClient);
        }

        #region IDisposable
        bool _disposed;

        protected virtual void Dispose(bool disposing)
        {
            if (disposing && !_disposed)
            {
                _disposed = true;
                foreach (var entry in _tokens.Values)
                {
                    entry.Lock.Dispose();
                }

                _tokens.Clear();

                _restClient.Dispose();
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

        public async Task<OmsTokenModel> GetTokenAsync(TrueApiOmsTokenProviderOption settings)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentException.ThrowIfNullOrEmpty(settings.ServiceUrl, nameof(settings.ServiceUrl));
            ArgumentException.ThrowIfNullOrEmpty(settings.OmsConnection, nameof(settings.OmsConnection));

            var entry = _tokens.GetOrAdd(settings, _ => new TokenEntry());
            if (TryGetValidToken(entry, out var cachedToken))
            {
                return cachedToken;
            }

            await entry.Lock.WaitAsync().ConfigureAwait(false);
            try
            {
                // Пока ждали, токен мог получить параллельный запрос с теми же настройками.
                if (TryGetValidToken(entry, out cachedToken))
                {
                    return cachedToken;
                }

                var token = await RequestTokenAsync(settings).ConfigureAwait(false);
                entry.Token = token;

                return token.Token;
            }
            finally
            {
                entry.Lock.Release();
            }
        }

        public void SetTokenExpired()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            foreach (var entry in _tokens.Values)
            {
                entry.Token = null;
            }
        }

        public void SetTokenExpired(TrueApiOmsTokenProviderOption settings)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(settings);

            if (_tokens.TryGetValue(settings, out var entry))
            {
                entry.Token = null;
            }
        }

        private bool TryGetValidToken(TokenEntry entry, [NotNullWhen(true)] out OmsTokenModel? token)
        {
            var cachedToken = entry.Token;
            token = cachedToken != null && GetUtcNow() < cachedToken.RefreshTime ? cachedToken.Token : null;

            return token != null;
        }

        private async Task<CachedToken> RequestTokenAsync(TrueApiOmsTokenProviderOption settings)
        {
            // Срок считается от начала запроса: так токен заведомо не переживёт свой срок.
            var requestTime = GetUtcNow();

            var authKey = await TrueApiAuthHelper.GetAuthKeyAsync(_restClient, settings.ServiceUrl).ConfigureAwait(false);

            var requestModel = new OmsTokenRequest
            {
                Uuid = authKey.Uuid,
                Data = SignAttached(TrueApiAuthHelper.GetDataToSign(authKey), settings.CertificateThumbprint),
                Inn = string.IsNullOrEmpty(settings.Inn) ? null : settings.Inn
            };

            var signInUri = new Uri(UriHelper.UrlCombine(settings.ServiceUrl, $"/api/v3/true-api/auth/simpleSignIn/{Uri.EscapeDataString(settings.OmsConnection)}"));
            var signInRequest = TrueApiRestClient.CreateRequest(RestHttpMethod.Post, signInUri, TrueApiAuthHelper.CreateJsonContent(requestModel));
            var token = await TrueApiAuthHelper.InvokeAsync<OmsTokenModel>(_restClient, signInRequest).ConfigureAwait(false);
            if (string.IsNullOrEmpty(token?.Token))
            {
                var error = new TrueApiErrorModel { ErrorMessage = token?.ErrorMessage, Description = token?.Description }.ToString();
                throw new InvalidDataException($"True API не вернул токен СУЗ для соединения {settings.OmsConnection}{(string.IsNullOrEmpty(error) ? "." : $": {error}")}");
            }

            return new CachedToken(token, requestTime + TokenLifetime - RefreshMargin);
        }

        /// <summary>
        /// Присоединённая подпись данных ключа сертификатом из настроек.
        /// </summary>
        /// <param name="base64Data">Данные ключа в base64.</param>
        /// <param name="certificateThumbprint">Отпечаток сертификата.</param>
        protected virtual string SignAttached(string base64Data, string certificateThumbprint)
            => CryptographyHelper.SignBase64Data(base64Data, thumbprint: certificateThumbprint);

        /// <summary>
        /// Текущее время для срока токена. Тесты подменяют его, чтобы проверить срок без ожидания.
        /// </summary>
        protected virtual DateTime GetUtcNow() => DateTime.UtcNow;

        /// <summary>
        /// Токен и время, с которого его пора обновить. Неизменяемый: токен и срок читаются вместе одной ссылкой, без блокировки.
        /// </summary>
        private sealed record CachedToken(OmsTokenModel Token, DateTime RefreshTime);

        /// <summary>
        /// Токен одних настроек и блокировка, под которой он запрашивается.
        /// </summary>
        private sealed class TokenEntry
        {
            private volatile CachedToken? _token;

            public SemaphoreSlim Lock { get; } = new(1, 1);

            public CachedToken? Token
            {
                get => _token;
                set => _token = value;
            }
        }
    }
}
