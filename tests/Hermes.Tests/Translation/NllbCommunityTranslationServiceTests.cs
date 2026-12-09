using System.Net;
using System.Net.Http;
using System.Text;
using Hermes.Windows.Translation;

namespace Hermes.Tests.Translation;

public static class NllbCommunityTranslationServiceTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("NLLB community requests encode English text and preserve paragraph breaks", TranslatesParagraphs);
        suite.Add("NLLB segmentation preserves input and scalar boundaries", SplitsLongText);
        suite.Add("NLLB quota, sleeping space and invalid output return failures", ReportsFailures);
    }

    private static void TranslatesParagraphs()
    {
        var queries = new List<string>();
        using var client = new HttpClient(new Handler(request =>
        {
            TestAssert.Equal(HttpMethod.Get, request.Method);
            TestAssert.Equal("winstxnhdw-nllb-api.hf.space", request.RequestUri!.Host);
            TestAssert.Contains("source=eng_Latn&target=zho_Hans&text=", request.RequestUri.Query);
            queries.Add(Uri.UnescapeDataString(request.RequestUri.Query.Split("&text=", StringSplitOptions.None)[1]));
            return Json(HttpStatusCode.OK, """{"result":"译文"}""");
        }));
        var service = new NllbCommunityTranslationService(client);
        var events = new List<TranslationStreamEvent>();
        var result = service.TranslateStreamAsync(new TranslationRequest(" Test & #1?\r\n\nLine two. "), (update, _) =>
        {
            events.Add(update);
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
        TestAssert.True(queries.SequenceEqual(["Test & #1?", "Line two."]));
        TestAssert.Equal(" 译文\r\n\n译文 ", result.TranslatedText);
        TestAssert.Equal(TranslationStreamEventKind.Completed, events[^1].Kind);
        TestAssert.Equal(result.TranslatedText, string.Concat(events.Select(e => e.DeltaText)));
    }

    private static void SplitsLongText()
    {
        var source = new string('a', 479) + "🚂" + new string('b', 500) + ". Last sentence.\r\n";
        var parts = NllbCommunityTranslationService.SplitText(source).ToArray();
        TestAssert.Equal(source, string.Concat(parts));
        TestAssert.True(parts.All(p => p.Length > 0 && p.Length <= 481 && !char.IsHighSurrogate(p[^1]) && !char.IsLowSurrogate(p[0])));
    }

    private static void ReportsFailures()
    {
        var cases = new[]
        {
            (HttpStatusCode.TooManyRequests, "", TranslationErrorKind.RateLimit),
            (HttpStatusCode.ServiceUnavailable, "", TranslationErrorKind.Unknown),
            (HttpStatusCode.OK, "{}", TranslationErrorKind.EmptyResponse),
            (HttpStatusCode.OK, "<html>", TranslationErrorKind.InvalidRequest)
        };
        foreach (var (status, json, expected) in cases)
        {
            using var client = new HttpClient(new Handler(_ => Json(status, json)));
            var service = new NllbCommunityTranslationService(client);
            TestAssert.Equal(expected, service.TestConnectionAsync().GetAwaiter().GetResult().ErrorKind);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
