namespace Hermes.Windows.Settings;

public sealed class AppSettings
{
    public ApiSettings Api { get; set; } = new();

    public TranslationSettings Translation { get; set; } = new();

    public TriggerSettings Triggers { get; set; } = new();

    public UiSettings Ui { get; set; } = new();

    public PrivacySettings Privacy { get; set; } = new();

    public StartupSettings Startup { get; set; } = new();
}

public sealed class ApiSettings
{
    public const string DefaultProvider = "VolcengineWeb";
    public string Provider { get; set; } = DefaultProvider;
}

public sealed class TranslationSettings
{
    public int MaxCharacters { get; set; } = 5000;
}

public sealed class TriggerSettings
{
    public bool AutoShowSelectionButton { get; set; } = true;

    public string Hotkey { get; set; } = "Ctrl+Alt+E";

    public bool PromptAfterCopy { get; set; }

    public List<string> ExcludedApplications { get; set; } = new();

    public List<string> SensitiveApplications { get; set; } = new()
    {
        "1password",
        "bitwarden",
        "keepass",
        "lastpass"
    };
}

public sealed class UiSettings
{
    public const double DefaultSettingsWindowHeight = 520;
    public string Theme { get; set; } = "System";

    public string FloatingButtonStyle { get; set; } = "DarkBorderLightFill";

    public string FloatingButtonSize { get; set; } = "Medium";

    public double PopupWidth { get; set; } = 360;

    public double PopupHeight { get; set; } = 260;

    public double FontSize { get; set; } = 16;

    public double Opacity { get; set; } = 0.98;

    public double SettingsWindowWidth { get; set; } = 800;

    public double SettingsWindowHeight { get; set; } = DefaultSettingsWindowHeight;

    public int WindowSizeVersion { get; set; }

    public bool PinPopupByDefault { get; set; }
}

public sealed class PrivacySettings
{
    public bool SaveHistory { get; set; }

    public bool SaveOriginalText { get; set; }

    public bool LogFullText { get; set; }
}

public sealed class StartupSettings
{
    public bool LaunchAtSignIn { get; set; }
}
