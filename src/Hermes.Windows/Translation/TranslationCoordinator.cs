using Hermes.Windows.History;
using Hermes.Windows.Overlay;
using Hermes.Windows.Selection;
using Hermes.Windows.Settings;
using System.Text;
using System.Windows.Threading;

namespace Hermes.Windows.Translation;

public sealed class TranslationCoordinator
{
    internal static readonly TimeSpan PassiveSelectionSettleDelay = TimeSpan.FromMilliseconds(25);

    private readonly SelectionOrchestrator _selectionOrchestrator;
    private readonly SelectionCandidateService _selectionCandidateService;
    private readonly ITranslationService _translationService;
    private readonly OverlayManager _overlayManager;
    private readonly TranslationHistoryService _historyService;
    private readonly SettingsService _settingsService;
    private readonly Dictionary<TranslationPopupWindow, SelectionResult> _popupSelections = [];
    private CancellationTokenSource? _currentRequestCts;
    private CancellationTokenSource? _passiveButtonCts;
    private TranslationPopupWindow? _currentPopup;

    public TranslationCoordinator(
        SelectionOrchestrator selectionOrchestrator,
        SelectionCandidateService selectionCandidateService,
        ITranslationService translationService,
        OverlayManager overlayManager,
        TranslationHistoryService historyService,
        SettingsService settingsService)
    {
        _selectionOrchestrator = selectionOrchestrator;
        _selectionCandidateService = selectionCandidateService;
        _translationService = translationService;
        _overlayManager = overlayManager;
        _historyService = historyService;
        _settingsService = settingsService;

        _overlayManager.FloatingButtonTranslateRequested += async (_, candidate) => await TranslateCandidateAsync(candidate);
        _overlayManager.PopupRetryRequested += async (_, args) =>
        {
            if (_popupSelections.TryGetValue(args.Popup, out var selection))
            {
                await TranslateSelectionAsync(selection, args.Popup);
            }
        };
        _overlayManager.PopupClosedByUser += (_, args) =>
        {
            _popupSelections.Remove(args.Popup);
            if (ReferenceEquals(_currentPopup, args.Popup))
            {
                _currentRequestCts?.Cancel();
            }
        };
        _overlayManager.PopupClosed += (_, args) => _popupSelections.Remove(args.Popup);
    }

    public event EventHandler? SettingsRequested
    {
        add => _overlayManager.PopupSettingsRequested += value;
        remove => _overlayManager.PopupSettingsRequested -= value;
    }

    public bool IsBusy => _currentRequestCts is not null || _passiveButtonCts is not null;

    public async Task TranslateCurrentSelectionAsync(CancellationToken cancellationToken = default)
    {
        var (selection, validation) = await _selectionOrchestrator.ReadForExplicitTriggerAsync(cancellationToken);
        if (!selection.Success || !validation.IsValid)
        {
            _overlayManager.ShowMessage(validation.Message ?? selection.Message ?? "没有找到可翻译的文本。");
            return;
        }

        await TranslateSelectionAsync(selection, validation, cancellationToken);
    }

    public async Task TranslateClipboardAsync(CancellationToken cancellationToken = default)
    {
        var (selection, validation) = await _selectionOrchestrator.ReadClipboardAsync(cancellationToken);
        if (!selection.Success || !validation.IsValid)
        {
            _overlayManager.ShowMessage(validation.Message ?? selection.Message ?? "剪贴板中没有可翻译文本。");
            return;
        }

        await TranslateSelectionAsync(selection, validation, cancellationToken);
    }

