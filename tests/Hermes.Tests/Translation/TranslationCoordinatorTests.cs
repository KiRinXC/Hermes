using Hermes.Windows.Translation;
using System.IO;
using Hermes.Windows.Settings;

namespace Hermes.Tests.Translation;

public static class TranslationCoordinatorTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("translation coordinator ignores passive mouse drags without alt", IgnoresPassiveMouseDragsWithoutAlt);
        suite.Add("translation coordinator retries per popup context", RetriesPerPopupContext);
        suite.Add("translation completion cannot cancel a newer request", CompletionDoesNotCancelNewerRequest);
        suite.Add("translation coordinator applies stream updates to the current popup", AppliesStreamUpdatesToCurrentPopup);
        suite.Add("translation coordinator candidate flow does not cancel its own request token", CandidateFlowDoesNotCancelItsOwnRequestToken);
        suite.Add("translation coordinator uses short passive settle delay", UsesShortPassiveSettleDelay);
        suite.Add("translation coordinator loading state shows active channel", LoadingStateShowsActiveChannel);
        suite.Add("translation coordinator cancels stale passive button evaluation", CancelsStalePassiveButtonEvaluation);
    }

    private static void IgnoresPassiveMouseDragsWithoutAlt()
    {
        TestAssert.True(TranslationCoordinator.ShouldIgnorePassiveMouseGesture(
            altDownAtStart: false,
            altHeldDuringDrag: false,
            altDownAtRelease: false));
        TestAssert.False(TranslationCoordinator.ShouldIgnorePassiveMouseGesture(
            altDownAtStart: true,
            altHeldDuringDrag: false,
            altDownAtRelease: false));
        TestAssert.True(TranslationCoordinator.ShouldIgnorePassiveMouseGesture(
            altDownAtStart: false,
            altHeldDuringDrag: true,
            altDownAtRelease: true));
    }

    private static void RetriesPerPopupContext()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));
        TestAssert.Contains("_popupSelections.TryGetValue(args.Popup, out var selection)", code);
        TestAssert.Contains("TranslateSelectionAsync(selection, args.Popup)", code);
    }

    private static void CompletionDoesNotCancelNewerRequest()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));
        var start = code.IndexOf("using var requestCts =", StringComparison.Ordinal);
        var end = code.IndexOf("private static async Task InvokePopupAsync", start, StringComparison.Ordinal);
        var requestBody = code[start..end];
        TestAssert.Contains("requestCts.Cancel();", requestBody);
        TestAssert.Contains("ReferenceEquals(_currentRequestCts, requestCts)", requestBody);
        TestAssert.False(requestBody.Contains("_currentRequestCts?.Cancel();", StringComparison.Ordinal));
    }

    private static void AppliesStreamUpdatesToCurrentPopup()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));
        TestAssert.Contains("popup.AppendTranslationDelta", code);
        TestAssert.Contains("popup.CompleteStreamingTranslation", code);
        TestAssert.Contains("popup.SetError", code);
    }

    private static void CandidateFlowDoesNotCancelItsOwnRequestToken()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));
        var start = code.IndexOf("private async Task TranslateCandidateAsync", StringComparison.Ordinal);
        var end = code.IndexOf("private async Task TranslateSelectionAsync", start, StringComparison.Ordinal);
        TestAssert.True(start >= 0);
        TestAssert.True(end > start);
        var candidateFlow = code[start..end];

        TestAssert.False(candidateFlow.Contains("_currentRequestCts = CancellationTokenSource.CreateLinkedTokenSource", StringComparison.Ordinal));
        TestAssert.False(candidateFlow.Contains("_currentRequestCts.Token", StringComparison.Ordinal));
        TestAssert.False(candidateFlow.Contains("TryCreatePreReadSelection", StringComparison.Ordinal));
        TestAssert.Contains("ReadForCandidateTriggerAsync", candidateFlow);
        TestAssert.Contains("candidate.ForegroundWindow", candidateFlow);
    }

    private static void UsesShortPassiveSettleDelay()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));
        TestAssert.Contains("PassiveSelectionSettleDelay", code);
        TestAssert.False(code.Contains("Task.Delay(90", StringComparison.Ordinal));
    }

    private static void LoadingStateShowsActiveChannel()
    {
        var settings = new AppSettings();
        TestAssert.Contains("火山网页翻译", TranslationCoordinator.BuildLoadingStateText(settings));
        settings.Api.Provider = "NllbCommunity";
        TestAssert.Contains("NLLB 社区翻译", TranslationCoordinator.BuildLoadingStateText(settings));
    }

    private static void CancelsStalePassiveButtonEvaluation()
    {
        var code = File.ReadAllText(FindRepoFile("src/Hermes.Windows/Translation/TranslationCoordinator.cs"));

        TestAssert.Contains("private CancellationTokenSource? _passiveButtonCts;", code);
        TestAssert.Contains("_passiveButtonCts?.Cancel();", code);
        TestAssert.Contains("ReferenceEquals(_passiveButtonCts, passiveButtonCts)", code);
        TestAssert.Contains("passiveButtonCts.Dispose();", code);
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find repo file '{relativePath}'.");
    }
}
