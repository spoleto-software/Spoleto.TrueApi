using Spoleto.TrueApi.Auth.Models;
using Spoleto.TrueApi.Auth.Models.Options;

namespace Spoleto.TrueApi.Auth.Providers
{
    /// <summary>
    /// Токен аутентификации в СУЗ (Станции управления заказами).
    /// </summary>
    public interface ITrueApiOmsTokenProvider
    {
        OmsTokenModel GetToken(TrueApiOmsTokenProviderOption settings)
            => GetTokenAsync(settings).GetAwaiter().GetResult();//https://docs.microsoft.com/en-us/archive/msdn-magazine/2015/july/async-programming-brownfield-async-development#the-blocking-hack

        Task<OmsTokenModel> GetTokenAsync(TrueApiOmsTokenProviderOption settings);

        /// <summary>
        /// Сбросить все токены: следующий вызов <see cref="GetTokenAsync"/> с любыми настройками запросит новый.
        /// </summary>
        void SetTokenExpired();

        /// <summary>
        /// Сбросить токен одних настроек, например, когда СУЗ ответила, что токен истёк: следующий вызов <see cref="GetTokenAsync"/>
        /// с этими настройками запросит новый, токены других организаций остаются.
        /// </summary>
        /// <remarks>
        /// Реализация по умолчанию сбрасывает все токены: так реализации, написанные до появления метода, работают без изменений.
        /// </remarks>
        /// <param name="settings">Настройки, с которыми получен токен.</param>
        void SetTokenExpired(TrueApiOmsTokenProviderOption settings) => SetTokenExpired();
    }
}
