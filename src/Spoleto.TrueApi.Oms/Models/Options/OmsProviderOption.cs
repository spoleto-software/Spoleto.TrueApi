using Spoleto.TrueApi.Auth.Models.Options;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Настройки СУЗ (Станции управления заказами) для одной организации.
    /// </summary>
    /// <remarks>
    /// Настройки передаются в каждом вызове <see cref="IOmsProvider"/>, поэтому одного провайдера хватает на все организации.
    /// </remarks>
    /// <param name="ServiceUrl">Адрес API СУЗ.</param>
    /// <param name="OmsId">Идентификатор СУЗ организации.</param>
    /// <param name="TokenOption">Получение токена СУЗ через True API: сертификат организации и её идентификатор соединения.
    /// Этим же сертификатом подписываются запросы.</param>
    public record OmsProviderOption(string ServiceUrl, string OmsId, TrueApiOmsTokenProviderOption TokenOption)
    {
        /// <summary>
        /// Отпечаток сертификата, которым подписываются запросы и данные для токена.
        /// </summary>
        public string CertificateThumbprint => TokenOption.CertificateThumbprint;
    }
}
