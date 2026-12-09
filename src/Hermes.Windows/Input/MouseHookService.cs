using System.Diagnostics;
using System.Runtime.InteropServices;
using Hermes.Windows.Infrastructure;

namespace Hermes.Windows.Input;

public sealed class MouseHookService : IDisposable
{
    internal static readonly TimeSpan ModifierStartTolerance = TimeSpan.FromMilliseconds(180);

    private readonly AppLogger _logger;
    private readonly NativeMethods.HookProc _hookProc;
    private IntPtr _hookHandle;
    private NativeMethods.POINT _downPoint;
    private DateTimeOffset _downAt;
    private bool _isLeftDown;
    private bool _hasMoved;
    private bool _altDownAtStart;
    private bool _altHeldDuringDrag;

    public MouseHookService(AppLogger logger)
    {
        _logger = logger;
        _hookProc = HookCallback;
    }

    public event EventHandler<MousePointEventArgs>? SelectionGestureCompleted;

    public event EventHandler<MouseActivityEventArgs>? UserActivity;

    public void Start()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            return;
        }

        using var currentProcess = Process.GetCurrentProcess();
        using var currentModule = currentProcess.MainModule;
        var moduleHandle = NativeMethods.GetModuleHandle(currentModule?.ModuleName);
        _hookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WhMouseLl, _hookProc, moduleHandle, 0);
        if (_hookHandle == IntPtr.Zero)
        {
            _logger.Warning($"Failed to install mouse hook: {Marshal.GetLastWin32Error()}");
        }
    }

    public void Stop()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
    }

    public void Dispose()
    {
        Stop();
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                var message = wParam.ToInt32();
                var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                HandleMouseMessage(message, data.pt, data.time);
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Mouse hook callback failed.", ex);
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void HandleMouseMessage(int message, NativeMethods.POINT point, uint messageTimeMs)
    {
        switch (message)
        {
            case NativeMethods.WmLButtonDown:
                _downAt = DateTimeOffset.Now;
                _altDownAtStart = ShouldAcceptModifierAtSelectionStart(
                    KeyboardModifierState.IsAltPhysicallyDown(),
                    KeyboardModifierState.WasAltDownAt(messageTimeMs, ModifierStartTolerance));
                _isLeftDown = ShouldTrackSelectionGesture(_altDownAtStart);
                _hasMoved = false;
                _altHeldDuringDrag = _altDownAtStart;
                _downPoint = point;
                UserActivity?.Invoke(this, new MouseActivityEventArgs(point.X, point.Y, message));
                break;
            case NativeMethods.WmMouseMove:
                if (_isLeftDown && Distance(_downPoint, point) > 8)
                {
                    _hasMoved = true;
                }

                break;
            case NativeMethods.WmLButtonUp:
                var completedSelectionGesture = false;
                var modifierDownAtRelease = _altDownAtStart && KeyboardModifierState.IsAltDown();

                if (_isLeftDown && _hasMoved && ShouldEmitSelectionGesture(_altDownAtStart, _altHeldDuringDrag, modifierDownAtRelease))
                {
                    completedSelectionGesture = true;
                    SelectionGestureCompleted?.Invoke(
                        this,
                        new MousePointEventArgs(
                            _downPoint.X,
                            _downPoint.Y,
                            point.X,
                            point.Y,
                            _downAt,
                            DateTimeOffset.Now,
                            _altDownAtStart,
                            _altHeldDuringDrag,
                            modifierDownAtRelease));
                }

                _isLeftDown = false;
                _altDownAtStart = false;
                _altHeldDuringDrag = false;
                if (!completedSelectionGesture)
                {
                    UserActivity?.Invoke(this, new MouseActivityEventArgs(point.X, point.Y, message));
                }

                break;
            case NativeMethods.WmMouseWheel:
            case NativeMethods.WmRButtonDown:
                UserActivity?.Invoke(this, new MouseActivityEventArgs(point.X, point.Y, message));
                break;
        }
    }

    private static double Distance(NativeMethods.POINT a, NativeMethods.POINT b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    internal static bool ShouldTrackSelectionGesture(bool altDownAtStart)
    {
        return altDownAtStart;
    }

    internal static bool ShouldEmitSelectionGesture(bool altDownAtStart, bool altHeldDuringDrag, bool altDownAtRelease)
    {
        return altDownAtStart;
    }

    internal static bool IsModifierTimingCompatible(DateTimeOffset mouseDownAt, DateTimeOffset modifierDownAt)
    {
        return modifierDownAt <= mouseDownAt;
    }

    internal static bool ShouldAcceptModifierAtSelectionStart(bool physicallyDown, bool trackedDownAtMouseDown)
    {
        return physicallyDown && trackedDownAtMouseDown;
    }
}

public sealed class MouseActivityEventArgs : EventArgs
{
    public MouseActivityEventArgs(int x, int y, int message)
    {
        X = x;
        Y = y;
        Message = message;
    }

    public int X { get; }

    public int Y { get; }

    public int Message { get; }
}

public sealed class MousePointEventArgs : EventArgs
{
    public MousePointEventArgs(
        int startX,
        int startY,
        int x,
        int y,
        DateTimeOffset startedAt,
        DateTimeOffset releasedAt,
        bool altDownAtStart,
        bool altHeldDuringDrag,
        bool altDownAtRelease)
    {
        StartX = startX;
        StartY = startY;
        X = x;
        Y = y;
        StartedAt = startedAt;
        ReleasedAt = releasedAt;
        AltDownAtStart = altDownAtStart;
        AltHeldDuringDrag = altHeldDuringDrag;
        AltDownAtRelease = altDownAtRelease;
    }

    public int StartX { get; }

    public int StartY { get; }

    public int X { get; }

    public int Y { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset ReleasedAt { get; }

    public bool AltDownAtStart { get; }

    public bool AltHeldDuringDrag { get; }

    public bool AltDownAtRelease { get; }
}
