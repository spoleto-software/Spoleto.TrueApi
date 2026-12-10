namespace Spoleto.TrueApi.Oms
{
    /// <summary>
    /// Провайдер СУЗ (Станции управления заказами, OMS - Order Management Station).
    /// </summary>
    /// <remarks>
    /// Настройки организации передаются в каждом вызове: один провайдер обслуживает все организации, токены он хранит для каждой отдельно.
    /// </remarks>
    public interface IOmsProvider
    {
        /// <summary>
        /// Создать заказ на эмиссию кодов маркировки.
        /// </summary>
        /// <param name="settings">Настройки СУЗ организации.</param>
        /// <param name="cisOrderCreatingModel">Заказ.</param>
        /// <returns>Созданный заказ.</returns>
        OmsCisOrderCreatingResultModel CreateCisOrder(OmsProviderOption settings, OmsCisOrderCreatingModel cisOrderCreatingModel)
            => CreateCisOrderAsync(settings, cisOrderCreatingModel).GetAwaiter().GetResult();//https://docs.microsoft.com/en-us/archive/msdn-magazine/2015/july/async-programming-brownfield-async-development#the-blocking-hack

        /// <inheritdoc cref="CreateCisOrder"/>
        Task<OmsCisOrderCreatingResultModel> CreateCisOrderAsync(OmsProviderOption settings, OmsCisOrderCreatingModel cisOrderCreatingModel);

        /// <summary>
        /// Получить коды маркировки по заказу.
        /// </summary>
        /// <param name="settings">Настройки СУЗ организации.</param>
        /// <param name="searchInfoModel">Заказ, GTIN и количество кодов.</param>
        /// <returns>Коды маркировки и идентификатор блока.</returns>
        OmsCisInfoModel GetCisInfo(OmsProviderOption settings, OmsCisOrderSearchInfoModel searchInfoModel)
            => GetCisInfoAsync(settings, searchInfoModel).GetAwaiter().GetResult();

        /// <inheritdoc cref="GetCisInfo"/>
        Task<OmsCisInfoModel> GetCisInfoAsync(OmsProviderOption settings, OmsCisOrderSearchInfoModel searchInfoModel);

        /// <summary>
        /// Подписать документ СУЗ откреплённой подписью сертификатом организации.
        /// </summary>
        /// <param name="settings">Настройки СУЗ организации.</param>
        /// <param name="docId">Идентификатор документа.</param>
        /// <param name="docJsonContent">Документ в JSON: подписывается именно этот текст.</param>
        /// <returns>СУЗ приняла подпись.</returns>
        bool Sign(OmsProviderOption settings, Guid docId, string docJsonContent)
            => SignAsync(settings, docId, docJsonContent).GetAwaiter().GetResult();

        /// <inheritdoc cref="Sign"/>
        Task<bool> SignAsync(OmsProviderOption settings, Guid docId, string docJsonContent);
    }
}
