using Hermes.Windows.Infrastructure;
using Hermes.Windows.Settings;
using Hermes.Windows.Shell;
using Hermes.Windows.Translation;

namespace Hermes.Tests.Translation;

public static class LiveTranslationTests
{
    public static void Register(TestSuite suite)
    {
        var settings = new SettingsService(new AppLogger());
        var router = ProviderRoutingTranslationService.Create(settings);
        foreach (var provider in SettingsWindowOptions.Providers)
        {
            suite.Add($"{provider.Label} translates two public samples anonymously", () =>
            {
                settings.Current.Api.Provider = provider.Value;
                var connection = router.TestConnectionAsync().GetAwaiter().GetResult();
                Check(TranslationRequest.ConnectionTestText, connection, "车", "午");

                const string sample = "Please close the window before you leave the room.";
                string? displayedText = null;
                var result = router.TranslateStreamAsync(new TranslationRequest(sample), (update, _) =>
                {
                    if (update.Kind == TranslationStreamEventKind.Completed)
                        displayedText = update.CurrentText;
                    return Task.CompletedTask;
                }).GetAwaiter().GetResult();
                Check(sample, result, "窗", "房");
                TestAssert.Equal(result.TranslatedText, displayedText);
            });
        }
    }

    private static void Check(string source, TranslationResult result, params string[] expectedTerms)
    {
        if (!result.Success || string.IsNullOrWhiteSpace(result.TranslatedText))
            throw new InvalidOperationException(result.UserMessage ?? "No translation returned.");

        Console.WriteLine($"{source} → {result.TranslatedText}");
        foreach (var term in expectedTerms)
            TestAssert.Contains(term, result.TranslatedText);
    }
}
