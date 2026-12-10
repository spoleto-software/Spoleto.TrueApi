using System.Text.Json;
using Spoleto.Common.Helpers;
using Spoleto.RestClient;
using Spoleto.RestClient.Authentication;
using Spoleto.TrueApi.Auth.Clients;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// REST-клиент СУЗ: к ошибкам <see cref="TrueApiRestClient"/> добавляется формат ошибок СУЗ.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Неуспешный ответ - <see cref="HttpRequestException"/> с кодом ответа, как у True API. Если СУЗ ответила ошибками в своём формате
    /// («fieldErrors», «globalErrors»), текст исключения - эти ошибки через «; », например, «gtin: не найден; 1300: Заказ не найден».
    /// Любой другой ответ (страница прокси, ошибка шлюза, ответ без типа содержимого) обрабатывается как в <see cref="TrueApiRestClient"/>.
    /// </para>
    /// <para>
    /// Клиент создаётся на вызов: аутентификатор задаётся на весь клиент, а настройки организации, а с ними и токен, у каждого вызова свои.
    /// </para>
    /// </remarks>
    internal sealed class OmsRestClient(HttpClient httpClient, IAuthenticator? authenticator = null) : TrueApiRestClient(httpClient, authenticator)
    {
        protected override Exception CreateException(IRestResponse restResponse, string? content)
        {
            if (restResponse.ContentType == Common.ContentTypes.ApplicationJson)
            {
                var error = ReadError(content);
                if (error?.HasErrors == true)
                {
                    return new HttpRequestException(error.ToString(), null, restResponse.StatusCode);
                }
            }

            return base.CreateException(restResponse, content);
        }

        /// <summary>
        /// Ошибки СУЗ из ответа, или <see langword="null"/>, если ответ не в формате СУЗ.
        /// </summary>
        public static OmsErrorModel? ReadError(string? json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                return JsonHelper.FromJson<OmsErrorModel>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
