using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class MainWindow
{
    private readonly UpdatePackage _package = new();
    private AvailableUpdate? _availableUpdate;
    private CancellationTokenSource? _download;
    private bool _automaticDownload;
    private bool _updateReady;
    private bool _installRequested;
    private bool _launchingInstaller;

    internal event Action<AvailableUpdate>? UpdateNotification;

    private void ShowAvailableUpdate(AvailableUpdate update)
    {
        if (_availableUpdate == update)
        {
            if (!_updateReady && _download is null && !_launchingInstaller &&
                _monitoring.Settings.Current.AutoDownloadEnabled)
                _ = DownloadUpdateAsync(update, automatic: true);
            return;
        }

        _download?.Cancel();
        _download = null;
        _availableUpdate = update;
        _updateReady = false;
        _installRequested = false;
        UpdateBannerTitle.Text = $"PitMedic {update.Version} is available";
        UpdateBannerMessage.Text = $"You’re running {AppInfo.Version}. PitMedic will restart after installation.";
        UpdateAction.Content = "Download & install";
        UpdateBanner.Visibility = Visibility.Visible;
        UpdateNotification?.Invoke(update);
        if (_monitoring.Settings.Current.AutoDownloadEnabled)
            _ = DownloadUpdateAsync(update, automatic: true);
    }

    private async Task DownloadUpdateAsync(AvailableUpdate update, bool automatic)
    {
        using var cancel = new CancellationTokenSource();
        _download = cancel;
        _automaticDownload = automatic;
        UpdateAction.Content = _installRequested ? "Cancel" : "Install when ready";
        UpdateBannerMessage.Text = "Downloading update…";
        var progress = new Progress<int>(percent =>
        {
            if (_download != cancel) return;
            UpdateBannerMessage.Text = percent == 100 ? "Verifying installer…" : $"Downloading update… {percent}%";
        });

        var prepared = false;
        try
        {
            await Task.Run(() => _package.PrepareAsync(update, progress, cancel.Token), cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            if (_download != cancel) return;
            _updateReady = true;
            prepared = true;
            UpdateBannerTitle.Text = $"PitMedic {update.Version} is ready";
            UpdateBannerMessage.Text = "Download verified. PitMedic will restart after installation.";
            UpdateAction.Content = "Install update";
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            if (_download == cancel) UpdateBannerMessage.Text = "Download canceled.";
        }
        catch (Exception ex)
        {
            AppLog.Write($"Update download failed ({ex.GetType().Name}).");
            if (_download == cancel)
                UpdateBannerMessage.Text = ex is InvalidDataException
                    ? "Verification failed. Nothing was installed."
                    : "Couldn’t download the update. Try again later.";
        }
        finally
        {
            if (_download == cancel)
            {
                _download = null;
                if (!_updateReady)
                {
                    _installRequested = false;
                    UpdateAction.Content = "Download & install";
                }
            }
        }

        if (prepared && _availableUpdate == update && _updateReady && _installRequested && !cancel.IsCancellationRequested)
            await LaunchUpdateAsync(update);
    }

    private bool CanInstallUpdate()
    {
        if (_monitoring.CurrentRepair?.IsActive == true)
        {
            UpdateBannerMessage.Text = "Finish the current repair before installing the update.";
            return false;
        }
        if (GameDefinition.Supported.Any(game => _monitoring.IsGameRunning(game.Kind)))
        {
            UpdateBannerMessage.Text = "Close your running simulator before installing the update.";
            return false;
        }
        return true;
    }

    internal async Task RequestUpdateInstallAsync(AvailableUpdate update)
    {
        if (_availableUpdate != update || _launchingInstaller || !CanInstallUpdate()) return;
        _installRequested = true;
        if (_download is not null)
        {
            // A click during an automatic download makes that same download user-requested.
            _automaticDownload = false;
            UpdateAction.Content = "Cancel";
            return;
        }
        if (_updateReady) await LaunchUpdateAsync(update);
        else await DownloadUpdateAsync(update, automatic: false);
    }

    private async Task LaunchUpdateAsync(AvailableUpdate update)
    {
        if (_launchingInstaller || _availableUpdate != update || !_installRequested) return;
        _installRequested = false;
        if (!CanInstallUpdate()) return;

        _launchingInstaller = true;
        UpdateAction.IsEnabled = false;
        UpdateBannerMessage.Text = "Verifying installer…";
        try
        {
            // Recheck the cached bytes and publisher, keeping the verified file open
            // without write/delete sharing until Windows starts it.
            using var verified = await Task.Run(() => _package.OpenVerifiedInstaller(update));
            if (_availableUpdate != update || !CanInstallUpdate()) return;
            UpdateBannerMessage.Text = "Starting installer. Windows may ask for administrator approval.";
            using var installer = Process.Start(new ProcessStartInfo
            {
                FileName = verified.Name,
                Arguments = "/SILENT /NORESTART /CLOSEAPPLICATIONS /RESTARTPITMEDIC=1",
                WorkingDirectory = Path.GetDirectoryName(verified.Name)!,
                UseShellExecute = true,
                Verb = "runas"
            }) ?? throw new InvalidOperationException("Windows did not start the installer.");

            // The installer also has a maintenance mutex/repair-aware shutdown guard.
            AppLog.Write($"Starting verified PitMedic {update.Version} update.");
            AllowCloseAndClose();
            Application.Current.Shutdown();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            if (_availableUpdate == update)
                UpdateBannerMessage.Text = "Installation canceled. You can try again.";
        }
        catch (Exception ex)
        {
            AppLog.Write($"Could not start the update ({ex.GetType().Name}).");
            if (_availableUpdate != update) return;
            if (ex is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                _updateReady = false;
                UpdateBannerTitle.Text = $"PitMedic {update.Version} is available";
                UpdateBannerMessage.Text = "Couldn’t verify the installer. Download it again.";
                UpdateAction.Content = "Download & install";
            }
            else UpdateBannerMessage.Text = "Couldn’t start the installer. Try again.";
        }
        finally
        {
            _launchingInstaller = false;
            UpdateAction.IsEnabled = true;
        }
    }

    private async void DownloadUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not { } update) return;
        if (_download is not null && _installRequested)
        {
            _installRequested = false;
            _download.Cancel();
            return;
        }
        await RequestUpdateInstallAsync(update);
    }

    private void UpdateDetails_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not null) OpenExternalUrl(_availableUpdate.ReleaseUri.AbsoluteUri);
    }

    private void UpdateBannerDismiss_Click(object sender, RoutedEventArgs e)
    {
        _installRequested = false;
        _download?.Cancel();
        _download = null;
        if (_availableUpdate is not null) _updates.Dismiss(_availableUpdate.Version);
        _availableUpdate = null;
        UpdateBanner.Visibility = Visibility.Collapsed;
    }
}
