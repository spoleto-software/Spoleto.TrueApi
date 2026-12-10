using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Ответ СУЗ на создание заказа на эмиссию кодов маркировки.
    /// </summary>
    public class OmsCisOrderCreatingResultModel
    {
        /// <summary>
        /// Идентификатор СУЗ.
        /// </summary>
        [JsonPropertyName("omsId")]
        public string? OmsId { get; set; }

        /// <summary>
        /// Идентификатор заказа.
        /// </summary>
        [JsonPropertyName("orderId")]
        public string? OrderId { get; set; }

        /// <summary>
        /// Время планируемого выполнения заказа в миллисекундах.
        /// </summary>
        [JsonPropertyName("expectedCompleteTimestamp")]
        public long ExpectedCompleteTimestamp { get; set; }

        public override string? ToString() => OrderId;
    }
}
