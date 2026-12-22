using System.Windows;
using PitMedic.Services;

namespace PitMedic;

public partial class MainWindow
{
    private readonly UpdatePackage _package = new();
    private AvailableUpdate? _availableUpdate;
    private CancellationTokenSource? _download;
    private bool _automaticDownload;
    private bool _updateReady;

    private void ShowAvailableUpdate(AvailableUpdate update)
    {
        if (_availableUpdate == update && (_updateReady || _download is not null)) return;
        _download?.Cancel();
        _download = null;
        _availableUpdate = update;
        _updateReady = false;
        UpdateBannerTitle.Text = $"PitMedic {update.Version} is available";
        UpdateBannerMessage.Text = $"You’re running {AppInfo.Version}.";
        UpdateAction.Content = "Download update";
        UpdateBanner.Visibility = Visibility.Visible;
        if (_monitoring.Settings.Current.AutoDownloadEnabled)
            _ = DownloadUpdateAsync(update, automatic: true);
    }

    private async Task DownloadUpdateAsync(AvailableUpdate update, bool automatic)
    {
        using var cancel = new CancellationTokenSource();
        _download = cancel;
        _automaticDownload = automatic;
        UpdateAction.Content = "Cancel";
        UpdateBannerMessage.Text = "Downloading update…";
        var progress = new Progress<int>(percent =>
        {
            if (_download != cancel) return;
            UpdateBannerMessage.Text = percent == 100 ? "Verifying installer…" : $"Downloading update… {percent}%";
        });

        try
        {
            await Task.Run(() => _package.PrepareAsync(update, progress, cancel.Token), cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            if (_download != cancel) return;
            _updateReady = true;
            UpdateBannerTitle.Text = $"PitMedic {update.Version} is ready";
            UpdateBannerMessage.Text = "Download verified. Open the installer when you’re ready.";
            UpdateAction.Content = "Show installer";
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
                if (!_updateReady) UpdateAction.Content = "Download update";
            }
        }
    }

    private async void DownloadUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not { } update) return;
        if (_download is not null) { _download.Cancel(); return; }
        if (!_updateReady) { _ = DownloadUpdateAsync(update, automatic: false); return; }

        UpdateAction.IsEnabled = false;
        try
        {
            var path = await Task.Run(() => _package.VerifiedFile(update));
            if (_availableUpdate != update || !IsVisible) return;
            UpdateBannerMessage.Text = $"Run {Path.GetFileName(path)} when you’re ready.";
            OpenExternalUrl(Path.GetDirectoryName(path)!);
        }
        catch (Exception ex)
        {
            AppLog.Write($"Could not confirm update file ({ex.GetType().Name}).");
            if (_availableUpdate != update) return;
            _updateReady = false;
            UpdateBannerMessage.Text = "Download the update again to verify it.";
            UpdateAction.Content = "Download update";
        }
        finally { UpdateAction.IsEnabled = true; }
    }

    private void UpdateDetails_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not null) OpenExternalUrl(_availableUpdate.ReleaseUri.AbsoluteUri);
    }

    private void UpdateBannerDismiss_Click(object sender, RoutedEventArgs e)
    {
        _download?.Cancel();
        if (_availableUpdate is not null) _updates.Dismiss(_availableUpdate.Version);
        _availableUpdate = null;
        UpdateBanner.Visibility = Visibility.Collapsed;
    }
}
