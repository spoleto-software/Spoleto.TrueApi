using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Запрос кодов маркировки по заказу СУЗ.
    /// </summary>
    public class OmsCisOrderSearchInfoModel
    {
        /// <summary>
        /// Идентификатор заказа.
        /// </summary>
        [JsonPropertyName("orderId")]
        [Required]
        public string? OrderId { get; set; }

        /// <summary>
        /// GTIN товара, по которому запрашиваются коды. В запрос уходит <see cref="GtinString"/>.
        /// </summary>
        [JsonIgnore]
        [Required]
        public long Gtin { get; set; }

        /// <summary>
        /// GTIN товара: 14 цифр с ведущими нулями.
        /// </summary>
        [JsonPropertyName("gtin")]
        public string GtinString
        {
            get => Gtin.ToString("D14");
            set => Gtin = long.TryParse(value, out var gtin) ? gtin : throw new ArgumentException($"GTIN должен состоять из цифр: «{value}».", nameof(GtinString));
        }

        /// <summary>
        /// Количество запрашиваемых кодов.
        /// </summary>
        [JsonPropertyName("quantity")]
        [Required]
        public int Quantity { get; set; }

        /// <summary>
        /// Идентификатор блока кодов из предыдущего запроса. При первом запросе - 0 или не указывается.
        /// </summary>
        [JsonPropertyName("lastBlockId")]
        public string? LastBlockId { get; set; }

        public override string? ToString() => OrderId;
    }
}
