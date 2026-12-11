using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class MainWindow : Window
{
    private static readonly TimeSpan LatestFindingWindow = TimeSpan.FromHours(48);
    private readonly MonitoringCoordinator _monitoring;
    private readonly AnonymousUsageService _anonymousUsage;
    private readonly UpdateService _updates;
    private readonly ObservableCollection<IncidentSummary> _incidents = new();
    private readonly Queue<TelemetrySample> _chart = new();
    private readonly Dictionary<GameKind, bool> _gameRunning = Enum.GetValues<GameKind>().ToDictionary(game => game, _ => false);
    private readonly HashSet<GameKind> _liveFaultGames = new();
    private readonly Dictionary<GameKind, RadioButton> _navButtons = new();
    private readonly Dictionary<GameKind, TextBlock> _navStatuses = new();
    private readonly Dictionary<GameKind, System.Windows.Shapes.Ellipse> _navDots = new();
    private bool _allowClose;
    private int _incidentRefreshRevision;
    private AppSettings _settings;
    private RepairProgressWindow? _repairProgressWindow;
    private bool _repairWasActive;
    private bool _repairBannerDismissed;
    private GameKind _selectedGame = GameKind.LeMansUltimate;
    private IncidentSummary? _selectedPrimaryIncident;
    private IncidentSummary? _homeAttentionIncident;
    private SimulatorSessionSummary? _homeLastSession;
    private AvailableUpdate? _availableUpdate;
    private TelemetrySample? _latestTelemetry;

    public MainWindow(MonitoringCoordinator monitoring, AnonymousUsageService anonymousUsage, UpdateService updates)
    {
        InitializeComponent();
        _monitoring = monitoring;
        _anonymousUsage = anonymousUsage;
        _updates = updates;
        _settings = monitoring.Settings.Current;
        ConfigureSimulatorNavigation();
        RefreshSimulatorViews();
        Loaded += LoadIncidentHistory;

        _monitoring.TelemetryUpdated += sample => Dispatcher.BeginInvoke(() => UpdateTelemetry(sample));
        _monitoring.GameStatusChanged += (game, running) => Dispatcher.BeginInvoke(() => UpdateGame(game, running));
        _monitoring.SessionCompleted += session => Dispatcher.BeginInvoke(() => CompleteSession(session));
        _monitoring.PassiveHealthChanged += () => Dispatcher.BeginInvoke((Action)RefreshPassiveHealth);
        _monitoring.CompanionSoftwareStatusChanged += _ => Dispatcher.BeginInvoke(() => RefreshHomePage());
        _monitoring.LiveFaultDetected += fault => Dispatcher.BeginInvoke(() => UpdateLiveFault(fault));
        _monitoring.IncidentCreated += incident => Dispatcher.BeginInvoke(() => AddIncident(incident));
        _monitoring.RepairStatusChanged += status => Dispatcher.BeginInvoke(() => UpdateRepair(status));
        _monitoring.SettingsChanged += settings => Dispatcher.BeginInvoke(() => ApplySettings(settings));
        _updates.UpdateAvailable += update => Dispatcher.BeginInvoke(() => ShowAvailableUpdate(update));

        if (_monitoring.CurrentRepair is RepairStatus current) UpdateRepair(current);

        foreach (var game in GameDefinition.Supported)
            UpdateGame(game.Kind, _monitoring.IsGameRunning(game.Kind));

        Closing += (_, e) =>
        {
            if (_allowClose) return;
            e.Cancel = true;
            Hide();
        };
        StateChanged += (_, _) =>
        {
            UpdateMaximizeGlyph();
            if (!_allowClose && WindowState == WindowState.Minimized) Hide();
        };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _latestTelemetry is not null)
                UpdateTelemetry(_latestTelemetry, record: false);
        };
    }

    public void AllowCloseAndClose()
    {
        _allowClose = true;
        Close();
    }

    private void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        RecorderStatus.Text = $"Monitoring · {settings.SamplingSeconds}s";
        RefreshSimulatorViews();
        if (_latestTelemetry is not null && IsVisible)
            UpdateTelemetry(_latestTelemetry, record: false);
        DrawChart();
    }

    private void UpdateTelemetry(TelemetrySample s, bool record = true)
    {
        _latestTelemetry = s;
        if (record)
        {
            _chart.Enqueue(s);
            var thermalCutoff = s.Timestamp.AddMinutes(-60);
            while (_chart.Count > 0 && _chart.Peek().Timestamp < thermalCutoff) _chart.Dequeue();
        }

        // Keep capturing evidence while hidden, but do not continuously rebuild WPF controls
        // and chart geometry that the user cannot see.
        if (!IsVisible) return;

        CpuTemp.Text = Temp(s.CpuTempC);
        CpuSub.Text = s.CpuTempC.HasValue
            ? SubLine(s.CpuLoadPct, s.CpuClockMhz)
            : "CPU temperature unavailable";

        GpuTemp.Text = Temp(s.GpuTempC);
        GpuSub.Text = SubLine(s.GpuLoadPct, s.GpuClockMhz);
        GpuPowerValue.Text = Power(s.GpuPowerW);
        GpuPowerSub.Text = s.GpuFanRpm.HasValue ? $"Fan {s.GpuFanRpm.Value:0} RPM" : "—";

        SetBar(CpuLoadBar, CpuLoadLabel, s.CpuLoadPct);
        SetBar(GpuLoadBar, GpuLoadLabel, s.GpuLoadPct);
        SetBar(RamLoadBar, RamLoadLabel, s.MemoryLoadPct);

        float? vramPct = null;
        if (s.GpuMemoryUsedMb.HasValue && s.GpuMemoryTotalMb.HasValue && s.GpuMemoryTotalMb.Value > 0)
            vramPct = s.GpuMemoryUsedMb.Value / s.GpuMemoryTotalMb.Value * 100f;
        SetBar(VramLoadBar, VramLoadLabel, vramPct);
        var vramDetail = s.GpuMemoryUsedMb.HasValue
            ? (s.GpuMemoryTotalMb.HasValue
                ? $"{s.GpuMemoryUsedMb.Value / 1024f:0.0} / {s.GpuMemoryTotalMb.Value / 1024f:0.0} GB used"
                : $"{s.GpuMemoryUsedMb.Value / 1024f:0.0} GB used · total unavailable")
            : "VRAM usage unavailable";
        VramLoadBar.ToolTip = vramDetail;
        VramLoadLabel.ToolTip = vramDetail;

        HomeCpuTemp.Text = Temp(s.CpuTempC);
        HomeCpuDetail.Text = s.CpuLoadPct is float cpuLoad ? $"{cpuLoad:0}% load" : string.Empty;
        HomeGpuTemp.Text = Temp(s.GpuTempC);
        HomeGpuDetail.Text = s.GpuLoadPct is float gpuLoad ? $"{gpuLoad:0}% load" : string.Empty;
        HomeMemoryValue.Text = s.MemoryLoadPct.HasValue ? $"{s.MemoryLoadPct.Value:0}%" : "--%";
        HomeGpuPower.Text = Power(s.GpuPowerW);
        if (SimulatorPage.Visibility == Visibility.Visible) DrawChart();
        if (SystemPage.Visibility == Visibility.Visible) RefreshSystemTelemetry(s, vramDetail);
    }

    private void RefreshSystemTelemetry(TelemetrySample sample, string vramDetail)
    {
        SystemCpuReadings.Text = $"{Temp(sample.CpuTempC)} package · {Power(sample.CpuPowerW)}";
        SystemCpuActivity.Text = SubLine(sample.CpuLoadPct, sample.CpuClockMhz);
        SystemGpuReadings.Text = $"{Temp(sample.GpuTempC)} core · {Temp(sample.GpuHotspotC)} hotspot · {Temp(sample.GpuMemoryTempC)} VRAM";
        var fan = sample.GpuFanRpm is float rpm ? $" · {rpm:0} RPM" : string.Empty;
        SystemGpuActivity.Text = $"{SubLine(sample.GpuLoadPct, sample.GpuClockMhz)} · {Power(sample.GpuPowerW)}{fan}";
        SystemVramReadings.Text = vramDetail;
        SystemMemoryReadings.Text = sample.MemoryLoadPct is float load ? $"{load:0}% used" : "Usage unavailable";
    }

    private string SubLine(float? load, float? clock)
    {
        if (load.HasValue && clock.HasValue) return $"{load:0}% · {clock:0} MHz";
        if (load.HasValue) return $"{load:0}% load";
        if (clock.HasValue) return $"{clock:0} MHz";
        return "—";
    }

    private void ConfigureSimulatorNavigation()
    {
        _navButtons[GameKind.LeMansUltimate] = LmuNav;
        _navButtons[GameKind.IRacing] = IRacingNav;
        _navButtons[GameKind.AssettoCorsa] = AcNav;
        _navButtons[GameKind.AssettoCorsaEvo] = AceNav;
        _navButtons[GameKind.RaceRoom] = RaceRoomNav;
        _navButtons[GameKind.AssettoCorsaCompetizione] = AccNav;
        _navButtons[GameKind.Automobilista2] = Ams2Nav;
        _navButtons[GameKind.RFactor2] = RFactor2Nav;

        _navStatuses[GameKind.LeMansUltimate] = LmuStatus;
        _navStatuses[GameKind.IRacing] = IRacingStatus;
        _navStatuses[GameKind.AssettoCorsa] = AcStatus;
        _navStatuses[GameKind.AssettoCorsaEvo] = AceStatus;
        _navStatuses[GameKind.RaceRoom] = RaceRoomStatus;
        _navStatuses[GameKind.AssettoCorsaCompetizione] = AccStatus;
        _navStatuses[GameKind.Automobilista2] = Ams2Status;
        _navStatuses[GameKind.RFactor2] = RFactor2Status;

        _navDots[GameKind.LeMansUltimate] = LmuDot;
        _navDots[GameKind.IRacing] = IRacingDot;
        _navDots[GameKind.AssettoCorsa] = AcDot;
        _navDots[GameKind.AssettoCorsaEvo] = AceDot;
        _navDots[GameKind.RaceRoom] = RaceRoomDot;
        _navDots[GameKind.AssettoCorsaCompetizione] = AccDot;
        _navDots[GameKind.Automobilista2] = Ams2Dot;
        _navDots[GameKind.RFactor2] = RFactor2Dot;

        foreach (var button in _navButtons.Values)
            button.Checked += SimulatorNav_Checked;

        HomeNav.Checked += (_, _) =>
        {
            ShowPage(HomePage);
            RefreshHomePage();
        };
        SystemNav.Checked += (_, _) => ShowSystemPage();
        FindingsNav.Checked += (_, _) =>
        {
            ShowPage(FindingsPage);
            FindingsPage.ShowFindings(history: false);
        };
        AboutNav.Checked += (_, _) => ShowPage(AboutPage);
        FindingsPage.ReviewRequested += OpenIncident;
        FindingsPage.RefreshRequested += RefreshIncidents;
        HomeOsText.Text = WindowsVersionInfo.GetDisplayName();
        HomeArchitectureText.Text = $"{RuntimeInformation.OSArchitecture} · {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}";
        HomeProcessorText.Text = $"{Environment.ProcessorCount} logical processors";
        HomeRuntimeText.Text = $"PitMedic {AppInfo.Version} · .NET {Environment.Version.Major}";
        AboutVersionText.Text = $"PitMedic {AppInfo.Version}";
        AboutSupportedSimulatorsList.ItemsSource = GameDefinition.Supported
            .Select(game => new SupportedSoftwareDisplayItem(game.DisplayName, string.Empty))
            .ToArray();
        AboutSupportedCompanionSoftwareList.ItemsSource = CompanionSoftwareDefinition.Supported
            .Select(software => new SupportedSoftwareDisplayItem(
                software.DisplayName,
                CompanionRecoveryPolicy.For(software.Kind).AutomaticCoverage))
            .ToArray();
        HomeNav.IsChecked = true;
        RefreshHomePage();
    }

    private void ShowPage(FrameworkElement selected)
    {
        HomePage.Visibility = selected == HomePage ? Visibility.Visible : Visibility.Collapsed;
        FindingsPage.Visibility = selected == FindingsPage ? Visibility.Visible : Visibility.Collapsed;
        SystemPage.Visibility = selected == SystemPage ? Visibility.Visible : Visibility.Collapsed;
        SimulatorPage.Visibility = selected == SimulatorPage ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = selected == AboutPage ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowSystemPage()
    {
        SystemToolsHost.Content ??= new SystemToolsPanel();
        ShowPage(SystemPage);
        if (_latestTelemetry is not null) UpdateTelemetry(_latestTelemetry, record: false);
    }

    private void OpenSystem_Click(object sender, RoutedEventArgs e) => SystemNav.IsChecked = true;

    private void OpenLastSession_Click(object sender, RoutedEventArgs e)
    {
        if (_homeLastSession is { } session && _navButtons.TryGetValue(session.Game, out var navigationButton))
            navigationButton.IsChecked = true;
    }

    private void SimulatorNav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton button
            || button.Tag is not string tag
            || !Enum.TryParse(tag, out GameKind game))
            return;

        _selectedGame = game;
        ShowPage(SimulatorPage);
        RefreshSelectedSimulatorPage();
        DrawChart();
    }

    private void UpdateGame(GameKind game, bool running)
    {
        var wasRunning = _gameRunning.TryGetValue(game, out var previousRunning) && previousRunning;
        _gameRunning[game] = running;
        if (running) _liveFaultGames.Remove(game);

        var gameToOpen = SimulatorNavigationPolicy.SelectForStatusChange(game, wasRunning, running);
        if (gameToOpen.HasValue && _navButtons.TryGetValue(gameToOpen.Value, out var navigationButton))
            navigationButton.IsChecked = true;

        RefreshNavItem(game);
        if (game == _selectedGame) RefreshSelectedSimulatorPage();
        RefreshHomePage();
    }

    private void CompleteSession(SimulatorSessionSummary session)
    {
        var gameToOpen = SimulatorNavigationPolicy.SelectForSessionCompleted(session.Game);
        if (_navButtons.TryGetValue(gameToOpen, out var navigationButton))
            navigationButton.IsChecked = true;

        if (session.Game == _selectedGame) RefreshSelectedSimulatorPage();
        RefreshHomeLastSession();
    }

    private void UpdateLiveFault(LiveFaultEvidence fault)
    {
        var game = fault.Game ?? GameKind.IRacing;
        _liveFaultGames.Add(game);
        RefreshNavItem(game);
        if (game == _selectedGame) RefreshSelectedSimulatorPage();
        RefreshHomePage();
        var display = UiGameName(game);
        RecorderStatus.Text = $"{display} · issue detected";
    }

    private void AddIncident(IncidentSummary incident)
    {
        _incidents.Insert(0, incident);
        while (_incidents.Count > 500) _incidents.RemoveAt(_incidents.Count - 1);
        if (TryGetGame(incident.Game, out var game))
            _liveFaultGames.Remove(game);
        RefreshSimulatorViews();
        RecorderStatus.Text = $"Captured · {incident.Timestamp:h:mm tt}";

        if (!incident.RepairAvailable)
        {
            if (incident.ShouldOpenCrashReview
                && !Application.Current.Windows.OfType<IncidentDetailsWindow>().Any(window => window.IsVisible))
                ShowIncidentDetails(incident, automatic: true);
            return;
        }
        _ = Dispatcher.BeginInvoke(async () =>
        {
            await Task.Delay(450);
            if (_monitoring.HasRunningMozaReplacement(incident)) return;
            var currentSettings = _monitoring.Settings.Current;
            if (incident.EstimatedMinutes <= 2
                && !incident.RequiresRepairApproval
                && currentSettings.AutoRunSafeRepairs
                && !currentSettings.AlwaysAskBeforeRepair)
            {
                _monitoring.BeginRepair(incident.Folder, automatic: true);
            }
            else
            {
                ShowRepairPrompt(incident);
            }
        });
    }

    private void UpdateRepair(RepairStatus status)
    {
        if (status.IsActive)
        {
            _repairBannerDismissed = false;
            RepairBanner.Visibility = _repairBannerDismissed ? Visibility.Collapsed : Visibility.Visible;
            if (!_repairWasActive)
            {
                // A repair should become the foreground PitMedic experience. Steam is intentionally
                // suppressed separately, so never hide/minimize PitMedic when validation starts.
                Show();
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                Activate();
            }
            EnsureRepairProgressWindow();
            _repairWasActive = true;
        }
        else
        {
            RepairBanner.Visibility = _repairBannerDismissed ? Visibility.Collapsed : Visibility.Visible;
            _repairWasActive = false;
        }

        RepairBannerTitle.Text = status.IsComplete
            ? (status.Success ? "Repair completed" : "Repair needs attention")
            : status.Title;
        RepairBannerMessage.Text = status.Message;
        RepairProgressBar.Value = status.Percent;
        RepairProgressText.Text = $"{status.Percent}%";

        if (status.IsComplete && !status.Success)
        {
            RepairBanner.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "WarnSoftBrush");
            RepairBanner.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "WarnBorderBrush");
            RepairBannerIconBorder.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "WarnSoftBrush");
            RepairBannerIcon.Text = "!";
            RepairBannerIcon.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "WarnTextBrush");
            RepairProgressBar.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "WarnBrush");
        }
        else
        {
            RepairBanner.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "GoodSoftBrush");
            RepairBanner.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, "GoodBorderBrush");
            RepairBannerIconBorder.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "GoodSoftBrush");
            RepairBannerIcon.Text = status.IsComplete ? "✓" : "…";
            RepairBannerIcon.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "GoodTextBrush");
            RepairProgressBar.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "GoodBrush");
        }

        RecorderStatus.Text = status.IsComplete
            ? (status.Success ? "Repair complete" : "Repair needs attention")
            : $"Repair · {status.Percent}%";

        if (status.IsComplete)
            RefreshIncidents();
        else
            RefreshHomePage();
    }

    private void EnsureRepairProgressWindow()
    {
        if (_repairProgressWindow is { IsLoaded: true })
            return;

        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        _repairProgressWindow = new RepairProgressWindow(_monitoring) { Owner = this };
        _repairProgressWindow.Closed += (_, _) => _repairProgressWindow = null;
        _repairProgressWindow.Show();
        _repairProgressWindow.Activate();
    }

    private void LoadIncidentHistory(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadIncidentHistory;
        RefreshIncidents();
    }

    private async void RefreshIncidents()
    {
        var revision = ++_incidentRefreshRevision;
        var existingFolders = _incidents.Select(item => item.Folder).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            var history = await Task.Run(_monitoring.IncidentHistory);
            if (_allowClose || revision != _incidentRefreshRevision) return;
            var arrivedDuringLoad = _incidents.Where(item => !existingFolders.Contains(item.Folder));
            var items = history.Concat(arrivedDuringLoad)
                .DistinctBy(item => item.Folder, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(item => item.Timestamp).Take(500).ToArray();
            _incidents.Clear();
            foreach (var item in items) _incidents.Add(item);
            RefreshSimulatorViews();
        }
        catch (Exception ex)
        {
            if (!_allowClose && revision == _incidentRefreshRevision) FindingsPage.ShowLoadFailure();
            AppLog.Write($"Could not load simulator incident history: {ex.Message}");
        }
    }

    private void RefreshSimulatorViews()
    {
        FindingsPage.UpdateItems(_incidents);
        foreach (var game in GameDefinition.Supported)
            RefreshNavItem(game.Kind);
        RefreshSelectedSimulatorPage();
        RefreshHomePage();
    }

    private void RefreshNavItem(GameKind game)
    {
        if (!_navStatuses.TryGetValue(game, out var status) || !_navDots.TryGetValue(game, out var dot)) return;

        var hasIssue = ActiveIncidentFor(game) is not null || _liveFaultGames.Contains(game);
        var running = _gameRunning[game];
        status.Visibility = hasIssue || running ? Visibility.Visible : Visibility.Collapsed;
        dot.Visibility = status.Visibility;
        status.Text = hasIssue ? "Needs attention" : "Running";
        dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, hasIssue ? "WarnBrush" : "GoodBrush");
        _navButtons[game].ToolTip = IsMonitored(game) ? null : "Monitoring is off";
    }

    private void RefreshHomePage()
    {
        var monitored = GameDefinition.Supported.Count(game => IsMonitored(game.Kind));
        var running = GameDefinition.Supported.Where(game => _gameRunning[game.Kind]).Select(game => UiGameName(game.Kind)).ToArray();
        var companions = _monitoring.CompanionSoftwareStatuses().Where(software => software.IsDetected).ToArray();
        var monitoringEnabled = monitored > 0 || (_settings.MonitorCompanionSoftware && companions.Length > 0)
            || _settings.MonitorWindowsHealth;

        RefreshHomeCompanionSoftware(companions);
        RefreshPassiveHealth();
        RefreshHomeLastSession();

        HomeMonitoringSummary.Text = running.Length == 0 ? "No simulator running" : string.Join(", ", running) + " running";
        if (_monitoring.CurrentRepair?.IsActive == true)
            SetHomeStatus("Repair in progress", "InfoSoftBrush", "InfoBorderBrush", "AccentBrush", "InfoTextBrush");
        else if (monitoringEnabled)
            SetHomeStatus("Monitoring active", "PanelBrush", "BorderBrush", "GoodBrush", "TextBrush");
        else
            SetHomeStatus("Monitoring off", "PanelBrush", "BorderBrush", "MutedBrush", "MutedBrush");

        var review = _incidents.Where(NeedsReview).OrderByDescending(item => item.Timestamp).ToArray();
        FindingsCountBadge.Visibility = review.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        AllFindingsCountText.Text = review.Length.ToString();

        _homeAttentionIncident = review.FirstOrDefault();
        HomeAttentionCard.Visibility = _homeAttentionIncident is null ? Visibility.Collapsed : Visibility.Visible;
        if (_homeAttentionIncident is { } finding)
        {
            HomeAttentionTitle.Text = $"{finding.Game} · {finding.Category}";
            HomeAttentionSummary.Text = finding is { RepairAvailable: true, EstimatedMinutes: > 0 }
                ? $"Repair available · Estimated time {finding.EstimatedMinutes} min"
                : finding.RepairAvailable ? "Repair available" : finding.Summary;
            HomeReviewFindingButton.Content = finding.RepairAvailable ? "Review repair" : "Review finding";
        }

        var recent = _incidents.Where(item => !item.IsDismissed && !NeedsReview(item)
                                             && item.Category != "Manual diagnostic snapshot")
            .OrderByDescending(item => item.Timestamp).Take(3).ToArray();
        HomeRecentActivity.Visibility = recent.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        HomeRecentList.ItemsSource = recent;
    }

    internal static bool NeedsReview(IncidentSummary incident)
        => !incident.IsDismissed && !incident.IsResolved && incident.Category != "Manual diagnostic snapshot"
           && IsRecentFinding(incident);

    private void RefreshHomeLastSession()
    {
        _homeLastSession = GameDefinition.Supported.Select(game => _monitoring.LastSession(game.Kind))
            .OfType<SimulatorSessionSummary>()
            .MaxBy(session => session.Ended);
        if (_homeLastSession is not { } last)
        {
            HomeLastSessionTitle.Text = "No completed session yet";
            HomeLastSessionOutcome.Text = string.Empty;
            HomeLastSessionMeta.Text = string.Empty;
            HomeLastSessionButton.Visibility = Visibility.Collapsed;
            return;
        }

        HomeLastSessionTitle.Text = UiGameName(last.Game);
        var (outcome, brush) = DescribeSessionOutcome(last.Outcome);
        HomeLastSessionOutcome.Text = outcome;
        HomeLastSessionOutcome.SetResourceReference(TextBlock.ForegroundProperty, brush);
        HomeLastSessionMeta.Text = $"{FormatSessionDuration(last.Duration)} · {last.Ended.ToLocalTime():MMM d, h:mm tt}";
        HomeLastSessionButton.Visibility = Visibility.Visible;
    }

    private void RefreshHomeCompanionSoftware(IReadOnlyList<CompanionSoftwareStatus> companions)
    {
        if (HomeCompanionSoftwareCard is null || HomeCompanionSoftwareList is null) return;

        HomeCompanionSoftwareCard.Visibility = companions.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (companions.Count == 0)
        {
            HomeCompanionSoftwareList.ItemsSource = null;
            return;
        }

        var items = companions.Select(companion =>
        {
            var hasIssue = _incidents.Any(incident =>
                !incident.IsDismissed
                && !incident.IsResolved
                && IsRecentFinding(incident)
                && incident.Game.Equals(companion.DisplayName, StringComparison.OrdinalIgnoreCase));

            if (hasIssue)
                return new CompanionSoftwareDisplayItem(
                    companion.DisplayName,
                    "PitMedic captured an application fault and preserved the evidence.",
                    "Issue detected",
                    ResourceBrush("WarnTextBrush"));
            if (!_settings.MonitorCompanionSoftware)
                return new CompanionSoftwareDisplayItem(
                    companion.DisplayName,
                    companion.IsRunning ? "Detected running on this PC." : "Detected on this PC.",
                    "Monitoring off",
                    ResourceBrush("MutedBrush"));
            if (companion.IsRunning)
                return new CompanionSoftwareDisplayItem(
                    companion.DisplayName,
                    "Crash monitoring is active.",
                    "Running",
                    ResourceBrush("GoodTextBrush"));
            return new CompanionSoftwareDisplayItem(
                companion.DisplayName,
                "Installed and ready for crash monitoring when launched.",
                "Ready",
                ResourceBrush("MutedBrush"));
        }).ToArray();

        HomeCompanionSoftwareList.ItemsSource = items;
        var running = companions.Count(x => x.IsRunning);
        HomeCompanionSoftwareSummary.Text = $"{companions.Count} detected · {running} running";
    }

    private Brush ResourceBrush(string key)
        => TryFindResource(key) as Brush ?? Brushes.Gray;

    private void SetHomeStatus(string text, string background, string border, string dot, string foreground)
    {
        HomeStatusText.Text = text;
        HomeStatusBorder.SetResourceReference(Border.BackgroundProperty, background);
        HomeStatusBorder.SetResourceReference(Border.BorderBrushProperty, border);
        HomeStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, dot);
        HomeStatusText.SetResourceReference(TextBlock.ForegroundProperty, foreground);
    }

    private void RefreshSelectedSimulatorPage()
    {
        if (SelectedSimulatorTitle is null) return;

        var name = UiGameName(_selectedGame);
        ConfigurationRepairButton.Visibility = UserRequestedRepairPolicy.OptionsFor(_selectedGame).Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var active = ActiveIncidentFor(_selectedGame);
        var latest = IncidentsFor(_selectedGame).FirstOrDefault();
        _selectedPrimaryIncident = active ?? latest;

        SelectedSimulatorTitle.Text = name;
        SelectedFindingsHeading.Text = $"{FindingsPrefix(_selectedGame)} · Last 48 hours";

        var hasIssue = active is not null || _liveFaultGames.Contains(_selectedGame);
        var running = _gameRunning.TryGetValue(_selectedGame, out var isRunning) && isRunning;
        var monitored = IsMonitored(_selectedGame);
        SelectedFindingEmptyDetail.Text = monitored
            ? $"No findings were captured for {name} in the past 48 hours."
            : $"Enable {name} in Settings to begin monitoring.";
        if (hasIssue)
            SetHeaderStatus("Needs attention", "WarnSoftBrush", "WarnBorderBrush", "WarnBrush", "WarnTextBrush");
        else if (running)
            SetHeaderStatus("Session live", "GoodSoftBrush", "GoodBorderBrush", "GoodBrush", "GoodTextBrush");
        else if (!monitored)
            SetHeaderStatus("Monitoring off", "Panel2Brush", "BorderBrush", "MutedBrush", "MutedBrush");
        else
            SetHeaderStatus("Waiting for simulator", "Panel2Brush", "BorderBrush", "MutedBrush", "MutedBrush");

        RefreshSessionStory(active ?? latest, running, monitored);
        RefreshLastSession(_monitoring.LastSession(_selectedGame));
        RefreshSelectedFinding(active, latest);
        RefreshSelectedFooter(active ?? latest, running, monitored);
    }

    private void RefreshLastSession(SimulatorSessionSummary? session)
    {
        RefreshLastSessionThermals(session);
        RefreshLastSessionNetwork(session);
        if (session is null)
        {
            LastSessionDateTime.Text = "—";
            LastSessionDuration.Text = "—";
            LastSessionOutcome.Text = "No completed session yet";
            LastSessionOutcome.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
            LastSessionOutcomeDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "MutedBrush");
            return;
        }

        LastSessionDateTime.Text = session.Started.ToLocalTime().ToString("MMM d, yyyy · h:mm tt");
        LastSessionDuration.Text = FormatSessionDuration(session.Duration);
        var (label, brush) = DescribeSessionOutcome(session.Outcome);
        LastSessionOutcome.Text = label;
        LastSessionOutcome.SetResourceReference(TextBlock.ForegroundProperty, brush);
        LastSessionOutcomeDot.SetResourceReference(
            System.Windows.Shapes.Shape.FillProperty,
            session.Outcome == SimulatorSessionOutcome.NoErrorObserved ? "GoodBrush"
                : session.Outcome is SimulatorSessionOutcome.ErrorObserved or SimulatorSessionOutcome.ReviewNeeded ? "AccentBrush"
                : "MutedBrush");
    }

    private static (string Label, string Brush) DescribeSessionOutcome(SimulatorSessionOutcome outcome) => outcome switch
    {
        SimulatorSessionOutcome.NoErrorObserved => ("No error observed", "GoodTextBrush"),
        SimulatorSessionOutcome.ErrorObserved => ("Error observed", "WarnTextBrush"),
        SimulatorSessionOutcome.ReviewNeeded => ("Review needed", "WarnTextBrush"),
        _ => ("Result unavailable", "MutedBrush")
    };

    private void RefreshPassiveHealth()
    {
        var status = _monitoring.PassiveHealth;
        var hasNetworkIssue = status.Enabled && status.Network is { Recommendations: not NetworkRecommendation.None };
        var windowsFindings = status.Enabled ? status.Windows?.Findings : null;
        var hasWindowsIssue = windowsFindings is { Count: > 0 };
        HomeSystemAlertCard.Visibility = hasNetworkIssue || hasWindowsIssue ? Visibility.Visible : Visibility.Collapsed;
        if (hasNetworkIssue || hasWindowsIssue)
        {
            HomeSystemAlertTitle.Text = (hasNetworkIssue, hasWindowsIssue) switch
            {
                (true, true) => "Windows and network checks need attention",
                (true, false) => "Network check needs attention",
                _ => "Windows check needs attention"
            };
            HomeSystemAlertSummary.Text = hasWindowsIssue
                ? windowsFindings![0].Guidance
                : NetworkReportText.Recommendations(status.Network!.Recommendations).FirstOrDefault() ?? string.Empty;
        }
        HomeNetworkHealth.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        HomeWindowsHealth.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        if (!status.Enabled)
        {
            HomeNetworkHealth.Text = _settings.MonitorWindowsHealth
                ? "Waiting for Windows network readings." : "Windows and network monitoring is disabled in Settings.";
            HomeWindowsHealth.Text = string.Empty;
            return;
        }

        var network = status.Network;
        HomeNetworkHealth.Text = network switch
        {
            { Recommendations: not NetworkRecommendation.None } =>
                string.Join("\n", NetworkReportText.Recommendations(network.Recommendations)),
            { Observations: > 0, IncompleteObservations: 0 } => "No persistent local network issue observed in the latest samples.",
            _ => "Windows network evidence is incomplete or unavailable."
        };
        if (network is { Recommendations: not NetworkRecommendation.None })
            HomeNetworkHealth.SetResourceReference(TextBlock.ForegroundProperty, "WarnTextBrush");

        var windows = status.Windows;
        if (windows is null)
            HomeWindowsHealth.Text = "Windows event and service checks run when no simulator is active.";
        else if (windows.Findings.Count == 0)
            HomeWindowsHealth.Text = windows.LogAvailable && windows.AudioStatusAvailable
                ? "No matching recent Windows events or stopped automatic audio services confirmed."
                : "Some Windows event or service data was unavailable.";
        else
        {
            HomeWindowsHealth.SetResourceReference(TextBlock.ForegroundProperty, "WarnTextBrush");
            HomeWindowsHealth.Text = string.Join("\n", windows.Findings.Select(finding =>
                $"{finding.At.ToLocalTime():t} — {finding.Guidance}"));
        }
    }

    private void RefreshLastSessionNetwork(SimulatorSessionSummary? session)
    {
        var report = session?.NetworkReport;
        var evidence = SessionReportPolicy.NetworkFindings(report);
        LastSessionNetworkPanel.Visibility = evidence != NetworkRecommendation.None ? Visibility.Visible : Visibility.Collapsed;
        if (report is null || evidence == NetworkRecommendation.None) return;

        LastSessionNetwork.Text = NetworkReportText.SessionSummary(report);
        var guidance = string.Join("\n", NetworkReportText.Recommendations(evidence));
        if (report.FirstSignAt is DateTimeOffset first)
            guidance += $"\nFirst local sign: {first.ToLocalTime():h:mm:ss tt}.";
        LastSessionNetworkGuidance.Text = guidance
            + "\nLocal Windows samples only. Short drops can be missed; adapter counters do not measure race-server latency or packet loss.";
    }

    private void RefreshLastSessionThermals(SimulatorSessionSummary? session)
    {
        var report = session?.ThermalReport;
        LastSessionThermalPanel.Visibility = SessionReportPolicy.HasThermalFinding(report) ? Visibility.Visible : Visibility.Collapsed;
        if (report is null || LastSessionThermalPanel.Visibility != Visibility.Visible) return;

        var cpuLimited = report.Cpu.LimitedObservations > 0;
        var gpuLimited = report.NvidiaGpu.LimitedObservations > 0;
        LastSessionCpuThermal.Visibility = cpuLimited ? Visibility.Visible : Visibility.Collapsed;
        LastSessionGpuThermal.Visibility = gpuLimited ? Visibility.Visible : Visibility.Collapsed;
        if (cpuLimited) LastSessionCpuThermal.Text = FormatThermalReport(report.Cpu, "CPU", "Thermal limit reached");
        if (gpuLimited) LastSessionGpuThermal.Text = FormatThermalReport(report.NvidiaGpu, "NVIDIA GPU", "Thermal slowdown reported");

        var headroom = cpuLimited && report.MinimumCpuHeadroomC is float minimum
            ? $"Minimum Intel CPU thermal headroom: {(_settings.UseFahrenheit ? minimum * 1.8f : minimum):0.#} {(_settings.UseFahrenheit ? "°F" : "°C")}. "
            : string.Empty;
        LastSessionThermalContext.Text = headroom + "Sampled observations; durations are estimates.";
    }

    private static string FormatThermalReport(ThermalComponentReport report, string component, string limitingLabel)
    {
        if (report.Observations == 0) return $"{component}: thermal-limit evidence unavailable";
        if (report.LimitedObservations == 0) return $"{component}: no thermal limit observed in {report.Observations:N0} readings";
        var duration = report.ObservedSeconds < 1
            ? "duration unmeasured"
            : $"{TimeSpan.FromSeconds(Math.Round(report.ObservedSeconds)):c} sampled span";
        return $"{component}: {limitingLabel} — {report.LimitedObservations:N0}/{report.Observations:N0} readings, {report.Episodes:N0} episode(s), {duration}";
    }

    internal static string FormatSessionDuration(TimeSpan duration)
    {
        var totalMinutes = Math.Max(1, (int)Math.Round(duration.TotalMinutes));
        if (totalMinutes < 60) return $"{totalMinutes} min";
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        return minutes == 0 ? $"{hours} hr" : $"{hours} hr {minutes} min";
    }

    private void SetHeaderStatus(string text, string background, string border, string dot, string foreground)
    {
        SelectedHeaderStatusText.Text = text;
        SelectedHeaderStatusBorder.SetResourceReference(Border.BackgroundProperty, background);
        SelectedHeaderStatusBorder.SetResourceReference(Border.BorderBrushProperty, border);
        SelectedHeaderStatusDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, dot);
        SelectedHeaderStatusText.SetResourceReference(TextBlock.ForegroundProperty, foreground);
    }

    private void RefreshSessionStory(IncidentSummary? incident, bool running, bool monitored)
    {
        if (incident is null)
        {
            SessionStoryTime.Text = running ? "LIVE" : monitored ? "READY" : "OFF";
            SessionStoryEvent.Text = running ? "Monitoring active" : monitored ? "Waiting for simulator" : "Monitoring disabled";
            SessionStoryEvidence.Text = running
                ? "Telemetry and logs are being captured"
                : monitored ? "Waiting for the next session" : "Enable this simulator in Settings";
            SessionStorySeparatorTwo.Visibility = Visibility.Collapsed;
            SessionStoryRepair.Visibility = Visibility.Collapsed;
            SessionStoryAction.Visibility = Visibility.Collapsed;
            SessionStoryDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, running ? "GoodBrush" : monitored ? "TelemetryBrush" : "MutedBrush");
            return;
        }

        SessionStoryTime.Text = incident.Timestamp.ToString("MMM d, yyyy · h:mm tt");
        SessionStoryEvent.Text = incident.IsResolved ? "Last finding resolved" : "Session ended unexpectedly";
        SessionStoryEvidence.Text = "Evidence captured";
        SessionStorySeparatorTwo.Visibility = Visibility.Visible;
        SessionStoryRepair.Visibility = Visibility.Visible;
        SessionStoryRepair.Text = incident.IsResolved
            ? "Resolution saved"
            : incident.RepairAvailable ? "Safe repair found" : "Finding ready for review";
        SessionStoryAction.Content = incident.IsResolved ? "View details  →" : "Review finding  →";
        SessionStoryAction.Visibility = Visibility.Visible;
        SessionStoryDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, incident.IsResolved ? "GoodBrush" : "AccentBrush");
    }

    private void RefreshSelectedFinding(IncidentSummary? active, IncidentSummary? latest)
    {
        SelectedFindingCard.Visibility = active is null ? Visibility.Collapsed : Visibility.Visible;
        SelectedFindingEmpty.Visibility = active is null && latest is null
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (active is not null)
        {
            SelectedFindingTitle.Text = active.Category;
            SelectedFindingSummary.Text = string.IsNullOrWhiteSpace(active.Summary)
                ? "PitMedic captured evidence for this session."
                : active.Summary;
            SelectedFindingRepairMeta.Text = active.RepairAvailable
                ? $"SAFE REPAIR · ABOUT {Math.Max(1, active.EstimatedMinutes)} {(Math.Max(1, active.EstimatedMinutes) == 1 ? "MINUTE" : "MINUTES")}"
                : "FINDING CAPTURED · REVIEW AVAILABLE";
            SelectedFindingAction.Content = "REVIEW FINDING";
        }

        var evidence = active ?? latest;
        CapturedEvidencePanel.Visibility = evidence is null ? Visibility.Collapsed : Visibility.Visible;
        if (evidence is null) return;

        EvidenceTitleOne.Text = evidence.Category;
        EvidenceDetailOne.Text = string.IsNullOrWhiteSpace(evidence.Summary) ? "Evidence saved with the finding" : evidence.Summary;
        EvidenceTimeOne.Text = evidence.Timestamp.ToString("h:mm tt");
        EvidenceTitleTwo.Text = evidence.IsResolved ? "Finding resolved" : "Session ended unexpectedly";
        EvidenceDetailTwo.Text = evidence.IsResolved
            ? (string.IsNullOrWhiteSpace(evidence.ResolutionText) ? "Resolution retained in history" : evidence.ResolutionText)
            : "Process ended outside a normal exit";
        EvidenceTimeTwo.Text = evidence.Timestamp.ToString("h:mm tt");
    }

    private void RefreshSelectedFooter(IncidentSummary? incident, bool running, bool monitored)
    {
        if (incident is null)
        {
            SelectedFooterLabel.Text = running ? "SESSION ACTIVE" : monitored ? "READY" : "MONITORING OFF";
            SelectedFooterTitle.Text = running
                ? $"{UiGameName(_selectedGame)} is running"
                : monitored ? $"{UiGameName(_selectedGame)} monitoring is ready" : $"{UiGameName(_selectedGame)} monitoring is disabled";
            SelectedFooterDetail.Text = running
                ? "PitMedic is preserving live telemetry, logs, and Windows events."
                : monitored ? "PitMedic will preserve evidence when a finding is detected." : "Enable this simulator from Settings to resume monitoring.";
            SelectedFooterDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, running ? "GoodBrush" : monitored ? "TelemetryBrush" : "MutedBrush");
            return;
        }

        SelectedFooterLabel.Text = incident.IsResolved ? "FINDING RESOLVED" : "FINDING CAPTURED";
        SelectedFooterTitle.Text = incident.Category;
        SelectedFooterDetail.Text = incident.IsResolved
            ? "The resolution and captured evidence remain available in history."
            : incident.RepairAvailable ? "Evidence saved · safe repair ready for review" : "Evidence saved · review available";
        SelectedFooterDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, incident.IsResolved ? "GoodBrush" : "AccentBrush");
    }

    private IEnumerable<IncidentSummary> IncidentsFor(GameKind game)
        => _incidents.Where(i => !i.IsDismissed && IsRecentFinding(i) && IncidentMatches(i, game)).OrderByDescending(i => i.Timestamp);

    private IncidentSummary? ActiveIncidentFor(GameKind game)
        => IncidentsFor(game).FirstOrDefault(i => !i.IsResolved);

    private static bool IsRecentFinding(IncidentSummary incident)
        => incident.Timestamp >= DateTimeOffset.Now.Subtract(LatestFindingWindow);

    private static bool IncidentMatches(IncidentSummary incident, GameKind game)
    {
        var definition = GameDefinition.Supported.First(g => g.Kind == game);
        return string.Equals(incident.Game, definition.DisplayName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(incident.Game, UiGameName(game), StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryGetGame(string displayName, out GameKind game)
    {
        var match = GameDefinition.Supported.FirstOrDefault(definition =>
            string.Equals(displayName, definition.DisplayName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(displayName, UiGameName(definition.Kind), StringComparison.OrdinalIgnoreCase));
        game = match?.Kind ?? default;
        return match is not null;
    }

    private static string UiGameName(GameKind game)
        => game == GameKind.RaceRoom
            ? "RaceRoom"
            : GameDefinition.Supported.First(g => g.Kind == game).DisplayName;

    private bool IsMonitored(GameKind game) => game switch
    {
        GameKind.LeMansUltimate => _settings.MonitorLeMansUltimate,
        GameKind.IRacing => _settings.MonitorIRacing,
        GameKind.AssettoCorsa => _settings.MonitorAssettoCorsa,
        GameKind.AssettoCorsaEvo => _settings.MonitorAssettoCorsaEvo,
        GameKind.RaceRoom => _settings.MonitorRaceRoom,
        GameKind.AssettoCorsaCompetizione => _settings.MonitorAssettoCorsaCompetizione,
        GameKind.Automobilista2 => _settings.MonitorAutomobilista2,
        GameKind.RFactor2 => _settings.MonitorRFactor2,
        _ => false
    };

    private static string FindingsPrefix(GameKind game) => game switch
    {
        GameKind.LeMansUltimate => "LMU",
        GameKind.IRacing => "IRACING",
        GameKind.AssettoCorsa => "ASSETTO CORSA",
        GameKind.AssettoCorsaEvo => "AC EVO",
        GameKind.RaceRoom => "RACEROOM",
        GameKind.AssettoCorsaCompetizione => "ACC",
        GameKind.Automobilista2 => "AMS2",
        GameKind.RFactor2 => "RFACTOR 2",
        _ => "SIMULATOR"
    };

    private void SessionStoryAction_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPrimaryIncident is not null) OpenIncident(_selectedPrimaryIncident);
    }

    private void SelectedFindingAction_Click(object sender, RoutedEventArgs e)
    {
        var active = ActiveIncidentFor(_selectedGame);
        if (active is not null) OpenIncident(active);
    }

    private void HomeReviewFinding_Click(object sender, RoutedEventArgs e)
    {
        if (_homeAttentionIncident is { } incident && NeedsReview(incident)) OpenIncident(incident);
        else RefreshHomePage();
    }

    private void OpenIncident(IncidentSummary incident)
    {
        ShowIncidentDetails(incident);
    }

    private void ShowRepairPrompt(IncidentSummary incident)
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        var dialog = new RepairPromptWindow(_monitoring, incident) { Owner = this };
        dialog.ShowDialog();
    }

    private void IncidentAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not IncidentSummary incident) return;
        OpenIncident(incident);
    }

    private void ShowIncidentDetails(IncidentSummary incident, bool automatic = false)
    {
        var details = _monitoring.GetIncidentDetails(incident.Folder);
        if (details is null)
        {
            MessageBox.Show(this,
                "PitMedic retained the finding evidence, but a user-friendly explanation could not be reconstructed for this older record.",
                "Finding review unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }
        Action? runRepair = incident.RepairAvailable && !incident.IsResolved
            ? () => ShowRepairPrompt(incident)
            : null;
        Func<bool>? acknowledgeFinding = !incident.IsResolved && !incident.IsDismissed
            ? () => AcknowledgeIncident(incident)
            : null;
        if (automatic && !IsVisible) Show();
        if (automatic && WindowState == WindowState.Minimized) WindowState = WindowState.Normal;

        var dialog = new IncidentDetailsWindow(details, runRepair, acknowledgeFinding) { Owner = this };
        if (automatic)
        {
            dialog.Show();
            dialog.Activate();
        }
        else
        {
            dialog.ShowDialog();
        }
    }

    private bool AcknowledgeIncident(IncidentSummary incident)
    {
        if (!_monitoring.AcknowledgeIncident(incident.Folder)) return false;
        for (var index = 0; index < _incidents.Count; index++)
        {
            var item = _incidents[index];
            if (!item.Folder.Equals(incident.Folder, StringComparison.OrdinalIgnoreCase)) continue;
            _incidents[index] = item with { IsDismissed = true };
            break;
        }
        if (TryGetGame(incident.Game, out var game)) _liveFaultGames.Remove(game);
        RefreshSimulatorViews();
        RecorderStatus.Text = "Finding acknowledged";
        RefreshIncidents();
        return true;
    }

    private void RepairBannerDismiss_Click(object sender, RoutedEventArgs e)
    {
        _repairBannerDismissed = true;
        RepairBanner.Visibility = Visibility.Collapsed;
    }

    private bool ShowingPowerChart => PowerChartOption.IsChecked == true;

    private void ChartMetric_Checked(object sender, RoutedEventArgs e)
    {
        if (PowerChartOption is null || ChartAxisTop is null || _settings is null) return;
        HideThermalHover();
        DrawChart();
    }

    private void DrawChart()
    {
        var width = Math.Max(1, ThermalCanvas.ActualWidth);
        var height = Math.Max(1, ThermalCanvas.ActualHeight);
        var (windowStart, windowEnd, windowMinutes) = GetThermalWindow();
        var samples = _chart.Where(s => s.Timestamp >= windowStart && s.Timestamp <= windowEnd).ToArray();
        var showPower = ShowingPowerChart;
        if (showPower)
        {
            GraphCpuStatistics.Visibility = Visibility.Collapsed;
            GraphGpuStatistics.Visibility = Visibility.Collapsed;
        }
        else
        {
            var (cpuStatistics, gpuStatistics) = ThermalTraceStatistics.Calculate(samples);
            UpdateGraphStatistics(GraphCpuStatistics, GraphCpuStatisticsValues, cpuStatistics);
            UpdateGraphStatistics(GraphGpuStatistics, GraphGpuStatisticsValues, gpuStatistics);
        }

        ThermalWindowLabel.Text = $"Last {Math.Ceiling(windowMinutes):0} min";
        ChartStartTime.Text = windowStart.ToLocalTime().ToString("t");
        ChartEndTime.Text = windowEnd.ToLocalTime().ToString("t");
        var powerScaleMax = showPower ? GetPowerScaleMax(samples) : 0;
        ChartAxisTop.Text = showPower ? Power((float)powerScaleMax) : Temp(ChartMaximumC);
        ChartAxisMiddle.Text = showPower ? Power((float)(powerScaleMax / 2)) : Temp((ChartMinimumC + ChartMaximumC) / 2);
        ChartAxisBottom.Text = showPower ? Power(0) : Temp(ChartMinimumC);
        CpuLine.Points.Clear();
        GpuLine.Points.Clear();
        GpuPowerLine.Points.Clear();

        var data = Downsample(samples, Math.Max(2, (int)Math.Ceiling(width)));
        foreach (var sample in data)
        {
            var x = ToThermalX(sample.Timestamp, windowStart, windowEnd, width);
            if (showPower)
            {
                if (sample.GpuPowerW is float power)
                    GpuPowerLine.Points.Add(new System.Windows.Point(x, ToPowerY(power, height, powerScaleMax)));
            }
            else
            {
                if (sample.CpuTempC is float cpu) CpuLine.Points.Add(new System.Windows.Point(x, ToY(cpu, height)));
                if (sample.GpuTempC is float gpu) GpuLine.Points.Add(new System.Windows.Point(x, ToY(gpu, height)));
            }
        }

        var hasTrace = showPower ? GpuPowerLine.Points.Count > 1 : CpuLine.Points.Count > 1 || GpuLine.Points.Count > 1;
        ChartEmptyText.Visibility = hasTrace ? Visibility.Collapsed : Visibility.Visible;
    }

    private void UpdateGraphStatistics(TextBlock? label, Run? values, TemperatureStatistics? statistics)
    {
        if (label is null || values is null) return;
        label.Visibility = statistics.HasValue ? Visibility.Visible : Visibility.Collapsed;
        if (statistics is { } stats)
            values.Text = $"  Min {Temp(stats.Minimum)} · Max {Temp(stats.Maximum)} · Avg {Temp(stats.Average)}";
    }

    private static TelemetrySample[] Downsample(TelemetrySample[] data, int maximumPoints)
    {
        if (data.Length <= maximumPoints) return data;
        var result = new TelemetrySample[maximumPoints];
        var scale = (data.Length - 1d) / (maximumPoints - 1d);
        for (var i = 0; i < maximumPoints; i++)
            result[i] = data[(int)Math.Round(i * scale)];
        return result;
    }


    private (DateTimeOffset Start, DateTimeOffset End, double Minutes) GetThermalWindow()
    {
        var end = DateTimeOffset.Now;
        if (_chart.Count == 0)
            return (end.AddMinutes(-1), end, 1);

        var first = _chart.Peek().Timestamp;
        var elapsedMinutes = Math.Max(0, (end - first).TotalMinutes);
        var minutes = Math.Clamp(Math.Max(1, elapsedMinutes), 1, 60);
        var start = elapsedMinutes <= 1 ? end.AddMinutes(-1)
            : elapsedMinutes < 60 ? first
            : end.AddMinutes(-60);

        return (start, end, minutes);
    }

    private static double ToThermalX(DateTimeOffset timestamp, DateTimeOffset windowStart, DateTimeOffset windowEnd, double width)
    {
        var totalSeconds = Math.Max(1.0, (windowEnd - windowStart).TotalSeconds);
        var elapsedSeconds = (timestamp - windowStart).TotalSeconds;
        return Math.Clamp(elapsedSeconds / totalSeconds, 0.0, 1.0) * width;
    }

    private const float ChartMinimumC = 20f;
    private const float ChartMaximumC = 110f;

    private static double ToY(float tempC, double height)
    {
        var clamped = Math.Clamp(tempC, ChartMinimumC, ChartMaximumC);
        return height * (ChartMaximumC - clamped) / (ChartMaximumC - ChartMinimumC);
    }


    private static double GetPowerScaleMax(IReadOnlyList<TelemetrySample> data)
    {
        var maxPower = data.Where(s => s.GpuPowerW.HasValue).Select(s => s.GpuPowerW!.Value).DefaultIfEmpty(0f).Max();
        if (maxPower <= 0) return 150;

        // Keep meaningful vertical headroom so the power trace does not ride along
        // the top edge of the chart during normal GPU load.
        var withHeadroom = Math.Max(150f, maxPower * 1.75f);
        return Math.Ceiling(withHeadroom / 25.0) * 25.0;
    }

    private static double ToPowerY(float watts, double height, double scaleMax)
    {
        var clamped = Math.Clamp(watts, 0f, (float)Math.Max(1.0, scaleMax));
        return height - (clamped / Math.Max(1.0, scaleMax) * height);
    }

    private string Temp(float? valueC)
    {
        if (!valueC.HasValue) return "--°";
        if (_settings.UseFahrenheit) return $"{valueC.Value * 9f / 5f + 32f:0}°F";
        return $"{valueC.Value:0}°C";
    }

    private static string Power(float? watts)
        => watts.HasValue ? $"{watts.Value:0} W" : "-- W";

    private static void SetBar(ProgressBar bar, TextBlock label, float? value)
    {
        bar.Value = Math.Clamp(value ?? 0, 0, 100);
        label.Text = value.HasValue ? $"{value:0}%" : "--%";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            Maximize_Click(sender, e);
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed && WindowState != WindowState.Maximized) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        UpdateMaximizeGlyph();
    }

    private void UpdateMaximizeGlyph()
    {
        if (MaximizeGlyph is null || MaximizeButton is null) return;
        var maximized = WindowState == WindowState.Maximized;
        MaximizeGlyph.Text = maximized ? "❐" : "□";
        MaximizeButton.ToolTip = maximized ? "Restore" : "Maximize";
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    public void OpenIncidentHistory()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        FindingsNav.IsChecked = true;
        FindingsPage.ShowFindings(history: true);
    }

    private void OpenConfigurationRepairs_Click(object sender, RoutedEventArgs e)
    {
        var window = new ConfigurationRepairWindow(_monitoring, _selectedGame, AddIncident) { Owner = this };
        window.ShowDialog();
    }

    private void OpenWindowsRepairs_Click(object sender, RoutedEventArgs e)
    {
        var window = new ConfigurationRepairWindow(_monitoring, null, AddIncident) { Owner = this };
        window.ShowDialog();
    }

    private void OpenIncidents_Click(object sender, RoutedEventArgs e) => OpenIncidentHistory();

    private void OpenSimulatorHistory_Click(object sender, RoutedEventArgs e)
    {
        var software = _incidents.FirstOrDefault(item => IncidentMatches(item, _selectedGame))?.Game
            ?? UiGameName(_selectedGame);
        FindingsNav.IsChecked = true;
        FindingsPage.ShowFindings(history: true, software);
    }

    public void OpenSettingsDialog()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        var window = new SettingsWindow(_monitoring, _anonymousUsage, _updates) { Owner = this };
        window.ShowDialog();
    }

    private void ShowAvailableUpdate(AvailableUpdate update)
    {
        _availableUpdate = update;
        UpdateBannerTitle.Text = update.Title;
        UpdateBannerMessage.Text = $"PitMedic {update.Version} is ready. Download it when you are ready; PitMedic will never install an update without you.";
        UpdateBanner.Visibility = Visibility.Visible;
    }

    private void DownloadUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not null) OpenExternalUrl(_availableUpdate.DownloadUri.AbsoluteUri);
    }

    private void UpdateDetails_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not null) OpenExternalUrl(_availableUpdate.ReleaseUri.AbsoluteUri);
    }

    private void UpdateBannerDismiss_Click(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not null) _updates.Dismiss(_availableUpdate.Version);
        UpdateBanner.Visibility = Visibility.Collapsed;
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSettingsDialog();

    private void ContactEmail_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl($"mailto:{AppInfo.ContactEmail}");

    private void SupportPitMedic_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(AppInfo.SupportUrl);

    private void ProjectWebsite_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(AppInfo.ProjectUrl);

    private static void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppLog.Write($"Could not open external link: {ex.GetType().Name}: {ex.Message}");
            MessageBox.Show("Windows could not open that link in your browser.", "PitMedic", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ThermalCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (ThermalCanvas.ActualWidth <= 1 || ThermalCanvas.ActualHeight <= 1)
        {
            HideThermalHover();
            return;
        }

        var (windowStart, windowEnd, _) = GetThermalWindow();
        var data = _chart.Where(s => s.Timestamp >= windowStart && s.Timestamp <= windowEnd).ToArray();
        if (data.Length < 2)
        {
            HideThermalHover();
            return;
        }

        var point = e.GetPosition(ThermalCanvas);
        var ratio = Math.Clamp(point.X / ThermalCanvas.ActualWidth, 0.0, 1.0);
        var targetTime = windowStart.AddSeconds((windowEnd - windowStart).TotalSeconds * ratio);

        // There is intentionally no hover target in the unused part of a partially-filled
        // configured thermal window. This also ensures details only appear where a trace really exists.
        if (targetTime < data[0].Timestamp || targetTime > data[^1].Timestamp)
        {
            HideThermalHover();
            return;
        }

        var showPower = ShowingPowerChart;
        var cpuAtCursor = showPower ? null : InterpolateMetric(data, targetTime, s => s.CpuTempC);
        var gpuAtCursor = showPower ? null : InterpolateMetric(data, targetTime, s => s.GpuTempC);
        var powerAtCursor = showPower ? InterpolateMetric(data, targetTime, s => s.GpuPowerW) : null;
        var powerScaleMax = showPower ? GetPowerScaleMax(data) : 0;

        // Only reveal graph details when the pointer is actually touching a plotted line.
        const double hitTolerance = 7.0;
        var cpuY = cpuAtCursor.HasValue ? ToY(cpuAtCursor.Value, ThermalCanvas.ActualHeight) : double.NaN;
        var gpuY = gpuAtCursor.HasValue ? ToY(gpuAtCursor.Value, ThermalCanvas.ActualHeight) : double.NaN;
        var powerY = powerAtCursor.HasValue ? ToPowerY(powerAtCursor.Value, ThermalCanvas.ActualHeight, powerScaleMax) : double.NaN;
        var cpuDistance = double.IsNaN(cpuY) ? double.MaxValue : Math.Abs(point.Y - cpuY);
        var gpuDistance = double.IsNaN(gpuY) ? double.MaxValue : Math.Abs(point.Y - gpuY);
        var powerDistance = double.IsNaN(powerY) ? double.MaxValue : Math.Abs(point.Y - powerY);
        var nearestDistance = Math.Min(cpuDistance, Math.Min(gpuDistance, powerDistance));

        if (nearestDistance > hitTolerance)
        {
            HideThermalHover();
            return;
        }

        var selectedMetric = cpuDistance <= gpuDistance && cpuDistance <= powerDistance
            ? 0
            : gpuDistance <= powerDistance ? 1 : 2;
        var selectedY = selectedMetric == 0 ? cpuY : selectedMetric == 1 ? gpuY : powerY;
        var x = point.X;

        HoverLine.X1 = x;
        HoverLine.X2 = x;
        HoverLine.Y1 = Math.Max(0, selectedY - 18);
        HoverLine.Y2 = Math.Min(ThermalCanvas.ActualHeight, selectedY + 18);
        HoverLine.Visibility = Visibility.Visible;

        HoverCpuDot.Visibility = Visibility.Collapsed;
        HoverGpuDot.Visibility = Visibility.Collapsed;
        HoverPowerDot.Visibility = Visibility.Collapsed;
        if (selectedMetric == 0)
            PositionTempHoverDot(HoverCpuDot, x, cpuAtCursor, ThermalCanvas.ActualHeight);
        else if (selectedMetric == 1)
            PositionTempHoverDot(HoverGpuDot, x, gpuAtCursor, ThermalCanvas.ActualHeight);
        else
            PositionPowerHoverDot(HoverPowerDot, x, powerAtCursor, ThermalCanvas.ActualHeight, powerScaleMax);

        ThermalTooltipTime.Text = targetTime.ToLocalTime().ToString("T");
        ThermalTooltipCpu.Visibility = showPower ? Visibility.Collapsed : Visibility.Visible;
        ThermalTooltipGpu.Visibility = ThermalTooltipCpu.Visibility;
        ThermalTooltipPower.Visibility = showPower ? Visibility.Visible : Visibility.Collapsed;
        ThermalTooltipCpu.Text = $"CPU  {Temp(cpuAtCursor)}";
        ThermalTooltipGpu.Text = $"GPU  {Temp(gpuAtCursor)}";
        ThermalTooltipPower.Text = $"GPU Power  {Power(powerAtCursor)}";

        const double tooltipWidth = 165;
        var left = x + 12;
        if (left + tooltipWidth > ThermalCanvas.ActualWidth) left = Math.Max(6, x - tooltipWidth - 12);
        var top = Math.Clamp(selectedY - 48, 6, Math.Max(6, ThermalCanvas.ActualHeight - 105));
        Canvas.SetLeft(ThermalTooltip, left);
        Canvas.SetTop(ThermalTooltip, top);
        ThermalTooltip.Visibility = Visibility.Visible;
    }

    private static float? InterpolateMetric(
        IReadOnlyList<TelemetrySample> data,
        DateTimeOffset targetTime,
        Func<TelemetrySample, float?> selector)
    {
        if (data.Count == 0 || targetTime < data[0].Timestamp || targetTime > data[^1].Timestamp) return null;

        var rightIndex = 1;
        while (rightIndex < data.Count && data[rightIndex].Timestamp < targetTime) rightIndex++;
        if (rightIndex >= data.Count) return selector(data[^1]);

        var left = data[rightIndex - 1];
        var right = data[rightIndex];
        var leftValue = selector(left);
        var rightValue = selector(right);
        if (!leftValue.HasValue || !rightValue.HasValue) return null;

        var spanSeconds = (right.Timestamp - left.Timestamp).TotalSeconds;
        if (spanSeconds <= 0.001) return rightValue;

        var fraction = Math.Clamp((targetTime - left.Timestamp).TotalSeconds / spanSeconds, 0.0, 1.0);
        return (float)(leftValue.Value + ((rightValue.Value - leftValue.Value) * fraction));
    }

    private static void PositionTempHoverDot(System.Windows.Shapes.Ellipse dot, double x, float? tempC, double height)
    {
        if (!tempC.HasValue)
        {
            dot.Visibility = Visibility.Collapsed;
            return;
        }
        Canvas.SetLeft(dot, x - 4);
        Canvas.SetTop(dot, ToY(tempC.Value, height) - 4);
        dot.Visibility = Visibility.Visible;
    }

    private static void PositionPowerHoverDot(System.Windows.Shapes.Ellipse dot, double x, float? watts, double height, double scaleMax)
    {
        if (!watts.HasValue)
        {
            dot.Visibility = Visibility.Collapsed;
            return;
        }
        Canvas.SetLeft(dot, x - 4);
        Canvas.SetTop(dot, ToPowerY(watts.Value, height, scaleMax) - 4);
        dot.Visibility = Visibility.Visible;
    }

    private void HideThermalHover()
    {
        HoverLine.Visibility = Visibility.Collapsed;
        HoverCpuDot.Visibility = Visibility.Collapsed;
        HoverGpuDot.Visibility = Visibility.Collapsed;
        HoverPowerDot.Visibility = Visibility.Collapsed;
        ThermalTooltip.Visibility = Visibility.Collapsed;
    }

    private void ThermalCanvas_MouseLeave(object sender, MouseEventArgs e) => HideThermalHover();

    private void ThermalCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();

    private sealed record CompanionSoftwareDisplayItem(
        string Name,
        string Detail,
        string Status,
        Brush StatusBrush);

    private sealed record SupportedSoftwareDisplayItem(
        string Name,
        string Detail);
}
