using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Товар в заказе на эмиссию кодов маркировки в СУЗ.
    /// </summary>
    public class OmsCisOrderProductCreatingModel
    {
        private List<string>? _serialNumbers;

        /// <summary>
        /// Код товара (GTIN).
        /// </summary>
        /// <remarks>
        /// В запрос уходит <see cref="GtinString"/>: 14 цифр с ведущими нулями.
        /// </remarks>
        [JsonIgnore]
        [Required]
        public long Gtin { get; set; }

        /// <summary>
        /// Код товара (GTIN): 14 цифр с ведущими нулями.
        /// </summary>
        [JsonPropertyName("gtin")]
        public string GtinString
        {
            get => Gtin.ToString("D14");
            set => Gtin = long.TryParse(value, out var gtin) ? gtin : throw new ArgumentException($"GTIN должен состоять из цифр: «{value}».", nameof(GtinString));
        }

        /// <summary>
        /// Количество кодов маркировки.
        /// </summary>
        [JsonPropertyName("quantity")]
        [Required]
        public int Quantity { get; set; }

        /// <summary>
        /// Способ формирования индивидуального серийного номера.
        /// </summary>
        [JsonPropertyName("serialNumberType")]
        [Required]
        public OmsSerialNumberType SerialNumberGenerationType { get; set; }

        /// <summary>
        /// Серийные номера. Уходят в запрос только при <see cref="OmsSerialNumberType.SELF_MADE"/>.
        /// </summary>
        [JsonPropertyName("serialNumbers")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? SerialNumbers
        {
            get => SerialNumberGenerationType == OmsSerialNumberType.SELF_MADE ? _serialNumbers : null;
            set => _serialNumbers = value;
        }

        /// <summary>
        /// Шаблон кода маркировки. В запрос уходит числом в <see cref="TemplateTypeId"/>.
        /// </summary>
        [JsonIgnore]
        public OmsTemplateType TemplateType { get; set; } = OmsTemplateType.lp;

        /// <summary>
        /// Идентификатор шаблона кода маркировки.
        /// </summary>
        [JsonPropertyName("templateId")]
        [Required]
        public int TemplateTypeId
        {
            get => (int)TemplateType;
            set => TemplateType = (OmsTemplateType)value;
        }

        /// <summary>
        /// Идентификатор шаблона этикетки.
        /// </summary>
        [JsonPropertyName("stickerId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? StickerId { get; set; }

        /// <summary>
        /// Тип кода маркировки.
        /// </summary>
        [JsonPropertyName("cisType")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [Required]
        public OmsCisType? CisType { get; set; }

        /// <summary>
        /// ИНН/УНБ (или аналог) экспортёра.
        /// </summary>
        /// <remarks>
        /// Обязателен, если способ выпуска в оборот - <see cref="OmsReleaseMethodType.CROSSBORDER"/>.
        /// </remarks>
        [JsonPropertyName("exporterTaxpayerId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExporterTaxpayerId { get; set; }
    }
}
