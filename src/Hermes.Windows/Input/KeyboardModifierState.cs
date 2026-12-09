using Hermes.Windows.Infrastructure;

namespace Hermes.Windows.Input;

internal static class KeyboardModifierState
{
    private static int _leftAltDown;
    private static int _rightAltDown;
    private static long _lastAltDownTimeMs;
    private static long _lastAltUpTimeMs;

    public static bool IsAltDown()
    {
        return Volatile.Read(ref _leftAltDown) != 0
            || Volatile.Read(ref _rightAltDown) != 0
            || IsAltPhysicallyDown();
    }

    public static bool IsAltPhysicallyDown()
    {
        return IsKeyDown(NativeMethods.VkMenu)
            || IsKeyDown(NativeMethods.VkLMenu)
            || IsKeyDown(NativeMethods.VkRMenu);
    }

    public static void NoteKeyState(uint virtualKey, bool isDown, uint messageTimeMs = 0)
    {
        if (virtualKey is not (NativeMethods.VkMenu or NativeMethods.VkLMenu or NativeMethods.VkRMenu))
        {
            return;
        }

        var wasDown = _leftAltDown != 0 || _rightAltDown != 0;
        var value = isDown ? 1 : 0;
        if (virtualKey == NativeMethods.VkRMenu)
        {
            Volatile.Write(ref _rightAltDown, value);
        }
        else
        {
            Volatile.Write(ref _leftAltDown, value);
        }

        var nowDown = _leftAltDown != 0 || _rightAltDown != 0;
        if (wasDown != nowDown)
        {
            var eventTimeMs = messageTimeMs == 0 ? Environment.TickCount64 : messageTimeMs;
            RecordTransition(ref _lastAltDownTimeMs, ref _lastAltUpTimeMs, nowDown, eventTimeMs);
        }
    }

    public static bool WasAltDownAt(long messageTimeMs, TimeSpan tolerance, bool allowCurrentStateFallback = true)
    {
        return WasModifierDownAt(
            messageTimeMs,
            tolerance,
            IsAltDown(),
            allowCurrentStateFallback,
            Volatile.Read(ref _lastAltDownTimeMs),
            Volatile.Read(ref _lastAltUpTimeMs));
    }

    public static void ResetTrackedState()
    {
        Interlocked.Exchange(ref _leftAltDown, 0);
        Interlocked.Exchange(ref _rightAltDown, 0);
        Interlocked.Exchange(ref _lastAltDownTimeMs, 0);
        Interlocked.Exchange(ref _lastAltUpTimeMs, 0);
    }

    private static bool IsKeyDown(int virtualKey)
    {
        return (NativeMethods.GetAsyncKeyState(virtualKey) & unchecked((short)0x8000)) != 0;
    }

    private static bool WasModifierDownAt(
        long messageTimeMs,
        TimeSpan tolerance,
        bool isCurrentlyDown,
        bool allowCurrentStateFallback,
        long lastDownTimeMs,
        long lastUpTimeMs)
    {
        if (lastDownTimeMs <= 0 && lastUpTimeMs <= 0)
        {
            return allowCurrentStateFallback && isCurrentlyDown;
        }

        if (lastDownTimeMs <= 0)
        {
            return allowCurrentStateFallback && isCurrentlyDown;
        }

        if (lastDownTimeMs > messageTimeMs)
        {
            return false;
        }

        if (lastUpTimeMs > lastDownTimeMs && lastUpTimeMs <= messageTimeMs)
        {
            return allowCurrentStateFallback && isCurrentlyDown;
        }

        return true;
    }

    private static void RecordTransition(ref long downTargetMs, ref long upTargetMs, bool isDown, long eventTimeMs)
    {
        if (isDown)
        {
            Interlocked.Exchange(ref downTargetMs, eventTimeMs);
        }
        else
        {
            Interlocked.Exchange(ref upTargetMs, eventTimeMs);
        }
    }
}
