using System.Drawing;
using System.Windows;
using Forms = System.Windows.Forms;

namespace PitMedic.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Icon _trayImage;
    private readonly MainWindow _window;
    private readonly Action _exit;
    private AvailableUpdate? _notificationUpdate;
    private bool _disposed;

    public TrayIconService(MainWindow window, Action exit)
    {
        _window = window;
        _exit = exit;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open PitMedic", null, (_, _) => ShowWindow());
        menu.Items.Add("Settings", null, (_, _) => _window.Dispatcher.Invoke(_window.OpenSettingsDialog));
        menu.Items.Add("Issue history", null, (_, _) => _window.Dispatcher.Invoke(_window.OpenIncidentHistory));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => _exit());

        _trayImage = LoadTrayImage();

        _icon = new Forms.NotifyIcon
        {
            Text = "PitMedic — Performance & Reliability Monitor",
            Icon = _trayImage,
            Visible = true,
            ContextMenuStrip = menu
        };
        _icon.DoubleClick += (_, _) => ShowWindow();
        _icon.BalloonTipClicked += (_, _) => _window.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_notificationUpdate is not { } update) return;
            _notificationUpdate = null;
            ShowWindow();
            _ = _window.RequestUpdateInstallAsync(update);
        }));
        _window.UpdateNotification += NotifyUpdate;
    }

    private void NotifyUpdate(AvailableUpdate update)
    {
        // The banner is the notification while PitMedic is in use.
        if (_disposed || _window.IsActive || _window.OwnedWindows.Cast<Window>().Any(window => window.IsActive))
            return;
        _notificationUpdate = update;
        try
        {
            _icon.ShowBalloonTip(8000, $"PitMedic {update.Version} is available",
                "Click to download and install. PitMedic will restart after installation.",
                Forms.ToolTipIcon.Info);
        }
        catch (Exception ex) { AppLog.Write($"Could not show update notification ({ex.GetType().Name})."); }
    }

    private static Icon LoadTrayImage()
    {
        // Read the packaged image directly; shell associations may cache an older EXE icon.
        try
        {
            var resource = Application.GetResourceStream(
                new Uri("pack://application:,,,/Assets/PitMedic.ico", UriKind.Absolute));
            if (resource is not null)
            {
                using var stream = resource.Stream;
                using var image = new Icon(stream, Forms.SystemInformation.SmallIconSize);
                return (Icon)image.Clone();
            }
        }
        catch { }
        return (Icon)SystemIcons.Application.Clone();
    }

    private void ShowWindow()
    {
        _window.Dispatcher.Invoke(() =>
        {
            _window.Show();
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _window.Activate();
        });
    }


    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _window.UpdateNotification -= NotifyUpdate;
        _icon.Visible = false;
        _icon.Dispose();
        _trayImage.Dispose();
    }
}
