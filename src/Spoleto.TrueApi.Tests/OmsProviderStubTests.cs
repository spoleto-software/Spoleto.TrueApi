using System.Net;
using System.Text;
using System.Text.Json;
using Spoleto.TrueApi.Auth.Models;
using Spoleto.TrueApi.Auth.Models.Options;
using Spoleto.TrueApi.Auth.Providers;
using Spoleto.TrueApi.Oms;

namespace Spoleto.TrueApi.Tests
{
    /// <summary>
    /// <see cref="OmsProvider"/> на подставном транспорте: подпись и токены подменены, поэтому КриптоПро и стенд не нужны.
    /// </summary>
    public class OmsProviderStubTests
    {
        private const string ServiceUrl = "https://suzgrid.crpt.ru/api/v3";

        private const string OmsId = "00000000-0000-0000-0000-000000000001";

        private static OmsProviderOption CreateSettings(string omsConnection = "connection-1", string serviceUrl = ServiceUrl)
            => new(serviceUrl, OmsId, new TrueApiOmsTokenProviderOption("https://markirovka.crpt.ru", "thumbprint", omsConnection));

        [TestCase("https://suzgrid.crpt.ru/api/v3")]
        [TestCase("https://suzgrid.crpt.ru/api/v3/")]   // так адрес хранится в настройках приложения
        public async Task ServiceUrl_WithOrWithoutTrailingSlash_SamePaths(string serviceUrl)
        {
            // Arrange
            var handler = new StubHttpMessageHandler(
                CreateResponse(HttpStatusCode.OK, $$"""{"omsId":"{{OmsId}}","orderId":"order-1"}"""),
                CreateCodesResponse(),
                CreateResponse(HttpStatusCode.OK, """{"success":true}"""));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());
            var settings = CreateSettings(serviceUrl: serviceUrl);

            // Act
            await provider.CreateCisOrderAsync(settings, new OmsCisOrderCreatingModel { ProductGroup = "lp" });
            await provider.GetCisInfoAsync(settings, CreateSearch());
            await provider.SignAsync(settings, Guid.NewGuid(), """{"documentId":"x"}""");

            // Assert
            Assert.That(handler.Requests.Select(x => x.Uri.GetLeftPart(UriPartial.Path)), Is.EqualTo(new[]
            {
                $"{ServiceUrl}/order",
                $"{ServiceUrl}/codes",
                $"{ServiceUrl}/documents/sign"
            }));
        }

        private static HttpResponseMessage CreateResponse(HttpStatusCode statusCode, string content, string? mediaType = "application/json")
        {
            var response = new HttpResponseMessage(statusCode) { Content = new StringContent(content, Encoding.UTF8) };
            response.Content.Headers.ContentType = mediaType == null ? null : new System.Net.Http.Headers.MediaTypeHeaderValue(mediaType) { CharSet = "utf-8" };

            return response;
        }

        private static HttpResponseMessage CreateCodesResponse() => CreateResponse(HttpStatusCode.OK, $$"""{"omsId":"{{OmsId}}","codes":["0104600000000017215ABC"],"blockId":"block-1"}""");

        private static HttpResponseMessage CreateTokenExpiredResponse()
            => CreateResponse(HttpStatusCode.BadRequest, """{"success":false,"globalErrors":[{"error":"Время действия маркера безопасности истекло.","errorCode":1160}]}""");

        private static string ToBase64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

        private static OmsCisOrderSearchInfoModel CreateSearch() => new() { OrderId = "order-1", Gtin = 4600000000001, Quantity = 1 };