    public async Task TryShowFloatingButtonAsync(
        int startX,
        int startY,
        int releaseX,
        int releaseY,
        DateTimeOffset startedAt,
        DateTimeOffset releasedAt,
        bool altDownAtStart,
        bool altHeldDuringDrag,
        bool altDownAtRelease,
        CancellationToken cancellationToken = default)
    {
        if (ShouldIgnorePassiveMouseGesture(altDownAtStart, altHeldDuringDrag, altDownAtRelease))
        {
            return;
        }

        CancelPendingPassiveButton();
        var passiveButtonCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _passiveButtonCts = passiveButtonCts;
        var passiveButtonToken = passiveButtonCts.Token;
        try
        {
            await Task.Delay(PassiveSelectionSettleDelay, passiveButtonToken);
            var decision = _selectionCandidateService.CreateFromMouseGesture(
                startX,
                startY,
                releaseX,
                releaseY,
                startedAt,
                releasedAt,
                altDownAtStart,
                altHeldDuringDrag,
                altDownAtRelease);

            if (!ReferenceEquals(_passiveButtonCts, passiveButtonCts) || passiveButtonToken.IsCancellationRequested)
            {
                return;
            }

            if (decision.ShouldShow && decision.Candidate is not null)
            {
                _overlayManager.ShowFloatingButton(decision.Candidate);
            }
        }
        catch (OperationCanceledException) when (passiveButtonToken.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(_passiveButtonCts, passiveButtonCts))
            {
                _passiveButtonCts = null;
            }

            passiveButtonCts.Dispose();
        }
    }

    public void ClosePassiveUi()
    {
        CancelPendingPassiveButton();
        _overlayManager.CloseFloatingButton();
    }

    public void ClosePassiveUiAfterPointerActivity()
    {
        CancelPendingPassiveButton();
        _overlayManager.CloseFloatingButton();
        _overlayManager.CloseCompletedUnpinnedPopup();
    }

    public void CloseAll()
    {
        CancelPendingPassiveButton();
        _currentRequestCts?.Cancel();
        _overlayManager.CloseAll();
    }

    internal static bool ShouldIgnorePassiveMouseGesture(bool altDownAtStart, bool altHeldDuringDrag, bool altDownAtRelease)
    {
        return !altDownAtStart;
    }

    private void CancelPendingPassiveButton()
    {
        _passiveButtonCts?.Cancel();
        _passiveButtonCts = null;
    }

    private Task TranslateSelectionAsync(
        SelectionResult selection,
        TranslationPopupWindow? popup = null,
        CancellationToken cancellationToken = default)
    {
        var validation = SelectionTextValidator.Validate(selection.Text, _settingsService.Current);
        return TranslateSelectionAsync(selection, validation, cancellationToken, popup);
    }

    private async Task TranslateCandidateAsync(SelectionCandidate candidate, CancellationToken cancellationToken = default)
    {
        _currentRequestCts?.Cancel();
        _overlayManager.CloseFloatingButton();
        var loadingStateText = BuildLoadingStateText(_settingsService.Current);
        const string loadingBodyText = "正在翻译";
        var popup = _overlayManager.ShowCandidateLoadingPopup(candidate, loadingStateText, loadingBodyText);
        await popup.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render, cancellationToken);

        var (selection, validation) = await _selectionOrchestrator.ReadForCandidateTriggerAsync(
            candidate.ForegroundWindow,
            cancellationToken);
        if (!selection.Success || !validation.IsValid)
        {
            popup.SetError(validation.Message ?? selection.Message ?? "没有检测到可翻译文本。可以复制文本后再试。", showSettings: false);
            return;
        }

        await TranslateSelectionAsync(selection, validation, cancellationToken, popup);
    }

    private async Task TranslateSelectionAsync(
        SelectionResult selection,
        SelectionValidationResult validation,
        CancellationToken cancellationToken = default,
        TranslationPopupWindow? existingPopup = null)
    {
        if (selection.Text is null)
        {
            return;
        }

        _currentRequestCts?.Cancel();
        using var requestCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _currentRequestCts = requestCts;
        var requestToken = requestCts.Token;

        try
        {
            var loadingStateText = BuildLoadingStateText(_settingsService.Current);
            var loadingBodyText = validation.IsSoftLimitExceeded ? "文本较长，翻译可能需要更久…" : "正在翻译";
            var popup = existingPopup ?? _overlayManager.ShowPopup(selection, loadingStateText, loadingBodyText);
            _currentPopup = popup;
            _popupSelections[popup] = selection;
            if (existingPopup is not null)
            {
                popup.SetSourcePreview(selection.Text);
                popup.SetLoading(loadingStateText, loadingBodyText);
            }


            _ = Task.Delay(TimeSpan.FromSeconds(8), requestToken)
                .ContinueWith(task =>
                {
                    if (!task.IsCanceled)
                    {
                        popup.Dispatcher.Invoke(() =>
                        {
                            if (!requestToken.IsCancellationRequested)
                            {
                                popup.SetLongRunning();
                            }
                        });
                    }
                }, TaskScheduler.Default);

            var request = new TranslationRequest(selection.Text);
            var provider = _settingsService.Current.Api.Provider;

            var pendingStreamDelta = new StringBuilder();
            var lastStreamFlush = DateTimeOffset.MinValue;
            var streamFlushInterval = TimeSpan.FromMilliseconds(40);
            var result = await _translationService.TranslateStreamAsync(
                request,
                async (streamEvent, token) =>
                {
                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    switch (streamEvent.Kind)
                    {
                        case TranslationStreamEventKind.Delta when streamEvent.DeltaText is not null:
                            pendingStreamDelta.Append(streamEvent.DeltaText);
                            var now = DateTimeOffset.UtcNow;
                            if (now - lastStreamFlush < streamFlushInterval)
                            {
                                return;
                            }

                            var deltaText = pendingStreamDelta.ToString();
                            pendingStreamDelta.Clear();
                            lastStreamFlush = now;
                            await InvokePopupAsync(popup, token, () => popup.AppendTranslationDelta(deltaText));
                            break;
                        case TranslationStreamEventKind.Completed when streamEvent.CurrentText is not null:
                            var finalDelta = pendingStreamDelta.ToString();
                            pendingStreamDelta.Clear();
                            await InvokePopupAsync(
                                popup,
                                token,
                                () =>
                                {
                                    if (!string.IsNullOrEmpty(finalDelta))
                                    {
                                        popup.AppendTranslationDelta(finalDelta);
                                    }

                                    popup.CompleteStreamingTranslation(streamEvent.CurrentText);
                                });
                            break;
                        case TranslationStreamEventKind.Failed when streamEvent.Result is not null:
                            pendingStreamDelta.Clear();
                            await InvokePopupAsync(
                                popup,
                                token,
                                () =>
                                {
                                    popup.SetError(
                                        streamEvent.Result.UserMessage ?? "翻译失败，请稍后重试。",
                                        showSettings: true);
                                });
                            break;
                    }
                },
                requestToken);

            requestToken.ThrowIfCancellationRequested();
            if (result.Success && result.TranslatedText is not null)
            {
                popup.CompleteStreamingTranslation(result.TranslatedText);
                await _historyService.SaveAsync(selection.Text, result.TranslatedText, provider, requestToken);
            }
            else if (result.ErrorKind != TranslationErrorKind.Cancelled)
            {
                popup.SetError(
                    result.UserMessage ?? "翻译失败，请稍后重试。",
                    showSettings: true);
            }
        }
        catch (OperationCanceledException) when (requestToken.IsCancellationRequested)
        {
        }
        finally
        {
            requestCts.Cancel();
            if (ReferenceEquals(_currentRequestCts, requestCts))
            {
                _currentPopup = null;
                _currentRequestCts = null;
            }
        }
    }

    private static async Task InvokePopupAsync(TranslationPopupWindow popup, CancellationToken token, Action update)
    {
        await popup.Dispatcher.InvokeAsync(
            () =>
            {
                if (!token.IsCancellationRequested)
                {
                    update();
                }
            },
            DispatcherPriority.Background,
            token);
    }

    internal static string BuildLoadingStateText(AppSettings settings)
    {
        var channel = settings.Api.Provider == "NllbCommunity" ? "NLLB 社区翻译" : "火山网页翻译";
        return $"正在翻译 ({channel})...";
    }
}
