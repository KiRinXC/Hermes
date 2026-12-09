using System.Net.Http;

namespace Hermes.Windows.Translation;

internal static class TranslationNetworkError
{
    public static TranslationResult FromException(string provider, HttpRequestException exception)
    {
        var message = exception.HttpRequestError switch
        {
            HttpRequestError.NameResolutionError => $"无法解析 {provider} 服务地址，请检查 DNS 或代理设置。",
            HttpRequestError.SecureConnectionError => $"与 {provider} 的安全连接失败，请检查系统时间、证书或代理设置。",
            HttpRequestError.ProxyTunnelError => $"代理未能连接到 {provider}，请检查系统代理。",
            _ => $"连接 {provider} 失败，请检查网络或系统代理，也可以在设置中切换翻译服务。"
        };
        return TranslationResult.Fail(TranslationErrorKind.Network, message);
    }
}
