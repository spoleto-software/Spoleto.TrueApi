using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Подпись документа СУЗ: тело запроса «documents/sign».
    /// </summary>
    internal sealed class OmsSignDocumentModel
    {
        /// <summary>
        /// Идентификатор документа.
        /// </summary>
        [JsonPropertyName("docId")]
        public string? DocumentId { get; set; }

        /// <summary>
        /// Откреплённая подпись документа в base64.
        /// </summary>
        [JsonPropertyName("signature")]
        public string? Signature { get; set; }
    }

    /// <summary>
    /// Ответ СУЗ на подпись документа.
    /// </summary>
    internal sealed class OmsSignResultModel
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }
}
