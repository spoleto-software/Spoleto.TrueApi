using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Ответ СУЗ с ошибкой.
    /// </summary>
    internal sealed class OmsErrorModel
    {
        /// <summary>
        /// Ошибки в полях запроса.
        /// </summary>
        [JsonPropertyName("fieldErrors")]
        public List<OmsFieldErrorModel>? FieldErrors { get; set; }

        /// <summary>
        /// Общие ошибки.
        /// </summary>
        [JsonPropertyName("globalErrors")]
        public List<OmsGlobalErrorModel>? GlobalErrors { get; set; }

        /// <summary>
        /// Результат выполнения запроса.
        /// </summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>
        /// Есть хотя бы одна ошибка.
        /// </summary>
        [JsonIgnore]
        public bool HasErrors => FieldErrors?.Count > 0 || GlobalErrors?.Count > 0;

        /// <summary>
        /// Среди общих ошибок есть ошибка с этим кодом.
        /// </summary>
        public bool HasErrorCode(int errorCode) => GlobalErrors?.Any(x => x.ErrorCode == errorCode) == true;

        /// <summary>
        /// Ошибки через «; »: сначала ошибки полей, потом общие.
        /// </summary>
        public override string ToString()
            => string.Join("; ", (FieldErrors ?? []).Select(x => x.ToString()).Concat((GlobalErrors ?? []).Select(x => x.ToString())));
    }

    /// <summary>
    /// Общая ошибка СУЗ.
    /// </summary>
    internal sealed class OmsGlobalErrorModel
    {
        /// <summary>
        /// Описание ошибки.
        /// </summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        /// <summary>
        /// Код ошибки.
        /// </summary>
        [JsonPropertyName("errorCode")]
        public int ErrorCode { get; set; }

        public override string ToString() => $"{ErrorCode}: {Error}";
    }

    /// <summary>
    /// Ошибка в поле запроса к СУЗ.
    /// </summary>
    internal sealed class OmsFieldErrorModel
    {
        /// <summary>
        /// Описание ошибки.
        /// </summary>
        [JsonPropertyName("fieldError")]
        public string? FieldError { get; set; }

        /// <summary>
        /// Имя поля.
        /// </summary>
        [JsonPropertyName("fieldName")]
        public string? FieldName { get; set; }

        public override string ToString() => $"{FieldName}: {FieldError}";
    }
}
