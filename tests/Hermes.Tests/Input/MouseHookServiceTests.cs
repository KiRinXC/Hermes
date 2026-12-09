using Hermes.Windows.Input;

namespace Hermes.Tests.Input;

public static class MouseHookServiceTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("mouse hook requires modifier before dragging but allows release in any order", RequiresModifierBeforeDraggingButAllowsReleaseOrder);
        suite.Add("mouse hook requires modifier already down at selection start", RequiresModifierAlreadyDownAtSelectionStart);
        suite.Add("mouse hook rejects stale modifier state when key is not physically down", RejectsStaleModifierState);
    }

    private static void RequiresModifierBeforeDraggingButAllowsReleaseOrder()
    {
        TestAssert.False(MouseHookService.ShouldTrackSelectionGesture(altDownAtStart: false));
        TestAssert.True(MouseHookService.ShouldTrackSelectionGesture(altDownAtStart: true));

        TestAssert.False(MouseHookService.ShouldEmitSelectionGesture(
            altDownAtStart: false,
            altHeldDuringDrag: false,
            altDownAtRelease: false));
        TestAssert.True(MouseHookService.ShouldEmitSelectionGesture(
            altDownAtStart: true,
            altHeldDuringDrag: false,
            altDownAtRelease: false));
    }

    private static void RequiresModifierAlreadyDownAtSelectionStart()
    {
        var mouseDownAt = DateTimeOffset.Now;
        TestAssert.True(MouseHookService.IsModifierTimingCompatible(mouseDownAt, mouseDownAt.AddMilliseconds(-120)));
        TestAssert.False(MouseHookService.IsModifierTimingCompatible(mouseDownAt, mouseDownAt.AddMilliseconds(60)));
        TestAssert.False(MouseHookService.IsModifierTimingCompatible(mouseDownAt, mouseDownAt.AddMilliseconds(260)));
    }

    private static void RejectsStaleModifierState()
    {
        TestAssert.False(MouseHookService.ShouldAcceptModifierAtSelectionStart(
            physicallyDown: false,
            trackedDownAtMouseDown: true));
        TestAssert.False(MouseHookService.ShouldAcceptModifierAtSelectionStart(
            physicallyDown: true,
            trackedDownAtMouseDown: false));
        TestAssert.True(MouseHookService.ShouldAcceptModifierAtSelectionStart(
            physicallyDown: true,
            trackedDownAtMouseDown: true));
    }
}
