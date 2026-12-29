using System.Diagnostics;
using System.Windows;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class RepairPromptWindow : Window
{
    private readonly MonitoringCoordinator _monitoring;
    private readonly IncidentSummary _summary;
    private readonly RepairPlan? _plan;
    private readonly string? _diagnosticLibraryUrl;

    public RepairPromptWindow(MonitoringCoordinator monitoring, IncidentSummary summary)
    {
        InitializeComponent();
        _monitoring = monitoring;
        _summary = summary;
        var incident = monitoring.GetIncident(summary.Folder);
        _plan = incident is not null ? RepairPlanner.TryCreateFromIncident(incident) : null;
        if (_plan is not null && _plan.References.Count == 0)
            _plan = _plan with { References = RepairKnowledgeBase.ReferencesForPlan(_plan.Id) };
        _diagnosticLibraryUrl = _plan is null ? null : RepairKnowledgeBase.DiagnosticLibraryUrlForPlan(_plan.Id);

        if (incident is null || _plan is null)
        {
            RepairTitle.Text = "No automatic repair available";
            DiagnosisText.Text = summary.Category;
            RepairSummary.Text = "PitMedic saved the evidence. Open the finding to review it.";
            EstimateText.Visibility = Visibility.Collapsed;
            AffectedContentPanel.Visibility = Visibility.Collapsed;
            RepairBehaviorText.Visibility = Visibility.Collapsed;
            ApprovalNote.Visibility = Visibility.Collapsed;
            RepairNowButton.Visibility = Visibility.Collapsed;
            DismissButton.Content = "Close";
            ReferencePanel.Visibility = Visibility.Collapsed;
            return;
        }

        RepairTitle.Text = _plan.Title;
        DiagnosisText.Text = incident.Classification.Category;
        RepairSummary.Text = _plan.Summary;
        EstimateText.Text = _plan.EstimatedMinutes <= 2 ? "Up to 2 min" : $"About {_plan.EstimatedMinutes} min";
        AffectedList.ItemsSource = _plan.AffectedContentRelativePaths.Select(p => $"Installed\\{p}").ToArray();
        AffectedContentPanel.Visibility = _plan.AffectedContentRelativePaths.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_plan.Id == WindowsRepairPolicy.IntegrityCheckId)
        {
            Title = "PitMedic Windows check";
            RepairBehaviorText.Visibility = Visibility.Collapsed;
            RepairNowButton.Content = "Start check";
            ApprovalNote.Text = "This read-only check needs administrator approval.";
            ReferencePanel.Header = "Check details and sources";
        }
        else if (CompanionRecoveryPolicy.IsSupportedRepairId(_plan.Id))
        {
            RepairBehaviorText.Visibility = Visibility.Collapsed;
            ApprovalNote.Text = "Restarting this app needs your approval.";
        }
        ReferenceList.ItemsSource = _plan.References.Take(2).Select(r => $"{r.Source}: {r.Title}").ToArray();
        ReferencePanel.Visibility = _plan.References.Count > 0 || _diagnosticLibraryUrl is not null ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticLibraryButton.Visibility = _diagnosticLibraryUrl is null ? Visibility.Collapsed : Visibility.Visible;
        ApprovalNote.Visibility = _plan.EstimatedMinutes > 2 || _plan.RequiresApproval
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RepairNow_Click(object sender, RoutedEventArgs e)
    {
        if (_plan is null) return;
        if (_plan.Id.StartsWith("iracing-reset-user-config@", StringComparison.Ordinal) && !_plan.Id.EndsWith("-restore", StringComparison.Ordinal)
            && MessageBox.Show(this, "Has Loading Error 3 persisted after verifying files, completing updates, checking security software and restarting the service? Continue only to move the whole iRacing profile aside.",
                "Confirm last-resort profile reset", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (_monitoring.BeginRepair(_summary.Folder, approvedId: _plan.Id))
        {
            DialogResult = true;
            Close();
        }
        else
        {
            ApprovalNote.Visibility = Visibility.Visible;
            ApprovalNote.Text = "Repair unavailable. Check for an active repair and try again.";
        }
    }

    private void NotNow_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void DiagnosticLibrary_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_diagnosticLibraryUrl)) return;
        try { Process.Start(new ProcessStartInfo(_diagnosticLibraryUrl) { UseShellExecute = true }); } catch { }
    }
}
