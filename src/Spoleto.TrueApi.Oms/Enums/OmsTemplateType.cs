namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Шаблон кода маркировки: значение уходит числом в <see cref="OmsCisOrderProductCreatingModel.TemplateTypeId"/>.
    /// </summary>
    public enum OmsTemplateType
    {
        /// <summary>
        /// Обувные товары: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        shoes = 1,

        /// <summary>
        /// Табачная продукция (блоки): 01 + GTIN + 21 + SERIAL (7 символов) + 8003 (6 символов).
        /// </summary>
        tobaccoBlocks = 3,

        /// <summary>
        /// Табачная продукция (пачки): GTIN + SERIAL (7 символов) + МРЦ.
        /// </summary>
        tobaccoPacks = 4,

        /// <summary>
        /// Лекарственные препараты для медицинского применения: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        medinices = 5,

        /// <summary>
        /// Молочная продукция: 01 + GTIN + 21 + SERIAL (13 символов), со сроком годности или без.
        /// </summary>
        milk = 6,

        /// <summary>
        /// Шины и покрышки пневматические резиновые новые: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        tires = 7,

        /// <summary>
        /// Фотокамеры (кроме кинокамер), фотовспышки и лампы-вспышки: 01 + GTIN + 21 + SERIAL (20 символов).
        /// </summary>
        electronics = 8,

        /// <summary>
        /// Духи и туалетная вода: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        perfumery = 9,

        /// <summary>
        /// Предметы одежды, белье постельное, столовое, туалетное и кухонное: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        lp = 10,

        /// <summary>
        /// Велосипеды и велосипедные рамы: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        bicycle = 11,

        /// <summary>
        /// Кресла-коляски: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        wheelchairs = 12,

        /// <summary>
        /// Альтернативная табачная продукция (GS1): 01 + GTIN + 21 + SERIAL (7 символов).
        /// </summary>
        otp = 14,

        /// <summary>
        /// Альтернативная табачная продукция (не GS1): GTIN + SERIAL (7 символов) + МРЦ.
        /// </summary>
        otpNonGs1 = 15,

        /// <summary>
        /// Упакованная вода: 01 + GTIN + 21 + SERIAL (13 символов).
        /// </summary>
        water = 16,

        /// <summary>
        /// Натуральный мех.
        /// </summary>
        furslp = 85
    }
}
