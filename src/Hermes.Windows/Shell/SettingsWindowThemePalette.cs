using MediaColor = System.Windows.Media.Color;

namespace Hermes.Windows.Shell;

public sealed record SettingsWindowThemePalette(
    MediaColor Shell,
    MediaColor NavHover,
    MediaColor TextPrimary,
    MediaColor TextSecondary,
    MediaColor TextMuted,
    MediaColor Card,
    MediaColor Control,
    MediaColor ControlStrong,
    MediaColor Border,
    MediaColor Divider,
    MediaColor FaintDivider,
    MediaColor SegmentTrack,
    MediaColor SegmentIndicator,
    MediaColor SegmentIndicatorBorder,
    MediaColor KeycapShell,
    MediaColor Keycap,
    MediaColor KeycapBorder,
    MediaColor ToggleTrack,
    MediaColor SliderTrack,
    MediaColor SliderThumb,
    MediaColor ScrollBarThumb,
    MediaColor ScrollBarThumbHover,
    MediaColor Accent,
    MediaColor AccentHover,
    MediaColor Success,
    MediaColor Warning,
    MediaColor BlueSoft,
    MediaColor OuterStrokeTop,
    MediaColor OuterStrokeBottom);

public static class SettingsWindowThemePalettes
{
    public static SettingsWindowThemePalette For(string? theme)
    {
        return string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase)
            ? Light
            : Dark;
    }

    public static SettingsWindowThemePalette Dark { get; } = new(
        Shell: MediaColor.FromRgb(0x20, 0x22, 0x1F),
        NavHover: MediaColor.FromRgb(0x3B, 0x3D, 0x37),
        TextPrimary: MediaColor.FromRgb(0xF6, 0xF2, 0xE8),
        TextSecondary: MediaColor.FromRgb(0xD8, 0xD6, 0xCB),
        TextMuted: MediaColor.FromRgb(0xB4, 0xB4, 0xA7),
        Card: MediaColor.FromRgb(0x28, 0x2B, 0x27),
        Control: MediaColor.FromRgb(0x30, 0x34, 0x2E),
        ControlStrong: MediaColor.FromRgb(0x33, 0x37, 0x2F),
        Border: MediaColor.FromRgb(0x48, 0x4B, 0x42),
        Divider: MediaColor.FromRgb(0x44, 0x48, 0x3F),
        FaintDivider: MediaColor.FromRgb(0x37, 0x3B, 0x33),
        SegmentTrack: MediaColor.FromRgb(0x19, 0x1B, 0x18),
        SegmentIndicator: MediaColor.FromRgb(0x37, 0x3C, 0x34),
        SegmentIndicatorBorder: MediaColor.FromRgb(0x53, 0x58, 0x4E),
        KeycapShell: MediaColor.FromRgb(0x26, 0x29, 0x23),
        Keycap: MediaColor.FromRgb(0x34, 0x38, 0x2F),
        KeycapBorder: MediaColor.FromRgb(0x55, 0x59, 0x4E),
        ToggleTrack: MediaColor.FromRgb(0x51, 0x56, 0x4B),
        SliderTrack: MediaColor.FromRgb(0x53, 0x58, 0x4D),
        SliderThumb: MediaColor.FromRgb(0xF6, 0xF2, 0xE8),
        ScrollBarThumb: MediaColor.FromRgb(0x77, 0x7E, 0x70),
        ScrollBarThumbHover: MediaColor.FromRgb(0x93, 0x9B, 0x8D),
        Accent: MediaColor.FromRgb(0xAF, 0x51, 0x3D),
        AccentHover: MediaColor.FromRgb(0x9F, 0x44, 0x32),
        Success: MediaColor.FromRgb(0x8D, 0xD2, 0xA2),
        Warning: MediaColor.FromRgb(0xF5, 0xC0, 0x85),
        BlueSoft: MediaColor.FromRgb(0xF1, 0xA6, 0x88),
        OuterStrokeTop: MediaColor.FromRgb(0x55, 0x59, 0x4F),
        OuterStrokeBottom: MediaColor.FromRgb(0x41, 0x45, 0x3C));

    public static SettingsWindowThemePalette Light { get; } = new(
        Shell: MediaColor.FromRgb(0xF6, 0xF3, 0xED),
        NavHover: MediaColor.FromRgb(0xCE, 0xC7, 0xBB),
        TextPrimary: MediaColor.FromRgb(0x25, 0x27, 0x22),
        TextSecondary: MediaColor.FromRgb(0x49, 0x49, 0x40),
        TextMuted: MediaColor.FromRgb(0x63, 0x62, 0x59),
        Card: MediaColor.FromRgb(0xFF, 0xFD, 0xF9),
        Control: MediaColor.FromRgb(0xFF, 0xFD, 0xF9),
        ControlStrong: MediaColor.FromRgb(0xEE, 0xEB, 0xE4),
        Border: MediaColor.FromRgb(0xD9, 0xD5, 0xCB),
        Divider: MediaColor.FromRgb(0xDA, 0xD6, 0xCC),
        FaintDivider: MediaColor.FromRgb(0xE8, 0xE5, 0xDD),
        SegmentTrack: MediaColor.FromRgb(0xE6, 0xE2, 0xD8),
        SegmentIndicator: MediaColor.FromRgb(0xFF, 0xFF, 0xFF),
        SegmentIndicatorBorder: MediaColor.FromRgb(0xCE, 0xC9, 0xBD),
        KeycapShell: MediaColor.FromRgb(0xE6, 0xE2, 0xD8),
        Keycap: MediaColor.FromRgb(0xF5, 0xF2, 0xEB),
        KeycapBorder: MediaColor.FromRgb(0xCE, 0xC9, 0xBD),
        ToggleTrack: MediaColor.FromRgb(0xDA, 0xD6, 0xCC),
        SliderTrack: MediaColor.FromRgb(0xC7, 0xC2, 0xB6),
        SliderThumb: MediaColor.FromRgb(0xFF, 0xFF, 0xFF),
        ScrollBarThumb: MediaColor.FromRgb(0x83, 0x7D, 0x72),
        ScrollBarThumbHover: MediaColor.FromRgb(0x60, 0x5B, 0x51),
        Accent: MediaColor.FromRgb(0xA3, 0x3F, 0x2E),
        AccentHover: MediaColor.FromRgb(0x86, 0x33, 0x21),
        Success: MediaColor.FromRgb(0x30, 0x70, 0x46),
        Warning: MediaColor.FromRgb(0x8C, 0x60, 0x1C),
        BlueSoft: MediaColor.FromRgb(0x97, 0x40, 0x2E),
        OuterStrokeTop: MediaColor.FromRgb(0xFF, 0xFD, 0xF9),
        OuterStrokeBottom: MediaColor.FromRgb(0xCB, 0xC6, 0xBA));
}
