using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hermes.Windows.Translation;

public sealed class VolcengineWebTranslationService(HttpClient client) : ITranslationService
{
    private const string Endpoint = "https://translate.volcengine.com/crx/translate/v1/";

    public Task<TranslationResult> TestConnectionAsync(CancellationToken cancellationToken = default) =>
        TranslateAsync(new TranslationRequest(TranslationRequest.ConnectionTestText), cancellationToken);

    public async Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.SourceText))
        {
            return TranslationResult.Fail(TranslationErrorKind.InvalidRequest, "请先选择要翻译的文本。");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            var payload = new { source_language = "en", target_language = "zh", text = request.SourceText };
            using var response = await client.PostAsJsonAsync(Endpoint, payload, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return MapHttpStatus(response.StatusCode);
            }

            var body = await response.Content.ReadFromJsonAsync<WebTranslation>(timeout.Token);
            if (body?.Status is { Code: not 0 })
            {
                return TranslationResult.Fail(TranslationErrorKind.InvalidRequest,
                    $"火山网页翻译拒绝了请求（服务码 {body.Status.Code}），可尝试缩短文本。");
            }

            return string.IsNullOrWhiteSpace(body?.Translation)
                ? TranslationResult.Fail(TranslationErrorKind.EmptyResponse, "火山网页翻译未返回译文。")
                : TranslationResult.Ok(body.Translation);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return TranslationResult.Fail(TranslationErrorKind.Cancelled, "翻译已取消。");
        }
        catch (OperationCanceledException)
        {
            return TranslationResult.Fail(TranslationErrorKind.Timeout, "火山网页翻译请求超时，请稍后重试。");
        }
        catch (HttpRequestException ex)
        {
            return TranslationNetworkError.FromException("火山网页翻译", ex);
        }
        catch (JsonException)
        {
            return TranslationResult.Fail(TranslationErrorKind.InvalidRequest, "火山网页翻译返回了无法识别的响应。");
        }
    }

    public async Task<TranslationResult> TranslateStreamAsync(TranslationRequest request,
        Func<TranslationStreamEvent, CancellationToken, Task> onEvent, CancellationToken cancellationToken = default)
    {
        var result = await TranslateAsync(request, cancellationToken);
        if (result.ErrorKind != TranslationErrorKind.Cancelled)
        {
            var update = result.Success ? TranslationStreamEvent.Completed(result.TranslatedText!) : TranslationStreamEvent.Failed(result);
            await onEvent(update, cancellationToken);
        }

        return result;
    }

    private static TranslationResult MapHttpStatus(HttpStatusCode status) => status switch
    {
        HttpStatusCode.TooManyRequests => TranslationResult.Fail(TranslationErrorKind.RateLimit, "火山网页翻译请求受限，请稍后重试。"),
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
            TranslationResult.Fail(TranslationErrorKind.Authentication, "火山网页翻译暂未接受匿名访问。"),
        HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout =>
            TranslationResult.Fail(TranslationErrorKind.Timeout, "火山网页翻译请求超时，请稍后重试。"),
        HttpStatusCode.RequestEntityTooLarge =>
            TranslationResult.Fail(TranslationErrorKind.InvalidRequest, "火山网页翻译收到的文本过长，请缩短后再试。"),
        _ => TranslationResult.Fail(TranslationErrorKind.Unknown, $"火山网页翻译请求失败（HTTP {(int)status}）。")
    };

    private sealed record WebTranslation(string? Translation, [property: JsonPropertyName("base_resp")] WebStatus? Status);
    private sealed record WebStatus([property: JsonPropertyName("status_code")] int Code);
}
