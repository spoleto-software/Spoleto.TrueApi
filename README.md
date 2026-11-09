# Spoleto.TrueApi

**Spoleto.TrueApi** is an unofficial library to work with [True API](https://docs.crpt.ru/gismt/True_API/).

**Spoleto.TrueApi.Auth** is an unofficial library to work with authentication of [True API](https://docs.crpt.ru/gismt/True_API/).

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

// СУЗ ответила 401 - сбросить токен, следующий вызов GetTokenAsync запросит новый:
omsTokenProvider.SetTokenExpired();
```

- Токен действует 10 часов. Провайдер хранит его и обновляет за 10 минут до истечения, а с другими настройками запрашивает новый. Каждый новый токен - это подпись в КриптоПро, поэтому провайдер стоит держать один на сертификат, а не создавать на каждый запрос.
- `ServiceUrl` - адрес True API (`https://markirovka.crpt.ru`, на стенде `https://markirovka.sandbox.crptech.ru`), а не адрес самой СУЗ (`suzgrid.crpt.ru`): токен СУЗ выдаёт True API.
- `Inn` в настройках нужен, только если пользователь работает по МЧД от нескольких организаций.
- Ошибки - как у остальных провайдеров: `HttpRequestException` с текстом ошибки сервиса.

### Метод получения квитанций результата обработки универсального документа по идентификатору документа.

```csharp
var result = await trueApiProvider.GetProcessingResultAsync(settings, "ON_NSCHFDOPPR_file_name");

// or sync version:
var result = trueApiProvider.GetProcessingResult(settings, "ON_NSCHFDOPPR_file_name");
```
