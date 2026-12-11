using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PitMedic.Models;

namespace PitMedic;

public partial class FindingsView : UserControl
{
    private const string AllSoftware = "All software";
    private IReadOnlyList<IncidentSummary> _items = [];
    private bool _updatingFilters;
    private bool _loadFailed;

    public event Action<IncidentSummary>? ReviewRequested;
    public event Action? RefreshRequested;

    public FindingsView()
    {
        InitializeComponent();
    }

    public void UpdateItems(IEnumerable<IncidentSummary> items)
    {
        _items = items.ToArray();
        _loadFailed = false;
        var previous = SoftwareFilter.SelectedItem as string ?? AllSoftware;
        var choices = _items.Select(item => item.Game)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .Prepend(AllSoftware)
            .ToArray();
        _updatingFilters = true;
        SoftwareFilter.ItemsSource = choices;
        SoftwareFilter.SelectedItem = choices.FirstOrDefault(name =>
            name.Equals(previous, StringComparison.OrdinalIgnoreCase)) ?? AllSoftware;
        _updatingFilters = false;
        Refresh();
    }

    public void ShowLoadFailure()
    {
        _loadFailed = true;
        Refresh();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke();

    public void ShowFindings(bool history, string? software = null)
    {
        _updatingFilters = true;
        (history ? HistoryTab : ReviewTab).IsChecked = true;
        if (SoftwareFilter.ItemsSource is IEnumerable<string> choices)
            SoftwareFilter.SelectedItem = choices.FirstOrDefault(name =>
                name.Equals(software, StringComparison.OrdinalIgnoreCase)) ?? AllSoftware;
        StatusFilter.SelectedIndex = 0;
        _updatingFilters = false;
        Refresh();
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (!_updatingFilters && FindingList is not null) Refresh();
    }

    private void Refresh()
    {
        var history = HistoryTab.IsChecked == true;
        var software = SoftwareFilter.SelectedItem as string ?? AllSoftware;
        var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag as string;
        StatusFilterGroup.Visibility = history ? Visibility.Visible : Visibility.Collapsed;
        var selectedFolder = (FindingList.SelectedItem as FindingRow)?.Incident.Folder;
        var rows = _items.Where(item => (history ? MatchesStatus(item, status) : MainWindow.NeedsReview(item))
                                     && (software == AllSoftware || software.Equals(item.Game, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new FindingRow(item)).ToArray();
        FindingList.ItemsSource = rows;
        if (selectedFolder is not null)
            FindingList.SelectedItem = rows.FirstOrDefault(row => row.Incident.Folder.Equals(selectedFolder, StringComparison.OrdinalIgnoreCase));
        var count = rows.Length == 1 ? "1 finding" : $"{rows.Length} findings";
        ResultsText.Text = history ? count : $"{count} to review from the last 48 hours";
        if (_loadFailed) ResultsText.Text = "Could not refresh saved findings.";
        EmptyText.Text = _loadFailed ? "Try refreshing again." : history ? "No findings match these filters." : "Nothing needs review here.";
        EmptyText.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static bool MatchesStatus(IncidentSummary incident, string? status) => status switch
    {
        "RepairAvailable" => incident.RepairAvailable && !incident.IsResolved && !incident.IsDismissed,
        "Captured" => !incident.IsResolved && !incident.IsDismissed && !incident.RepairAvailable,
        "IsResolved" => incident.IsResolved && !incident.IsDismissed,
        "IsDismissed" => incident.IsDismissed,
        _ => true
    };

    private void Review_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FindingRow row }) ReviewRequested?.Invoke(row.Incident);
    }

    private void Findings_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.OriginalSource is Button || FindingList.SelectedItem is not FindingRow row)
            return;
        e.Handled = true;
        ReviewRequested?.Invoke(row.Incident);
    }

    private sealed record FindingRow(IncidentSummary Incident)
    {
        public string Category => Incident.Category;
        public string Game => Incident.Game;
        public string LocalTime => Incident.Timestamp.ToLocalTime().ToString("MMM d, yyyy · h:mm tt");
        public string HistoryStatus => Incident.IsDismissed ? "Acknowledged"
            : !string.IsNullOrWhiteSpace(Incident.ResolutionText) && Incident.IsResolved ? Incident.ResolutionText
            : Incident.HistoryStatus;
    }
}
