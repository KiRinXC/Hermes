using Hermes.Windows.Infrastructure;
using Hermes.Windows.Settings;
using Hermes.Windows.Translation;

namespace Hermes.Tests.Translation;

public static class ProviderRoutingTranslationServiceTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("all translation entry points use the selected provider", UsesSelectedProvider);
    }

    private static void UsesSelectedProvider()
    {
        var settings = new SettingsService(new AppLogger());
        string[] providers = ["VolcengineWeb", "NllbCommunity"];
        var services = providers.ToDictionary(name => name, name => (ITranslationService)new NamedTranslationService(name));
        var router = new ProviderRoutingTranslationService(settings, services);
        var request = new TranslationRequest("hello");

        foreach (var provider in providers)
        {
            settings.Current.Api.Provider = provider;
            TestAssert.Equal(provider, router.TestConnectionAsync().GetAwaiter().GetResult().TranslatedText);
            TestAssert.Equal(provider, router.TranslateAsync(request).GetAwaiter().GetResult().TranslatedText);
            TestAssert.Equal(provider, router.TranslateStreamAsync(request, (_, _) => Task.CompletedTask)
                .GetAwaiter().GetResult().TranslatedText);
        }
    }

    private sealed class NamedTranslationService(string name) : ITranslationService
    {
        public Task<TranslationResult> TestConnectionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(TranslationResult.Ok(name));

        public Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default)
            => TestConnectionAsync(cancellationToken);

        public Task<TranslationResult> TranslateStreamAsync(
            TranslationRequest request, Func<TranslationStreamEvent, CancellationToken, Task> onEvent,
            CancellationToken cancellationToken = default) => TestConnectionAsync(cancellationToken);
    }
}
