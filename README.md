# Spoleto.TrueApi

**Spoleto.TrueApi** is an unofficial library to work with [True API](https://docs.crpt.ru/gismt/True_API/).

**Spoleto.TrueApi.Auth** is an unofficial library to work with authentication of [True API](https://docs.crpt.ru/gismt/True_API/).

**Spoleto.TrueApi.Oms** is an unofficial library to work with API v3 of the Order Management Station (СУЗ, OMS): ordering marking codes, getting codes and signing documents. The OMS token comes from True API.

Пакет **Spoleto.TrueApi.Edo** (методы «ЭДО Лайт») перенесён в [CIS.EDM.CRPT](https://github.com/spoleto-software/CIS.EDM.CRPT) и объявлен устаревшим (deprecated). Замена - Spoleto.Edm.TrueApi из [Spoleto.Edm](https://github.com/spoleto-software/Spoleto.Edm).


## Installation

To install the library, use the following package manager, for example, NuGet:

Spoleto.TrueApi:
```bash
Install-Package Spoleto.TrueApi
```

Spoleto.TrueApi.Auth
```bash
Install-Package Spoleto.TrueApi.Auth
```

Spoleto.TrueApi.Oms
```bash
Install-Package Spoleto.TrueApi.Oms
```

## Usage
### Creating an provider


```csharp
var trueApiTokenProvider = new TrueApiTokenProvider()
var trueApiProvider = new TrueApiProvider(new HttpClient(), true, trueApiTokenProvider);

// or default:
var trueApiProvider = new TrueApiProvider();
```

### Запросы и ошибки

Провайдеры отправляют запросы через [Spoleto.RestClient](https://github.com/spoleto-software/Spoleto.RestClient) поверх переданного `HttpClient`:

- Ошибка сервиса, в том числе 404, - `HttpRequestException` с кодом ответа в `StatusCode`. Текст - из ошибки в ответе (`error_message`, `errors` или `description`), а если её нет - тело ответа.
- В `Data` исключения - `StatusCode`, `ReasonPhrase` и `RequestUri`. У Национального каталога `RequestUri` без строки запроса: в ней ключ API.
- На 401 провайдер сбрасывает токен и повторяет запрос с новым один раз. Повторный 401 - исключение.

### Токен СУЗ

Токен для API СУЗ (Станции управления заказами) - через True API, раздел 11.1: ключ из `/auth/key`, токен из `/auth/simpleSignIn/{omsConnection}`. Это не токен методов True API, поэтому провайдер отдельный, и один экземпляр `TrueApiTokenProvider` для токена СУЗ не подходит.

```csharp
using var omsTokenProvider = new TrueApiOmsTokenProvider(); // или new TrueApiOmsTokenProvider(httpClient, false)

var settings = new TrueApiOmsTokenProviderOption(
    ServiceUrl: "https://markirovka.crpt.ru",
    CertificateThumbprint: "thumbprint",
    OmsConnection: "11b1abc1-f1ee-11db-1a11-f11ac11111e1"); // выдаётся при регистрации установки интеграционного решения в СУЗ

var token = await omsTokenProvider.GetTokenAsync(settings);
// token.Token - токен для запросов к API СУЗ.

// Токен отозван - сбросить токен этих настроек, следующий вызов GetTokenAsync запросит новый
// (OmsProvider делает это сам, когда СУЗ отвечает, что токен истёк):
omsTokenProvider.SetTokenExpired(settings);
```

- Токен действует 10 часов. Провайдер хранит его отдельно для каждых настроек (адрес, сертификат, соединение, ИНН) и обновляет за 10 минут до истечения. Каждый новый токен - это подпись в КриптоПро, поэтому провайдер стоит держать один на приложение, а не создавать на каждый запрос: одного экземпляра хватает на все организации.
- `ServiceUrl` - адрес True API (`https://markirovka.crpt.ru`, на стенде `https://markirovka.sandbox.crptech.ru`), а не адрес самой СУЗ (`suzgrid.crpt.ru`): токен СУЗ выдаёт True API.
- `Inn` в настройках нужен, только если пользователь работает по МЧД от нескольких организаций.
- Ошибки - как у остальных провайдеров: `HttpRequestException` с текстом ошибки сервиса.

### Провайдер СУЗ

`OmsProvider` из пакета **Spoleto.TrueApi.Oms** - методы API СУЗ v3: заказ на эмиссию кодов маркировки, получение кодов по заказу и подпись документа.

```csharp
using var omsProvider = new OmsProvider(); // или new OmsProvider(httpClient, false, omsTokenProvider)

var settings = new OmsProviderOption(
    ServiceUrl: "https://suzgrid.crpt.ru/api/v3",
    OmsId: "00000000-0000-0000-0000-000000000001", // идентификатор СУЗ организации
    TokenOption: new TrueApiOmsTokenProviderOption("https://markirovka.crpt.ru", "thumbprint", "11b1abc1-f1ee-11db-1a11-f11ac11111e1"));

var order = await omsProvider.CreateCisOrderAsync(settings, new OmsCisOrderCreatingModel
{
    ProductGroup = "lp",
    Products =
    [
        new OmsCisOrderProductCreatingModel
        {
            Gtin = 4600000000001,
            Quantity = 10,
            SerialNumberGenerationType = OmsSerialNumberType.OPERATOR,
            TemplateType = OmsTemplateType.lp,
            CisType = OmsCisType.UNIT
        }
    ],
    AdditionalAttributeOrderModel = new OmsAdditionalAttributeOrderModel
    {
        Contact = "Иванов И. И.",
        ReleaseMethod = nameof(OmsReleaseMethodType.PRODUCTION),
        MarkingCodeGenerationMethod = nameof(OmsCreateMethodType.SELF_MADE)
    }
});

var codes = await omsProvider.GetCisInfoAsync(settings, new OmsCisOrderSearchInfoModel
{
    OrderId = order.OrderId,
    Gtin = 4600000000001,
    Quantity = 10
});
// codes.Codes - коды маркировки, codes.BlockId - в LastBlockId следующего запроса по тому же заказу.

var accepted = await omsProvider.SignAsync(settings, docId, docJson); // откреплённая подпись документа
```

- `ServiceUrl` - адрес API СУЗ без товарной группы: в v3 она передаётся в теле заказа (`ProductGroup`).
- Настройки организации передаются в каждом вызове, поэтому провайдер один на приложение. Токен берётся у `TrueApiOmsTokenProvider` и уходит заголовком `clientToken`; свой провайдер токенов, если передаёте его в конструктор, тоже один на приложение.
- Тело запроса подписывается откреплённой подписью сертификата из `TokenOption`, подпись уходит заголовком `X-Signature`.
- Об истёкшем токене СУЗ сообщает не кодом 401, а ошибкой 1160 в ответе. Провайдер сбрасывает токен этой организации и повторяет запрос с новым один раз.
- Ошибка СУЗ - `HttpRequestException` с кодом ответа. Текст - ошибки СУЗ через «; »: «поле: текст» и «код: текст», например, `gtin: не найден; 1300: Заказ не найден`. Успешный ответ, который не разбирается, - `InvalidDataException`.
- Провайдер ничего не пишет в лог: ошибку записывает тот, кто её обработал. Чтобы видеть каждый вызов (адрес, статус, время), передайте `HttpClient` со своим `DelegatingHandler`.

### Метод получения квитанций результата обработки универсального документа по идентификатору документа.

```csharp
var result = await trueApiProvider.GetProcessingResultAsync(settings, "ON_NSCHFDOPPR_file_name");

// or sync version:
var result = trueApiProvider.GetProcessingResult(settings, "ON_NSCHFDOPPR_file_name");
```
