using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PitMedic;

public partial class MainWindow
{
    private bool _inAppUpdateHooked;

    static MainWindow()
    {
        EventManager.RegisterClassHandler(
            typeof(MainWindow),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnMainWindowLoadedForInAppUpdate));

        // v0.6.0.1 wired this button directly to the browser. Intercept the routed
        // click at the Button class level before the legacy instance handler runs,
        // keeping the update download, verification, and install handoff in PitMedic.
        EventManager.RegisterClassHandler(
            typeof(Button),
            Button.ClickEvent,
            new RoutedEventHandler(OnButtonClickForInAppUpdate));
    }

    private static void OnMainWindowLoadedForInAppUpdate(object sender, RoutedEventArgs e)
    {
        if (sender is MainWindow window)
            window.ConfigureInAppUpdateUi();
    }

    private static void OnButtonClickForInAppUpdate(object sender, RoutedEventArgs e)
    {
        if (e.Handled || sender is not Button button) return;
        var content = button.Content as string;
        if (!string.Equals(content, "Download update", StringComparison.Ordinal)
            && !string.Equals(content, "Install update", StringComparison.Ordinal))
            return;

        if (Window.GetWindow(button) is not MainWindow window || window._availableUpdate is null)
            return;

        e.Handled = true;
        window.OpenInAppUpdate(window._availableUpdate);
    }

    private void OpenInAppUpdate(PitMedic.Services.AvailableUpdate update)
    {
        var window = new UpdateInstallWindow(update) { Owner = this };
        window.ShowDialog();
    }

    private void ConfigureInAppUpdateUi()
    {
        RenameUpdateAction();
        if (_availableUpdate is not null)
            ApplyContainedUpdateCopy(_availableUpdate);

        if (_inAppUpdateHooked) return;
        _inAppUpdateHooked = true;
        _updates.UpdateAvailable += update => Dispatcher.BeginInvoke(() => ApplyContainedUpdateCopy(update));
    }

    private void ApplyContainedUpdateCopy(PitMedic.Services.AvailableUpdate update)
    {
        if (_availableUpdate is null || !string.Equals(_availableUpdate.Version, update.Version, StringComparison.OrdinalIgnoreCase))
            return;

        UpdateBannerMessage.Text = $"PitMedic {update.Version} is ready. Install it inside PitMedic when you are ready; the package will be downloaded and verified before installation.";
        RenameUpdateAction();
    }

    private void RenameUpdateAction()
    {
        var button = FindVisualDescendant<Button>(this, candidate =>
            string.Equals(candidate.Content as string, "Download update", StringComparison.Ordinal));
        if (button is not null)
            button.Content = "Install update";
    }

    private static T? FindVisualDescendant<T>(DependencyObject parent, Func<T, bool> predicate) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match && predicate(match)) return match;
            var nested = FindVisualDescendant(child, predicate);
            if (nested is not null) return nested;
        }
        return null;
    }
}
