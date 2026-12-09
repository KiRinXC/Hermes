using System.Net.Http;
using Hermes.Windows.Settings;

namespace Hermes.Windows.Translation;

public sealed class ProviderRoutingTranslationService(
    SettingsService settings,
    IReadOnlyDictionary<string, ITranslationService> services) : ITranslationService
{
    public static ProviderRoutingTranslationService Create(SettingsService settings)
    {
        var client = new HttpClient(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false });
        return new ProviderRoutingTranslationService(settings, new Dictionary<string, ITranslationService>
        {
            ["VolcengineWeb"] = new VolcengineWebTranslationService(client),
            ["NllbCommunity"] = new NllbCommunityTranslationService(client)
        });
    }

    private ITranslationService ActiveService => services[settings.Current.Api.Provider];

    public Task<TranslationResult> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        return ActiveService.TestConnectionAsync(cancellationToken);
    }

    public Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
    {
        return ActiveService.TranslateAsync(request, cancellationToken);
    }

    public Task<TranslationResult> TranslateStreamAsync(
        TranslationRequest request,
        Func<TranslationStreamEvent, CancellationToken, Task> onEvent,
        CancellationToken cancellationToken = default)
    {
        return ActiveService.TranslateStreamAsync(request, onEvent, cancellationToken);
    }
}
