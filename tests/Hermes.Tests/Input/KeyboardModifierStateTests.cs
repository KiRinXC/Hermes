using Hermes.Windows.Infrastructure;
using Hermes.Windows.Input;

namespace Hermes.Tests.Input;

public static class KeyboardModifierStateTests
{
    public static void Register(TestSuite suite)
    {
        suite.Add("passive selection tracks left and right Alt and ignores Ctrl", TracksLowLevelHookEvents);
        suite.Add("overlapping Alt presses share one uninterrupted gesture interval", TracksOverlappingAltKeys);
        suite.Add("keyboard modifier state resolves selection start release order", ResolvesSelectionStartReleaseOrder);
        suite.Add("keyboard hook ignores modifier only activity", IgnoresModifierOnlyActivity);
    }

    private static void TracksLowLevelHookEvents()
    {
        KeyboardModifierState.ResetTrackedState();
        KeyboardModifierState.NoteKeyState(NativeMethods.VkLControl, isDown: true, messageTimeMs: 1000);
        KeyboardModifierState.NoteKeyState(NativeMethods.VkRControl, isDown: true, messageTimeMs: 1001);
        TestAssert.False(KeyboardModifierState.WasAltDownAt(1002, TimeSpan.Zero, allowCurrentStateFallback: false));
        foreach (var altKey in new[] { NativeMethods.VkLMenu, NativeMethods.VkRMenu, NativeMethods.VkMenu })
        {
            KeyboardModifierState.NoteKeyState((uint)altKey, isDown: true, messageTimeMs: 1100);
            TestAssert.True(KeyboardModifierState.WasAltDownAt(1150, TimeSpan.Zero, allowCurrentStateFallback: false));
            KeyboardModifierState.NoteKeyState((uint)altKey, isDown: false, messageTimeMs: 1200);
            TestAssert.False(KeyboardModifierState.WasAltDownAt(1250, TimeSpan.Zero, allowCurrentStateFallback: false));
            KeyboardModifierState.ResetTrackedState();
        }
    }

    private static void TracksOverlappingAltKeys()
    {
        KeyboardModifierState.ResetTrackedState();
        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, true, 100);
        KeyboardModifierState.NoteKeyState(NativeMethods.VkRMenu, true, 120);
        KeyboardModifierState.NoteKeyState(NativeMethods.VkRMenu, true, 130);
        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, false, 140);
        KeyboardModifierState.NoteKeyState(NativeMethods.VkRMenu, false, 160);
        TestAssert.True(KeyboardModifierState.WasAltDownAt(110, TimeSpan.Zero, allowCurrentStateFallback: false));
        TestAssert.True(KeyboardModifierState.WasAltDownAt(150, TimeSpan.Zero, allowCurrentStateFallback: false));
        TestAssert.False(KeyboardModifierState.WasAltDownAt(170, TimeSpan.Zero, allowCurrentStateFallback: false));
        KeyboardModifierState.ResetTrackedState();
    }

    private static void ResolvesSelectionStartReleaseOrder()
    {
        var tolerance = TimeSpan.FromMilliseconds(180);
        KeyboardModifierState.ResetTrackedState();

        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, isDown: true, messageTimeMs: 1_000);
        TestAssert.True(KeyboardModifierState.WasAltDownAt(messageTimeMs: 1_100, tolerance));

        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, isDown: false, messageTimeMs: 1_200);
        TestAssert.True(KeyboardModifierState.WasAltDownAt(messageTimeMs: 1_100, tolerance));
        TestAssert.False(KeyboardModifierState.WasAltDownAt(messageTimeMs: 1_400, tolerance));

        KeyboardModifierState.ResetTrackedState();
        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, isDown: true, messageTimeMs: 2_060);
        TestAssert.False(KeyboardModifierState.WasAltDownAt(messageTimeMs: 2_000, tolerance));

        KeyboardModifierState.ResetTrackedState();
        KeyboardModifierState.NoteKeyState(NativeMethods.VkLMenu, isDown: true, messageTimeMs: 2_260);
        TestAssert.False(KeyboardModifierState.WasAltDownAt(messageTimeMs: 2_000, tolerance));

        KeyboardModifierState.ResetTrackedState();
    }

    private static void IgnoresModifierOnlyActivity()
    {
        TestAssert.False(KeyboardHookService.ShouldRaiseUserActivity(NativeMethods.VkLMenu, isDown: true));
        TestAssert.False(KeyboardHookService.ShouldRaiseUserActivity(NativeMethods.VkRMenu, isDown: true));
        TestAssert.False(KeyboardHookService.ShouldRaiseUserActivity(NativeMethods.VkLControl, isDown: true));
        TestAssert.False(KeyboardHookService.ShouldRaiseUserActivity((uint)'A', isDown: false));
        TestAssert.True(KeyboardHookService.ShouldRaiseUserActivity((uint)'A', isDown: true));
    }
}
