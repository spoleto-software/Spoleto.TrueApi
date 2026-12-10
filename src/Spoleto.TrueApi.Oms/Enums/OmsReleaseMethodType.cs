namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Способ выпуска товаров в оборот: значение для <see cref="OmsAdditionalAttributeOrderModel.ReleaseMethod"/>.
    /// </summary>
    public enum OmsReleaseMethodType
    {
        /// <summary>
        /// Производство в РФ.
        /// </summary>
        PRODUCTION,

        /// <summary>
        /// Ввезён в РФ (импорт).
        /// </summary>
        IMPORT,

        /// <summary>
        /// Маркировка остатков.
        /// </summary>
        /// <remarks>
        /// Только для товарных групп «Шины и покрышки пневматические резиновые новые», «Фотокамеры (кроме кинокамер), фотовспышки и лампы-вспышки»,
        /// «Альтернативная табачная продукция», «Предметы одежды, белье постельное, столовое, туалетное и кухонное».
        /// </remarks>
        REMAINS,

        /// <summary>
        /// Ввезён в РФ из стран ЕАЭС. Только для операторов ЕАЭС.
        /// </summary>
        CROSSBORDER,

        /// <summary>
        /// Перемаркировка.
        /// </summary>
        REMARK
    }
}
