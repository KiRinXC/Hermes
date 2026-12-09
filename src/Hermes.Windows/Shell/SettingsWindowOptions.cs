namespace Hermes.Windows.Shell;

public sealed record SettingsOption(string Value, string Label)
{
    public override string ToString() => Label;
}

public sealed record TranslationProviderOption(string Value, string Label, string Host, string Usage)
{
    public string AccessibleName => $"{Label}，{Host}。{Usage}";
}

public static class SettingsWindowOptions
{
    public static IReadOnlyList<TranslationProviderOption> Providers { get; } =
    [
        new("VolcengineWeb", "火山网页翻译", "translate.volcengine.com", "使用公开网页通道，第三方调用额度未公布。"),
        new("NllbCommunity", "NLLB 社区 · 限非商业用途", "winstxnhdw-nllb-api.hf.space",
            "仅限非商业学习或研究。原文将作为查询参数发往 Hugging Face 公开演示，服务方可能记录原文，实例可能休眠或限流。")
    ];

    public static IReadOnlyList<SettingsOption> Themes { get; } =
    [
        new("System", "\u8DDF\u968F\u7CFB\u7EDF"),
        new("Dark", "\u6DF1\u8272\u6A21\u5F0F"),
        new("Light", "\u6D45\u8272\u6A21\u5F0F")
    ];

    public static IReadOnlyList<SettingsOption> FloatingButtonStyles { get; } =
    [
        new("DarkBorderLightFill", "\u9ED1\u6846\u767D\u5E95"),
        new("LightBorderDarkFill", "\u767D\u6846\u9ED1\u5E95")
    ];

    public static IReadOnlyList<SettingsOption> FloatingButtonSizes { get; } =
    [
        new("ExtraSmall", "\u8D85\u5C0F"),
        new("Small", "\u5C0F"),
        new("Medium", "\u4E2D"),
        new("Large", "\u5927"),
        new("ExtraLarge", "\u8D85\u5927")
    ];
}
