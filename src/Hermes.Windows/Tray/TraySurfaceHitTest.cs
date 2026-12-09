using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Hermes.Windows.Infrastructure;
using WpfPoint = System.Windows.Point;

namespace Hermes.Windows.Tray;

internal static class TraySurfaceHitTest
{
    public static void Attach(IntPtr hwnd, Border surface)
    {
        var source = HwndSource.FromHwnd(hwnd);
        if (source is null)
        {
            return;
        }

        var radius = surface.CornerRadius.TopLeft;
        var outline = new RectangleGeometry { RadiusX = radius, RadiusY = radius };
        HwndSourceHook hook = HitTest;
        source.AddHook(hook);
        surface.Unloaded += (_, _) =>
        {
            if (!source.IsDisposed)
            {
                source.RemoveHook(hook);
            }
        };

        IntPtr HitTest(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message != NativeMethods.WmNcHitTest || !surface.IsLoaded)
            {
                return IntPtr.Zero;
            }

            var coordinates = lParam.ToInt64();
            var screenPoint = new WpfPoint(unchecked((short)coordinates), unchecked((short)(coordinates >> 16)));
            var bounds = new Rect(surface.RenderSize);
            if (outline.Rect != bounds)
            {
                outline.Rect = bounds;
            }
            if (outline.FillContains(surface.PointFromScreen(screenPoint)))
            {
                return IntPtr.Zero;
            }

            handled = true;
            return new IntPtr(-1); // HTTRANSPARENT: the shadow is outside the interactive card.
        }
    }
}
