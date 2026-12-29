using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public sealed class ConfigurationRepairWindow : Window
{
    private readonly ComboBox _choices;
    private readonly TextBlock _description;
    private readonly Button _restore;
    private readonly Button _apply;
    private readonly MonitoringCoordinator _monitoring;
    private readonly GameKind? _game;
    private readonly Action<IncidentSummary> _openRequest;

    public ConfigurationRepairWindow(MonitoringCoordinator monitoring, GameKind? game, Action<IncidentSummary> openRequest)
    {
        _monitoring = monitoring; _game = game; _openRequest = openRequest;
        Title = "PitMedic · Repair tools";
        Width = 650; Height = 430; MinWidth = 560; MinHeight = 390;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FontSize = 14;
        SetResourceReference(FontFamilyProperty, "BodyFont");
        SetResourceReference(BackgroundProperty, "PanelBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.Children.Add(new TextBlock { Text = game.HasValue ? "Repair a specific problem" : "Windows troubleshooting", FontSize = 25, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock
        {
            Text = game.HasValue
                ? "Close the sim and let updates finish before a repair. Read-only checks can run during gameplay."
                : "Close all sims and let updates finish. Each change needs your approval.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 18)
        });
        var choices = game is GameKind selectedGame
            ? UserRequestedRepairPolicy.OptionsFor(selectedGame).Select(x => new RepairChoice(x.Id, x.Title, x.Description, x.Files.Length > 0))
            : WindowsRepairPolicy.Options.Select(x => new RepairChoice(x.Id, x.Title, x.Summary, false));
        if (game == GameKind.Automobilista2)
            choices = choices.Append(new RepairChoice(Ams2TelemetryPortDiagnostic.Id, Ams2TelemetryPortDiagnostic.Title,
                Ams2TelemetryPortDiagnostic.Description, false, ReadOnly: true));
        _choices = new ComboBox
        {
            ItemsSource = choices
                .Select(x => new ComboBoxItem { Content = x.Title, Tag = x }).ToArray(),
            SelectedIndex = 0, MinHeight = 38
        };
        _description = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 16, 0, 20) };
        _choices.SelectionChanged += (_, _) => ShowDescription();
        panel.Children.Add(_choices); panel.Children.Add(_description);
        var actions = new WrapPanel();
        _apply = new Button { Content = "Review repair", Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(0, 0, 12, 12) };
        _apply.SetResourceReference(StyleProperty, "PrimaryButtonStyle");
        _apply.Click += async (_, _) => await OpenAsync(false);
        _restore = new Button { Content = "Restore last backup", Padding = new Thickness(16, 10, 16, 10), Margin = new Thickness(0, 0, 0, 12),
            ToolTip = "Restore the latest completed backup for the selected repair. Current files are preserved before Restore." };
        _restore.Click += async (_, _) => await OpenAsync(true);
        if (!game.HasValue) _restore.Visibility = Visibility.Collapsed;
        actions.Children.Add(_apply); actions.Children.Add(_restore); panel.Children.Add(actions);
        panel.Children.Add(new TextBlock
        {
            Text = game.HasValue ? "After the repair, check whether the issue happens again." : "Review Windows results at any time in Findings.",
            TextWrapping = TextWrapping.Wrap, FontSize = 12
        });
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        ShowDescription();
    }

    private void ShowDescription()
    {
        var option = (_choices.SelectedItem as ComboBoxItem)?.Tag as RepairChoice;
        _description.Text = option?.Description ?? "";
        if (_restore is not null) _restore.IsEnabled = option?.HasRestore == true;
        if (_apply is not null) _apply.Content = option?.ReadOnly == true ? "Check now"
            : option?.Id == WindowsRepairPolicy.IntegrityCheckId ? "Review check" : "Review repair";
    }

    private async Task OpenAsync(bool restore)
    {
        if ((_choices.SelectedItem as ComboBoxItem)?.Tag is not RepairChoice option || restore && !option.HasRestore) return;
        // A diagnostic is a local snapshot, never a repair incident or a process action.
        if (option.ReadOnly && _game == GameKind.Automobilista2 && option.Id == Ams2TelemetryPortDiagnostic.Id)
        {
            _apply.IsEnabled = false;
            _choices.IsEnabled = false;
            _description.Text = "Checking local UDP listeners…";
            try { _description.Text = await Task.Run(Ams2TelemetryPortDiagnostic.Check); }
            catch (Exception) { _description.Text = "UDP listener information is unavailable. Nothing was changed."; }
            finally { _choices.IsEnabled = true; _apply.IsEnabled = true; }
            return;
        }
        if (_monitoring.CurrentRepair?.IsActive == true)
        { MessageBox.Show(this, "Wait for the current repair to finish.", "PitMedic"); return; }
        var busy = _game is GameKind game
            ? _monitoring.IsGameRunning(game) || game == GameKind.IRacing && IRacingUpdateGuard.IsBusy()
            : GameDefinition.Supported.Any(x => _monitoring.IsGameRunning(x.Kind)) || IRacingUpdateGuard.IsBusy();
        if (busy)
        { MessageBox.Show(this, "Close the simulator and let any update finish, then try again.", "PitMedic"); return; }
        if (!restore && (option.Id is ScoutSettings.Overlay or ScoutSettings.Boot || option.Id.StartsWith(ScoutSettings.Farm + "-", StringComparison.Ordinal))
            && MessageBox.Show(this, option.Description + "\n\nHave you verified these conditions?", "Confirm troubleshooting checks",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            var summary = _game is GameKind selectedGame
                ? _monitoring.CreateConfigurationRepairRequest(selectedGame, option.Id + (restore ? "-restore" : ""))
                : _monitoring.CreateWindowsRepairRequest(option.Id);
            Close();
            _openRequest(summary);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "PitMedic", MessageBoxButton.OK, MessageBoxImage.Information); }
    }

    private sealed record RepairChoice(string Id, string Title, string Description, bool HasRestore, bool ReadOnly = false);
}
