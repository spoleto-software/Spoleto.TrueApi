namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Способ изготовления: значение для <see cref="OmsAdditionalAttributeOrderModel.MarkingCodeGenerationMethod"/>.
    /// </summary>
    public enum OmsCreateMethodType
    {
        /// <summary>
        /// Самостоятельно.
        /// </summary>
        SELF_MADE,

        /// <summary>
        /// ЦЭМ.
        /// </summary>
        CEM,

        /// <summary>
        /// Контрактное производство.
        /// </summary>
        CM,

        /// <summary>
        /// Логистический склад.
        /// </summary>
        CL,

        /// <summary>
        /// Комиссионная площадка.
        /// </summary>
        CA
    }
}
