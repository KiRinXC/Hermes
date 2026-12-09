using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Hermes.Windows.Translation;

namespace Hermes.Tests.Translation;

public static class VolcengineWebTranslationServiceTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("Volcengine web translates anonymous English JSON requests to Chinese", TranslatesSelection);
        suite.Add("Volcengine web rejects empty translations, service errors and rate limits", DistinguishesFailures);
    }

    private static void TranslatesSelection()
    {
        const string source = "Read this.\nThen save \"the file\".";
        using var client = new HttpClient(new Handler(request =>
        {
            TestAssert.Equal(HttpMethod.Post, request.Method);
            TestAssert.Equal("https://translate.volcengine.com/crx/translate/v1/", request.RequestUri!.AbsoluteUri);
            TestAssert.False(request.Headers.Contains("Authorization"));
            TestAssert.False(request.Headers.Contains("Cookie"));
            using var body = JsonDocument.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            var root = body.RootElement;
            TestAssert.Equal("en", root.GetProperty("source_language").GetString());
            TestAssert.Equal("zh", root.GetProperty("target_language").GetString());
            TestAssert.Equal(source, root.GetProperty("text").GetString());
            return Response(HttpStatusCode.OK, """{"translation":"请阅读，然后保存文件。","base_resp":{"status_code":0}}""");
        }));
        var service = new VolcengineWebTranslationService(client);
        var updates = new List<TranslationStreamEvent>();
        var result = service.TranslateStreamAsync(new TranslationRequest(source), (update, _) =>
        {
            updates.Add(update);
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
        TestAssert.Equal("请阅读，然后保存文件。", result.TranslatedText);
        TestAssert.Equal(TranslationStreamEventKind.Completed, updates.Single().Kind);
    }

    private static void DistinguishesFailures()
    {
        var cases = new[]
        {
            (HttpStatusCode.OK, """{"base_resp":{"status_code":7},"translation":"ignore"}""", TranslationErrorKind.InvalidRequest),
            (HttpStatusCode.OK, "{}", TranslationErrorKind.EmptyResponse),
            (HttpStatusCode.OK, "<html>", TranslationErrorKind.InvalidRequest),
            (HttpStatusCode.TooManyRequests, "", TranslationErrorKind.RateLimit),
            (HttpStatusCode.Unauthorized, "", TranslationErrorKind.Authentication)
        };
        foreach (var (status, json, expected) in cases)
        {
            using var client = new HttpClient(new Handler(_ => Response(status, json)));
            var service = new VolcengineWebTranslationService(client);
            TestAssert.Equal(expected, service.TestConnectionAsync().GetAwaiter().GetResult().ErrorKind);
        }
    }

    private static HttpResponseMessage Response(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
