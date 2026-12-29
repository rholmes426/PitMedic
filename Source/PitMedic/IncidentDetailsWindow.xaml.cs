using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class IncidentDetailsWindow : Window
{
    private readonly IncidentDetailsData _details;
    private bool IsScan => _details.RepairPlan?.Id == WindowsRepairPolicy.IntegrityCheckId;
    private readonly Action? _runAutomaticRepair;
    private readonly Func<bool>? _acknowledgeFinding;
    private readonly string? _diagnosticLibraryUrl;

    public IncidentDetailsWindow(IncidentDetailsData details, Action? runAutomaticRepair = null, Func<bool>? acknowledgeFinding = null)
    {
        InitializeComponent();
        _details = details;
        _runAutomaticRepair = runAutomaticRepair;
        _acknowledgeFinding = acknowledgeFinding;
        _diagnosticLibraryUrl = details.RepairPlan is null
            ? RepairKnowledgeBase.DiagnosticLibraryUrlForPlan(
                details.VendorGuidance.FirstOrDefault(entry => entry.Id == "rfactor2-trace-log")?.Id ?? "")
            : RepairKnowledgeBase.DiagnosticLibraryUrlForPlan(details.RepairPlan.Id);
        var incident = details.Incident;

        TitleText.Text = incident.Game;
        TimeText.Text = $"{incident.IncidentTime:MMM d, yyyy  ·  h:mm:ss tt}"
            + (string.IsNullOrWhiteSpace(incident.Executable) ? "" : $"  ·  {incident.Executable}");
        CategoryText.Text = incident.Classification.Category;
        PlainLanguageText.Text = details.PlainLanguageExplanation;
        OutcomeHeadlineText.Text = details.OutcomeHeadline;
        OutcomeSummaryText.Text = details.ResolutionSummary;
        NextStepText.Text = details.NextStep;
        if (details.WindowsResult is { Output.Length: > 0 } report)
        {
            WindowsOutputText.Text = report.Output;
            WindowsOutput.Visibility = Visibility.Visible;
        }
        if (WindowsRepairPolicy.FromRequest(incident) != null)
        {
            EvidenceCard.Visibility = Visibility.Collapsed;
            if (details.WindowsResult != null)
            {
                ExplanationCard.Visibility = Visibility.Collapsed;
                EvidenceFolderButton.Visibility = Visibility.Collapsed;
                CopyResultsButton.Visibility = Visibility.Visible;
            }
        }
        EvidenceList.ItemsSource = incident.Classification.Evidence.Count > 0
            ? incident.Classification.Evidence
            : new[] { "PitMedic preserved the simulator session record for comparison with any repeat occurrence." };

        ConfigureState();
        ConfigureRepairWork();
        ConfigureTiming();

        VendorGuidanceList.ItemsSource = details.VendorGuidance;
        VendorGuidanceCard.Visibility = details.VendorGuidance.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ReferencesList.ItemsSource = details.References;
        ReferencesCard.Visibility = details.References.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        DiagnosticLibraryButton.Visibility = _diagnosticLibraryUrl is null ? Visibility.Collapsed : Visibility.Visible;
        AcknowledgeFindingButton.Visibility = acknowledgeFinding is null ? Visibility.Collapsed : Visibility.Visible;

        if (details.WindowsResult == null && !WindowsToolResults.Supports(details.RepairPlan?.Id)
            && !string.IsNullOrWhiteSpace(details.BackupFolder) && Directory.Exists(details.BackupFolder))
        {
            RecoveryCard.Visibility = Visibility.Visible;
            var folderName = Path.GetFileName(details.BackupFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            RecoveryDetailText.Text = string.IsNullOrWhiteSpace(folderName)
                ? "The recovery copy is available from this finding."
                : $"Recovery set: {folderName}";
        }
    }

    private void ConfigureState()
    {
        if (_details.WindowsResult is { } result)
        {
            if (!result.Success || _details.NeedsRetest)
                SetState(result.Label, result.Success ? "↻" : "!", "WarnSoftBrush", "WarnBorderBrush", "WarnBrush", "WarnTextBrush");
            else
                SetState(result.Label, "✓", "GoodSoftBrush", "GoodBorderBrush", "GoodBrush", "GoodTextBrush");
            return;
        }
        if (_details.NeedsRetest)
        {
            SetState("Retest needed", "↻", "WarnSoftBrush", "WarnBorderBrush", "WarnBrush", "WarnTextBrush");
            return;
        }
        if (_details.IsResolved)
        {
            SetState("Resolved", "✓", "GoodSoftBrush", "GoodBorderBrush", "GoodBrush", "GoodTextBrush");
            return;
        }

        if (_details.RepairInProgress)
        {
            SetState(IsScan ? "Checking" : "Repair in progress", "↻", "InfoSoftBrush", "InfoBorderBrush", "TelemetryBrush", "InfoTextBrush");
            return;
        }

        if (_details.RepairFailed)
        {
            SetState("Needs attention", "!", "DangerSoftBrush", "DangerBorderBrush", "DangerBrush", "DangerTextBrush");
            return;
        }

        if (_details.RepairCancelled)
        {
            SetState(IsScan ? "Check cancelled" : "Repair cancelled", "!", "WarnSoftBrush", "WarnBorderBrush", "WarnBrush", "WarnTextBrush");
            return;
        }

        if (_details.RepairPlan is not null)
        {
            SetState(IsScan ? "Ready to check" : "Repair available", "!", "WarnSoftBrush", "WarnBorderBrush", "AccentBrush", "WarnTextBrush");
            return;
        }

        SetState("Evidence captured", "i", "InfoSoftBrush", "InfoBorderBrush", "TelemetryBrush", "InfoTextBrush");
    }

    private void SetState(string label, string icon, string background, string border, string dot, string foreground)
    {
        StateText.Text = label;
        OutcomeIcon.Text = icon;
        StatePill.SetResourceReference(Border.BackgroundProperty, background);
        StatePill.SetResourceReference(Border.BorderBrushProperty, border);
        StateDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, dot);
        StateText.SetResourceReference(TextBlock.ForegroundProperty, foreground);
        OutcomeCard.SetResourceReference(Border.BackgroundProperty, background);
        OutcomeCard.SetResourceReference(Border.BorderBrushProperty, border);
        OutcomeIcon.SetResourceReference(TextBlock.ForegroundProperty, foreground);
    }

    private void ConfigureRepairWork()
    {
        if (IsScan)
        {
            ReferencesCard.Header = "Windows check references";
            FooterRepairButton.Content = "Review check";
            ProposedHeading.Text = "Proposed check";
        }
        if (_details.RepairAttempted)
        {
            RepairWorkHeading.Text = IsScan ? "Scan activity" : "Repair activity";
            RepairActivityExpander.Visibility = _details.RepairActivity.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            RepairActivityList.ItemsSource = _details.RepairActivity;
            NoChangesPanel.Visibility = _details.RepairActivity.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            RepairWorkStatus.Text = _details.WindowsResult != null ? "" : (_details.IsResolved
                ? "Completed"
                : _details.RepairInProgress ? "In progress"
                : _details.RepairCancelled ? "Cancelled"
                : _details.RepairFailed ? "Incomplete"
                : "Recorded");
            RepairWorkStatus.SetResourceReference(TextBlock.ForegroundProperty,
                _details.NeedsRetest ? "WarnTextBrush"
                : _details.IsResolved ? "GoodTextBrush"
                : _details.RepairFailed ? "DangerTextBrush"
                : _details.RepairInProgress ? "InfoTextBrush"
                : "WarnTextBrush");
        }
        else
        {
            RepairWorkHeading.Text = _details.RepairPlan is null ? "Repair activity" : IsScan ? "Scan plan" : "Repair plan";
            RepairWorkStatus.Text = _details.RepairPlan is null ? "No changes" : "Pending approval";
            RepairWorkStatus.SetResourceReference(TextBlock.ForegroundProperty,
                _details.RepairPlan is null ? "MutedBrush" : "WarnTextBrush");
            RepairActivityExpander.Visibility = Visibility.Collapsed;
            NoChangesPanel.Visibility = Visibility.Visible;
        }

        var canRunRepair = _details.RepairPlan is not null
            && !_details.IsResolved
            && !_details.RepairInProgress
            && _runAutomaticRepair is not null;
        ProposedRepairPanel.Visibility = canRunRepair ? Visibility.Visible : Visibility.Collapsed;
        FooterRepairButton.Visibility = canRunRepair ? Visibility.Visible : Visibility.Collapsed;

        if (_details.RepairPlan is not null)
        {
            var minutes = Math.Max(1, _details.RepairPlan.EstimatedMinutes);
            ProposedRepairSummary.Text = $"{_details.RepairPlan.Summary} Expected time: about {minutes} minute{(minutes == 1 ? string.Empty : "s")}.";
            ProposedActionsList.ItemsSource = _details.RepairPlan.Steps;
        }
    }

    private void ConfigureTiming()
    {
        var action = IsScan ? "Scan" : "Repair";
        if (_details.RepairStarted.HasValue && _details.RepairUpdated.HasValue)
        {
            var elapsed = _details.RepairUpdated.Value - _details.RepairStarted.Value;
            RepairTimingText.Text = $"{action} started {_details.RepairStarted.Value:h:mm:ss tt}  ·  last updated {_details.RepairUpdated.Value:h:mm:ss tt}  ·  {FormatDuration(elapsed)}";
            return;
        }

        if (_details.RepairStarted.HasValue)
        {
            RepairTimingText.Text = $"{action} started {_details.RepairStarted.Value:h:mm:ss tt}";
            return;
        }

        if (_details.RepairPlan is not null)
        {
            var minutes = Math.Max(1, _details.RepairPlan.EstimatedMinutes);
            RepairTimingText.Text = $"Estimated time: about {minutes} minute{(minutes == 1 ? string.Empty : "s")}";
            return;
        }

        RepairTimingText.Visibility = Visibility.Collapsed;
    }

    private static string FormatDuration(TimeSpan duration)
    {
        if (duration.TotalSeconds < 60) return $"{Math.Max(1, Math.Round(duration.TotalSeconds)):0} sec";
        return $"{Math.Max(1, Math.Round(duration.TotalMinutes)):0} min";
    }

    private void RunAutomaticRepair_Click(object sender, RoutedEventArgs e)
    {
        if (_runAutomaticRepair is null) return;
        var action = _runAutomaticRepair;
        Close();
        action();
    }

    private void Reference_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not RepairReference reference || string.IsNullOrWhiteSpace(reference.Url)) return;
        try { Process.Start(new ProcessStartInfo(reference.Url) { UseShellExecute = true }); } catch { }
    }

    private void DiagnosticLibrary_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_diagnosticLibraryUrl)) return;
        try { Process.Start(new ProcessStartInfo(_diagnosticLibraryUrl) { UseShellExecute = true }); } catch { }
    }

    private void RecoveryFolder_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_details.BackupFolder) || !Directory.Exists(_details.BackupFolder)) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", _details.BackupFolder) { UseShellExecute = true }); } catch { }
    }

    private void CopyResults_Click(object sender, RoutedEventArgs e)
    {
        if (_details.WindowsResult is not { } result) return;
        try
        {
            Clipboard.SetText($"{result.Headline}\n{result.Summary}\n{result.NextStep}".ReplaceLineEndings());
            CopyResultsButton.Content = "Results copied";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            CopyResultsButton.Content = "Retry copy";
        }
    }

    private void EvidenceFolder_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", _details.Incident.IncidentFolder) { UseShellExecute = true }); } catch { }
    }

    private void AcknowledgeFinding_Click(object sender, RoutedEventArgs e)
    {
        if (_acknowledgeFinding is null) return;
        var result = MessageBox.Show(this,
            "Clear this finding from the active dashboard without running a repair?\n\nThe finding and its evidence will remain available in All Findings as Acknowledged.",
            "Acknowledge finding",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);
        if (result != MessageBoxResult.Yes) return;

        if (_acknowledgeFinding())
        {
            Close();
            return;
        }

        MessageBox.Show(this,
            "PitMedic could not acknowledge this finding. Its active status has not changed.",
            "Could not acknowledge finding",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
