using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Коды маркировки, выданные СУЗ по заказу.
    /// </summary>
    public class OmsCisInfoModel
    {
        /// <summary>
        /// Идентификатор СУЗ.
        /// </summary>
        [JsonPropertyName("omsId")]
        public string? OmsId { get; set; }

        /// <summary>
        /// Коды маркировки.
        /// </summary>
        [JsonPropertyName("codes")]
        public List<string> Codes { get; set; } = [];

        /// <summary>
        /// Идентификатор блока кодов: передаётся в <see cref="OmsCisOrderSearchInfoModel.LastBlockId"/> следующего запроса.
        /// </summary>
        [JsonPropertyName("blockId")]
        public string? BlockId { get; set; }

        public override string? ToString() => BlockId;
    }
}