        [Test]
        public async Task GetCisInfo_GetsCodesWithTokenAndWithoutSignature()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateCodesResponse());
            var tokenProvider = new StubOmsTokenProvider();
            using var provider = new FakeSigningOmsProvider(handler, tokenProvider);

            // Act
            var result = await provider.GetCisInfoAsync(CreateSettings(), CreateSearch());

            // Assert
            var request = handler.Requests.Single();
            Assert.Multiple(() =>
            {
                Assert.That(result.Codes, Is.EqualTo(new[] { "0104600000000017215ABC" }));
                Assert.That(result.BlockId, Is.EqualTo("block-1"));
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Uri.GetLeftPart(UriPartial.Path), Is.EqualTo($"{ServiceUrl}/codes"));
                Assert.That(ParseQuery(request.Uri), Is.EqualTo(new Dictionary<string, string>
                {
                    ["omsId"] = OmsId,
                    ["orderId"] = "order-1",
                    ["gtin"] = "04600000000001",
                    ["quantity"] = "1"
                }), request.Uri.Query);
                Assert.That(request.Headers["clientToken"], Is.EqualTo("token-1"));
                Assert.That(request.Headers.ContainsKey("X-Signature"), Is.False, "У GET нет тела - нет и подписи.");
                Assert.That(provider.SignedData, Is.Empty);
            });
        }

        [Test]
        public async Task CreateCisOrder_PostsSignedOrder()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateResponse(HttpStatusCode.OK, $$"""{"omsId":"{{OmsId}}","orderId":"order-1","expectedCompleteTimestamp":15000}"""));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());
            var order = new OmsCisOrderCreatingModel
            {
                ProductGroup = "lp",
                Products =
                [
                    new OmsCisOrderProductCreatingModel
                    {
                        Gtin = 4600000000001,
                        Quantity = 2,
                        SerialNumberGenerationType = OmsSerialNumberType.OPERATOR,
                        SerialNumbers = ["ignored"],
                        CisType = OmsCisType.UNIT
                    }
                ],
                AdditionalAttributeOrderModel = new OmsAdditionalAttributeOrderModel
                {
                    Contact = "Иванов",
                    ReleaseMethod = nameof(OmsReleaseMethodType.IMPORT),
                    MarkingCodeGenerationMethod = nameof(OmsCreateMethodType.SELF_MADE)
                }
            };

            // Act
            var result = await provider.CreateCisOrderAsync(CreateSettings(), order);

            // Assert
            var request = handler.Requests.Single();
            var product = JsonDocument.Parse(request.Body!).RootElement.GetProperty("products")[0];
            Assert.Multiple(() =>
            {
                Assert.That(result.OrderId, Is.EqualTo("order-1"));
                Assert.That(result.ExpectedCompleteTimestamp, Is.EqualTo(15000));
                Assert.That($"{request.Method} {request.Uri}", Is.EqualTo($"POST {ServiceUrl}/order?omsId={OmsId}"));
                Assert.That(request.Headers["X-Signature"], Is.EqualTo("signed:" + ToBase64(request.Body!)), "Подписывается тело запроса как есть.");
                Assert.That(product.GetProperty("gtin").GetString(), Is.EqualTo("04600000000001"));
                Assert.That(product.GetProperty("templateId").GetInt32(), Is.EqualTo((int)OmsTemplateType.lp));
                Assert.That(product.GetProperty("serialNumberType").GetString(), Is.EqualTo("OPERATOR"));
                Assert.That(product.GetProperty("cisType").GetString(), Is.EqualTo("UNIT"));
                Assert.That(product.TryGetProperty("serialNumbers", out _), Is.False, "Серийные номера уходят только при SELF_MADE.");
                Assert.That(product.TryGetProperty("Gtin", out _), Is.False);
                Assert.That(JsonDocument.Parse(request.Body!).RootElement.GetProperty("attributes").GetProperty("releaseMethodType").GetString(), Is.EqualTo("IMPORT"));
            });
        }

        [Test]
        public async Task Sign_PostsDocumentSignature()
        {
            // Arrange
            const string docJson = """{"documentId":"x"}""";
            var docId = Guid.NewGuid();
            var handler = new StubHttpMessageHandler(CreateResponse(HttpStatusCode.OK, """{"success":true}"""));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());

            // Act
            var success = await provider.SignAsync(CreateSettings(), docId, docJson);

            // Assert
            var request = handler.Requests.Single();
            var body = JsonDocument.Parse(request.Body!).RootElement;
            Assert.Multiple(() =>
            {
                Assert.That(success, Is.True);
                Assert.That($"{request.Method} {request.Uri}", Is.EqualTo($"POST {ServiceUrl}/documents/sign?omsId={OmsId}"));
                Assert.That(body.GetProperty("docId").GetString(), Is.EqualTo(docId.ToString()));
                Assert.That(body.GetProperty("signature").GetString(), Is.EqualTo("signed:" + ToBase64(docJson)));
                Assert.That(request.Headers["X-Signature"], Is.EqualTo("signed:" + ToBase64(request.Body!)));
            });
        }

        [Test]
        public async Task TokenExpired_ResetsOrganizationTokenAndRetriesOnce()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateTokenExpiredResponse(), CreateResponse(HttpStatusCode.OK, $$"""{"omsId":"{{OmsId}}","orderId":"order-1"}"""));
            var tokenProvider = new StubOmsTokenProvider();
            using var provider = new FakeSigningOmsProvider(handler, tokenProvider);
            var settings = CreateSettings();

            // Act
            var result = await provider.CreateCisOrderAsync(settings, new OmsCisOrderCreatingModel { ProductGroup = "lp" });

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.OrderId, Is.EqualTo("order-1"));
                Assert.That(tokenProvider.ExpiredSettings, Is.EqualTo(new[] { settings.TokenOption }), "Сбрасывается токен только этой организации.");
                Assert.That(handler.Requests.Select(x => x.Headers["clientToken"]), Is.EqualTo(new[] { "token-1", "token-2" }));
                Assert.That(handler.Requests[1].Body, Is.EqualTo(handler.Requests[0].Body), "Повтор уходит с тем же телом: тело не освобождено первой отправкой.");
                Assert.That(provider.SignedData, Has.Count.EqualTo(1), "Подпись тела не повторяется.");
            });
        }

        [Test]
        public void TokenExpiredTwice_ThrowsWithoutThirdRequest()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateTokenExpiredResponse(), CreateTokenExpiredResponse());
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());

            // Act
            var ex = Assert.ThrowsAsync<HttpRequestException>(() => provider.GetCisInfoAsync(CreateSettings(), CreateSearch()));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ex!.Message, Is.EqualTo("1160: Время действия маркера безопасности истекло."));
                Assert.That(ex.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(handler.Requests, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public void OmsError_ThrowsHttpRequestExceptionWithErrorsAndNoRetry()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateResponse(HttpStatusCode.BadRequest,
                """{"success":false,"fieldErrors":[{"fieldName":"gtin","fieldError":"не найден"}],"globalErrors":[{"error":"Заказ не найден","errorCode":1300}]}"""));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());

            // Act
            var ex = Assert.ThrowsAsync<HttpRequestException>(() => provider.GetCisInfoAsync(CreateSettings(), CreateSearch()));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ex!.Message, Is.EqualTo("gtin: не найден; 1300: Заказ не найден"));
                Assert.That(ex.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(ex.Data["RequestUri"], Is.Not.Null, "Адрес запроса добавляет клиент.");
                Assert.That(handler.Requests, Has.Count.EqualTo(1));
            });
        }

        [TestCase("text/html", "<html><title>502</title></html>")]
        [TestCase(null, "Bad Gateway")]
        public void NotOmsError_ThrowsHttpRequestException(string? mediaType, string content)
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateResponse(HttpStatusCode.BadGateway, content, mediaType));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());

            // Act
            var ex = Assert.ThrowsAsync<HttpRequestException>(() => provider.GetCisInfoAsync(CreateSettings(), CreateSearch()));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(ex!.StatusCode, Is.EqualTo(HttpStatusCode.BadGateway));
                Assert.That(handler.Requests, Has.Count.EqualTo(1), "Ответ не в формате СУЗ - не истёкший токен: повтора нет.");
            });
        }

        [Test]
        public void SuccessNotJson_ThrowsInvalidDataExceptionWithContent()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateResponse(HttpStatusCode.OK, "<html></html>", "text/html"));
            using var provider = new FakeSigningOmsProvider(handler, new StubOmsTokenProvider());

            // Act & Assert
            var ex = Assert.ThrowsAsync<InvalidDataException>(() => provider.GetCisInfoAsync(CreateSettings(), CreateSearch()));
            Assert.Multiple(() =>
            {
                Assert.That(ex!.Message, Is.EqualTo("СУЗ вернула ответ, который не разбирается как OmsCisInfoModel: <html></html>"));
                Assert.That(ex.InnerException, Is.InstanceOf<JsonException>());
            });
        }

        [Test]
        public async Task TwoOrganizations_TokensPerSettings()
        {
            // Arrange
            var handler = new StubHttpMessageHandler(CreateCodesResponse(), CreateCodesResponse());
            var tokenProvider = new StubOmsTokenProvider();
            using var provider = new FakeSigningOmsProvider(handler, tokenProvider);

            // Act
            await provider.GetCisInfoAsync(CreateSettings("connection-1"), CreateSearch());
            await provider.GetCisInfoAsync(CreateSettings("connection-2"), CreateSearch());

            // Assert
            Assert.That(tokenProvider.RequestedSettings.Select(x => x.OmsConnection), Is.EqualTo(new[] { "connection-1", "connection-2" }));
        }

        private static Dictionary<string, string> ParseQuery(Uri uri)
            => uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Split('=', 2))
                .ToDictionary(x => Uri.UnescapeDataString(x[0]), x => Uri.UnescapeDataString(x.Length > 1 ? x[1] : ""));

        private sealed record StubRequest(HttpMethod Method, Uri Uri, Dictionary<string, string> Headers, string? Body);

        private sealed class StubHttpMessageHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
        {
            private readonly Queue<HttpResponseMessage> _responses = new(responses);

            public List<StubRequest> Requests { get; } = [];

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                // Тело читаем здесь: после отправки клиент освобождает запрос вместе с телом.
                var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
                var headers = request.Headers.ToDictionary(x => x.Key, x => string.Join(",", x.Value));
                Requests.Add(new StubRequest(request.Method, request.RequestUri!, headers, body));

                var response = _responses.Dequeue();
                response.RequestMessage = request;

                return response;
            }
        }

        /// <summary>
        /// Токены «token-1», «token-2»... по порядку запросов: так видно, что после сброса пришёл новый.
        /// </summary>
        private sealed class StubOmsTokenProvider : ITrueApiOmsTokenProvider
        {
            public List<TrueApiOmsTokenProviderOption> RequestedSettings { get; } = [];

            public List<TrueApiOmsTokenProviderOption> ExpiredSettings { get; } = [];

            private int _number = 1;

            public Task<OmsTokenModel> GetTokenAsync(TrueApiOmsTokenProviderOption settings)
            {
                RequestedSettings.Add(settings);

                return Task.FromResult(new OmsTokenModel { Token = $"token-{_number}" });
            }

            public void SetTokenExpired() => throw new NotSupportedException("Провайдер СУЗ сбрасывает токен только своей организации.");

            public void SetTokenExpired(TrueApiOmsTokenProviderOption settings)
            {
                ExpiredSettings.Add(settings);
                _number++;
            }
        }

        /// <summary>
        /// Провайдер, который подписывает без КриптоПро: вместо подписи - «signed:» и данные.
        /// </summary>
        private sealed class FakeSigningOmsProvider(HttpMessageHandler handler, ITrueApiOmsTokenProvider tokenProvider)
            : OmsProvider(new HttpClient(handler), true, tokenProvider)
        {
            public List<string> SignedData { get; } = [];

            protected override string SignDetached(string base64Data, string certificateThumbprint)
            {
                SignedData.Add(base64Data);

                return "signed:" + base64Data;
            }
        }
    }
}
