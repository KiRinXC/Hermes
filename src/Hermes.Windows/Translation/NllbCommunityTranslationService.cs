using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Hermes.Windows.Translation;

public sealed class NllbCommunityTranslationService(HttpClient client) : ITranslationService
{
    private const string Endpoint = "https://winstxnhdw-nllb-api.hf.space/api/v4/translator?source=eng_Latn&target=zho_Hans&text=";
    // The upstream model was trained on short sequences. Keep each URL and translation unit short.
    private const int MaxChunkLength = 480;

    public Task<TranslationResult> TestConnectionAsync(CancellationToken cancellationToken = default) =>
        TranslateAsync(new TranslationRequest(TranslationRequest.ConnectionTestText), cancellationToken);

    public Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default) =>
        TranslateStreamAsync(request, (_, _) => Task.CompletedTask, cancellationToken);

    public async Task<TranslationResult> TranslateStreamAsync(TranslationRequest request,
        Func<TranslationStreamEvent, CancellationToken, Task> onEvent, CancellationToken cancellationToken = default)
    {
        var output = new StringBuilder();
        var result = await TranslateChunksAsync(request.SourceText, output, onEvent, cancellationToken);
        if (result.ErrorKind != TranslationErrorKind.Cancelled)
        {
            await onEvent(result.Success ? TranslationStreamEvent.Completed(result.TranslatedText!) : TranslationStreamEvent.Failed(result), cancellationToken);
        }
        return result;
    }

    private async Task<TranslationResult> TranslateChunksAsync(string source, StringBuilder output,
        Func<TranslationStreamEvent, CancellationToken, Task> onEvent, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(source))
            return TranslationResult.Fail(TranslationErrorKind.InvalidRequest, "请先选择要翻译的文本。");

        try
        {
            foreach (var segment in SplitText(source))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var query = segment.Trim();
                var translatedSegment = segment;
                if (query.Length != 0)
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    timeout.CancelAfter(TimeSpan.FromSeconds(35));
                    using var response = await client.GetAsync(Endpoint + Uri.EscapeDataString(query), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
                    if (!response.IsSuccessStatusCode)
                        return MapFailure(response.StatusCode);

                    var data = await response.Content.ReadFromJsonAsync<Translated>(timeout.Token);
                    if (string.IsNullOrWhiteSpace(data?.Result))
                        return TranslationResult.Fail(TranslationErrorKind.EmptyResponse, "NLLB 社区实例未返回译文。");

                    var start = segment.IndexOf(query, StringComparison.Ordinal);
                    translatedSegment = segment[..start] + data.Result + segment[(start + query.Length)..];
                }
                output.Append(translatedSegment);
                await onEvent(TranslationStreamEvent.Delta(translatedSegment, output.ToString()), cancellationToken);
            }
            return TranslationResult.Ok(output.ToString());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return TranslationResult.Fail(TranslationErrorKind.Cancelled, "翻译已取消。");
        }
        catch (OperationCanceledException)
        {
            return TranslationResult.Fail(TranslationErrorKind.Timeout, "NLLB 社区实例响应超时，可能正在启动，请稍后重试。");
        }
        catch (HttpRequestException ex)
        {
            return TranslationNetworkError.FromException("NLLB 社区翻译", ex);
        }
        catch (JsonException)
        {
            return TranslationResult.Fail(TranslationErrorKind.InvalidRequest, "NLLB 社区实例返回了无法识别的响应。");
        }
    }

    internal static IEnumerable<string> SplitText(string text)
    {
        for (int start = 0; start < text.Length;)
        {
            var length = Math.Min(MaxChunkLength, text.Length - start);
            var lineBreak = text.IndexOfAny(['\r', '\n'], start, length);
            if (lineBreak >= 0)
            {
                length = lineBreak - start + 1;
                if (text[lineBreak] == '\r' && lineBreak + 1 < text.Length && text[lineBreak + 1] == '\n')
                    length++;
            }
            else if (start + length < text.Length)
            {
                // Prefer complete sentences, then word boundaries. Never split a UTF-16 surrogate pair.
                var boundary = text.LastIndexOfAny(['.', '!', '?'], start + length - 1, length);
                if (boundary < start)
                    boundary = text.LastIndexOfAny([' ', '\t'], start + length - 1, length);
                if (boundary >= start)
                    length = boundary - start + 1;
                else if (char.IsHighSurrogate(text[start + length - 1]))
                    length--;
            }
            yield return text.Substring(start, length);
            start += length;
        }
    }

    private static TranslationResult MapFailure(HttpStatusCode status) => status switch
    {
        HttpStatusCode.TooManyRequests => TranslationResult.Fail(TranslationErrorKind.RateLimit, "NLLB 社区实例已限流，请稍后重试。"),
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => TranslationResult.Fail(TranslationErrorKind.Authentication, "NLLB 社区实例暂未接受匿名访问。"),
        HttpStatusCode.ServiceUnavailable => TranslationResult.Fail(TranslationErrorKind.Unknown, "NLLB 社区实例可能正在休眠或维护，请稍后重试。"),
        HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => TranslationResult.Fail(TranslationErrorKind.Timeout, "NLLB 社区实例响应超时。"),
        _ => TranslationResult.Fail(TranslationErrorKind.Unknown, $"NLLB 社区翻译请求失败（HTTP {(int)status}）。")
    };

    private sealed record Translated(string? Result);
}
