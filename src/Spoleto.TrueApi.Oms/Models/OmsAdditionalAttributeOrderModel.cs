using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Дополнительные атрибуты заказа СУЗ.
    /// </summary>
    public class OmsAdditionalAttributeOrderModel
    {
        /// <summary>
        /// Контактное лицо.
        /// </summary>
        [JsonPropertyName("contactPerson")]
        [Required]
        public string? Contact { get; set; }

        /// <summary>
        /// Способ выпуска в оборот, значение из <see cref="OmsReleaseMethodType"/>.
        /// </summary>
        [JsonPropertyName("releaseMethodType")]
        [Required]
        public string? ReleaseMethod { get; set; }

        /// <summary>
        /// Способ изготовления, значение из <see cref="OmsCreateMethodType"/>.
        /// </summary>
        [JsonPropertyName("createMethodType")]
        [Required]
        public string? MarkingCodeGenerationMethod { get; set; }
    }
}
