using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Заказ на эмиссию кодов маркировки в СУЗ.
    /// </summary>
    public class OmsCisOrderCreatingModel
    {
        /// <summary>
        /// Товарная группа.
        /// </summary>
        [JsonPropertyName("productGroup")]
        [Required]
        public string? ProductGroup { get; set; }

        /// <summary>
        /// Товары.
        /// </summary>
        [JsonPropertyName("products")]
        [Required]
        public List<OmsCisOrderProductCreatingModel> Products { get; set; } = [];

        /// <summary>
        /// Идентификатор сервис-провайдера.
        /// </summary>
        [JsonPropertyName("serviceProviderId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ServiceProviderId { get; set; }

        /// <summary>
        /// Дополнительные атрибуты заказа.
        /// </summary>
        [JsonPropertyName("attributes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public OmsAdditionalAttributeOrderModel? AdditionalAttributeOrderModel { get; set; }
    }
}
