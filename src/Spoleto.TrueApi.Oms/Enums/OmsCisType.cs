using System.Text.Json.Serialization;

namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Тип кода маркировки в заказе СУЗ.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OmsCisType
    {
        /// <summary>
        /// Единица товара.
        /// </summary>
        UNIT,

        /// <summary>
        /// Комплект.
        /// </summary>
        BUNDLE,

        /// <summary>
        /// Групповая потребительская упаковка.
        /// </summary>
        GROUP,

        /// <summary>
        /// Набор.
        /// </summary>
        /// <remarks>
        /// Используется для товарных групп «Предметы одежды, белье постельное, столовое, туалетное и кухонное»,
        /// «Духи и туалетная вода» и «Фотокамеры (кроме кинокамер), фотовспышки и лампы-вспышки».
        /// </remarks>
        SET
    }
}
