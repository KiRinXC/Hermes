using Hermes.Windows.Settings;

namespace Hermes.Tests.Settings;

public static class SettingsTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("settings defaults", SettingsDefaults);
        suite.Add("settings height adopts compact layout once", MigratesWindowHeight);
        suite.Add("removed providers migrate without changing other preferences", MigratesLegacyProvider);
    }

    private static void MigratesLegacyProvider()
    {
        foreach (var legacy in new[] { "OpenAI", "OpenAI-compatible", "Transmart", "MyMemory", "Baidu", "Azure" })
        {
            var json = $$$"""{"Api":{"Provider":"{{{legacy}}}","UseOpenAiForTranslation":true},"Translation":{"MaxCharacters":700}}""";
            var settings = SettingsService.DeserializeSettings(json);
            TestAssert.Equal(ApiSettings.DefaultProvider, settings.Api.Provider);
            TestAssert.Equal(700, settings.Translation.MaxCharacters);
        }
        TestAssert.Equal("NllbCommunity", SettingsService.DeserializeSettings("""{"api":{"provider":"nllbcommunity"}}""").Api.Provider);
        TestAssert.Equal(ApiSettings.DefaultProvider, SettingsService.DeserializeSettings("""{"api":null}""").Api.Provider);
    }

    private static void MigratesWindowHeight()
    {
        var legacy = SettingsService.DeserializeSettings("""{"Ui":{"SettingsWindowWidth":860,"SettingsWindowHeight":740}}""");
        TestAssert.Equal(520d, legacy.Ui.SettingsWindowHeight);
        TestAssert.Equal(860d, legacy.Ui.SettingsWindowWidth);
        legacy.Ui.SettingsWindowHeight = 600;
        var restored = SettingsService.DeserializeSettings(System.Text.Json.JsonSerializer.Serialize(legacy));
        TestAssert.Equal(600d, restored.Ui.SettingsWindowHeight);
    }

    private static void SettingsDefaults()
    {
        var settings = new AppSettings();
        TestAssert.Equal(ApiSettings.DefaultProvider, settings.Api.Provider);
        TestAssert.Equal("Ctrl+Alt+E", settings.Triggers.Hotkey);
        TestAssert.Equal("DarkBorderLightFill", settings.Ui.FloatingButtonStyle);
        TestAssert.Equal("Medium", settings.Ui.FloatingButtonSize);
        TestAssert.Equal(16d, settings.Ui.FontSize);
        TestAssert.Equal(260d, settings.Ui.PopupHeight);
        TestAssert.Equal(800d, settings.Ui.SettingsWindowWidth);
        TestAssert.Equal(520d, settings.Ui.SettingsWindowHeight);
        TestAssert.False(settings.Privacy.SaveHistory);
    }
}
