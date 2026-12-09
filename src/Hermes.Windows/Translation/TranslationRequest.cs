namespace Hermes.Windows.Translation;

public sealed record TranslationRequest(string SourceText)
{
    public const string ConnectionTestText = "The train arrives at noon.";
}
