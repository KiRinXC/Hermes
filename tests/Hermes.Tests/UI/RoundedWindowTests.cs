using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hermes.Windows.Overlay;
using Hermes.Windows.Tray;
using WpfApplication = System.Windows.Application;
using WpfSize = System.Windows.Size;

namespace Hermes.Tests.UI;

public static class RoundedWindowTests
{
    public static void Register(TestSuite suite) =>
        suite.Add("tray shadows end inside their windows and translation card corners are transparent", CheckWindows);

    private static void CheckWindows()
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                RenderThemes();
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }

    private static void RenderThemes()
    {
        var app = new WpfApplication { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (var theme in new[] { "Light", "Dark" })
        {
            app.Resources.MergedDictionaries.Clear();
            foreach (var file in new[] { "DesignTokens", theme + "Theme", "ComponentStyles" })
            {
                var uri = new Uri($"/Hermes.Windows;component/UI/Themes/{file}.xaml", UriKind.Relative);
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = uri });
            }

            CheckSurface(new TrayNotificationWindow("Hermes", "已在后台运行。选中文本后按 Ctrl+Alt+E 可翻译。"), theme);
            CheckSurface(new TrayMenuWindow(false), theme);
            CheckSurface(new TranslationPopupWindow(), theme);
        }
        app.Shutdown();
    }

    private static void CheckSurface(Window window, string theme)
    {
        try
        {
            // Instantiate the actual Window template, including its background, without showing the HWND.
            new WindowInteropHelper(window).EnsureHandle();
            window.Opacity = 1;
            window.ApplyTemplate();
            var templateRoot = (FrameworkElement)VisualTreeHelper.GetChild(window, 0);
            bool hasTrayShadow = window is TrayNotificationWindow or TrayMenuWindow;
            var card = (Border)window.FindName(hasTrayShadow ? "RootBorder" : "Card");
            card.RenderTransform = Transform.Identity;

            var content = (FrameworkElement)window.Content;
            content.Measure(new WpfSize(double.IsNaN(window.Width) ? double.PositiveInfinity : window.Width, double.PositiveInfinity));
            double width = double.IsNaN(window.Width) ? content.DesiredSize.Width : window.Width;
            double height = double.IsNaN(window.Height) ? content.DesiredSize.Height : window.Height;
            templateRoot.Width = width;
            templateRoot.Height = height;
            templateRoot.Measure(new WpfSize(width, height));
            templateRoot.Arrange(new Rect(0, 0, width, height));
            templateRoot.UpdateLayout();

            foreach (double scale in new[] { 1d, 1.25d, 1.5d })
            {
                int w = (int)Math.Ceiling(width * scale);
                int h = (int)Math.Ceiling(height * scale);
                var bitmap = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                bitmap.Render(templateRoot);
                var pixels = new byte[w * h * 4];
                bitmap.CopyPixels(pixels, w * 4, 0);
                byte Alpha(int x, int y) => pixels[4 * (y * w + x) + 3];
                bool clear = Alpha(0, 0) == 0 && Alpha(w - 1, 0) == 0 && Alpha(0, h - 1) == 0 && Alpha(w - 1, h - 1) == 0;
                if (hasTrayShadow)
                {
                    clear = clear
                        && Enumerable.Range(0, w).All(x => Alpha(x, 0) == 0 && Alpha(x, h - 1) == 0)
                        && Enumerable.Range(0, h).All(y => Alpha(0, y) == 0 && Alpha(w - 1, y) == 0);
                }
                if (!clear || Alpha(w / 2, h / 2) < 128)
                {
                    throw new InvalidOperationException($"Unexpected alpha on {window.GetType().Name}, {theme}, {scale:P0}.");
                }
            }
        }
        finally
        {
            window.Close();
        }
    }
}
