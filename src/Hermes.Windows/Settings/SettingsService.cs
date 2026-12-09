using System.IO;
using System.Text.Json;
using Hermes.Windows.Infrastructure;

namespace Hermes.Windows.Settings;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly AppLogger _logger;

    public SettingsService(AppLogger logger)
    {
        _logger = logger;
    }

    public AppSettings Current { get; private set; } = new();

    public event EventHandler<AppSettings>? SettingsChanged;

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        AppPaths.EnsureCreated();

        if (!File.Exists(AppPaths.SettingsPath))
        {
            Current = new AppSettings();
            await SaveAsync(Current, cancellationToken);
            return Current;
        }

        try
        {
            var json = await File.ReadAllTextAsync(AppPaths.SettingsPath, cancellationToken);
            Current = DeserializeSettings(json);
        }
        catch (Exception ex)
        {
            _logger.Warning($"Settings file could not be loaded; defaults will be used. {ex.Message}");
            Current = new AppSettings();
        }

        return Current;
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        AppPaths.EnsureCreated();
        Normalize(settings);
        await using var stream = File.Create(AppPaths.SettingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken);
        Current = settings;
        SettingsChanged?.Invoke(this, Current);
    }

    internal static AppSettings DeserializeSettings(string json)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions)
            ?? throw new JsonException("Empty settings.");
        Normalize(settings);
        return settings;
    }

    private static void Normalize(AppSettings settings)
    {
        settings.Api ??= new ApiSettings();
        settings.Api.Provider = string.Equals(settings.Api.Provider?.Trim(), "NllbCommunity", StringComparison.OrdinalIgnoreCase)
            ? "NllbCommunity"
            : ApiSettings.DefaultProvider;
        settings.Translation ??= new TranslationSettings();
        settings.Ui ??= new UiSettings();
        if (settings.Ui.WindowSizeVersion == 0)
        {
            settings.Ui.SettingsWindowHeight = Math.Min(settings.Ui.SettingsWindowHeight, UiSettings.DefaultSettingsWindowHeight);
            settings.Ui.WindowSizeVersion = 1;
        }
    }
}
