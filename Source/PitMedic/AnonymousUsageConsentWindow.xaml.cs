using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using PitMedic.Services;

namespace PitMedic;

public partial class AnonymousUsageConsentWindow : Window
{
    private readonly AnonymousUsageService _anonymousUsage;

    public AnonymousUsageConsentWindow(AnonymousUsageService anonymousUsage)
    {
        InitializeComponent();
        _anonymousUsage = anonymousUsage;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) DialogResult = false;
        };
    }

    private void Continue_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Preview_Click(object sender, RoutedEventArgs e) =>
        AnonymousUsagePreviewWindow.ShowFor(this, _anonymousUsage);

    private void Privacy_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(AppInfo.PrivacyUrl) { UseShellExecute = true }); }
        catch (Exception ex) { AppLog.Write($"Could not open privacy policy ({ex.GetType().Name})."); }
    }
}
