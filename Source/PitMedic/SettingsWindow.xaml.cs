using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class SettingsWindow : Window
{
    private readonly MonitoringCoordinator _monitoring;
    private readonly SettingsService _settings;
    private readonly AnonymousUsageService _anonymousUsage;
    private readonly UpdateService _updates;
    private AppSettings? _previousOptions;

    public SettingsWindow(MonitoringCoordinator monitoring, AnonymousUsageService anonymousUsage, UpdateService updates)
    {
        InitializeComponent();
        _monitoring = monitoring;
        _settings = monitoring.Settings;
        _anonymousUsage = anonymousUsage;
        _updates = updates;
        LoadSettings(_settings.Current);
        Loaded += async (_, _) => DriverStatus.Text = await System.Threading.Tasks.Task.Run(DriverPrerequisites.GetReport);
    }

    private void LoadSettings(AppSettings s)
    {
        MonitorLmu.IsChecked = s.MonitorLeMansUltimate;
        MonitorIRacing.IsChecked = s.MonitorIRacing;
        MonitorAc.IsChecked = s.MonitorAssettoCorsa;
        MonitorAce.IsChecked = s.MonitorAssettoCorsaEvo;
        MonitorRaceRoom.IsChecked = s.MonitorRaceRoom;
        MonitorAcc.IsChecked = s.MonitorAssettoCorsaCompetizione;
        MonitorAms2.IsChecked = s.MonitorAutomobilista2;
        MonitorRFactor2.IsChecked = s.MonitorRFactor2;
        MonitorCompanionSoftware.IsChecked = s.MonitorCompanionSoftware;
        CpuTemp.IsChecked = s.MonitorCpuTemperature;
        CpuLoad.IsChecked = s.MonitorCpuLoad;
        CpuClock.IsChecked = s.MonitorCpuClock;
        CpuPower.IsChecked = s.MonitorCpuPower;
        GpuTemp.IsChecked = s.MonitorGpuTemperature;
        GpuHotspot.IsChecked = s.MonitorGpuHotspot;
        GpuMemTemp.IsChecked = s.MonitorGpuMemoryTemperature;
        GpuLoad.IsChecked = s.MonitorGpuLoad;
        GpuClock.IsChecked = s.MonitorGpuClock;
        GpuPower.IsChecked = s.MonitorGpuPower;
        GpuFan.IsChecked = s.MonitorGpuFan;
        GpuMemory.IsChecked = s.MonitorGpuMemory;
        SystemMemory.IsChecked = s.MonitorSystemMemory;
        MonitorThermalLimits.IsChecked = s.MonitorThermalLimits;
        MonitorWindowsHealth.IsChecked = s.MonitorWindowsHealth;
        CaptureEveryExit.IsChecked = s.CaptureEveryGameExit;
        StartWithWindows.IsChecked = s.StartWithWindows;
        MeasurementUnits.SelectedIndex = s.UseFahrenheit ? 1 : 0;
        NotifyUpdates.IsChecked = s.CheckForUpdates;
        AutomaticUpdates.IsChecked = s.AutoDownloadEnabled;
        _previousOptions = !s.AutoDownloadEnabled && s.ShareAnonymousUsage == true ? s : null;
        PreviousOptions.Visibility = _previousOptions is null ? Visibility.Collapsed : Visibility.Visible;
        PreviousStatus.Text = "Your previous setting still shares anonymous usage counts.";
        AnonymousUsageStatus.Text = s.ShareAnonymousUsage == true ? "Usage reporting " + _anonymousUsage.GetStatusText() : "";
        AnonymousUsageStatus.Visibility = s.ShareAnonymousUsage == true ? Visibility.Visible : Visibility.Collapsed;
        UpdateCheckStatus.Text = $"Installed version {AppInfo.Version}";
        AutoRunSafeRepairs.IsChecked = s.AutoRunSafeRepairs;
        AlwaysAskBeforeRepair.IsChecked = s.AlwaysAskBeforeRepair;
        KeepRepairBackups.IsChecked = s.KeepRepairBackups;
    }

    private void AutomaticUpdates_Checked(object sender, RoutedEventArgs e)
    {
        if (NotifyUpdates is not null) NotifyUpdates.IsChecked = true;
    }

    private void NotifyUpdates_Unchecked(object sender, RoutedEventArgs e)
    {
        if (AutomaticUpdates is not null) AutomaticUpdates.IsChecked = false;
    }

    private void DisablePrevious_Click(object sender, RoutedEventArgs e)
    {
        _previousOptions = null;
        PreviousOptions.Visibility = Visibility.Collapsed;
        AutomaticUpdates.IsChecked = false;
    }

    private AppSettings ReadSettings()
    {
        var value = new AppSettings
        {
            MonitorLeMansUltimate = MonitorLmu.IsChecked == true,
            MonitorIRacing = MonitorIRacing.IsChecked == true,
            MonitorAssettoCorsa = MonitorAc.IsChecked == true,
            MonitorAssettoCorsaEvo = MonitorAce.IsChecked == true,
            MonitorRaceRoom = MonitorRaceRoom.IsChecked == true,
            MonitorAssettoCorsaCompetizione = MonitorAcc.IsChecked == true,
            MonitorAutomobilista2 = MonitorAms2.IsChecked == true,
            MonitorRFactor2 = MonitorRFactor2.IsChecked == true,
            MonitorCompanionSoftware = MonitorCompanionSoftware.IsChecked == true,
            MonitorCpuTemperature = CpuTemp.IsChecked == true,
            MonitorCpuLoad = CpuLoad.IsChecked == true,
            MonitorCpuClock = CpuClock.IsChecked == true,
            MonitorCpuPower = CpuPower.IsChecked == true,
            MonitorGpuTemperature = GpuTemp.IsChecked == true,
            MonitorGpuHotspot = GpuHotspot.IsChecked == true,
            MonitorGpuMemoryTemperature = GpuMemTemp.IsChecked == true,
            MonitorGpuLoad = GpuLoad.IsChecked == true,
            MonitorGpuClock = GpuClock.IsChecked == true,
            MonitorGpuPower = GpuPower.IsChecked == true,
            MonitorGpuFan = GpuFan.IsChecked == true,
            MonitorGpuMemory = GpuMemory.IsChecked == true,
            MonitorSystemMemory = SystemMemory.IsChecked == true,
            MonitorThermalLimits = MonitorThermalLimits.IsChecked == true,
            MonitorWindowsHealth = MonitorWindowsHealth.IsChecked == true,
            SamplingSeconds = _settings.Current.SamplingSeconds,
            BufferMinutes = _settings.Current.BufferMinutes,
            ThermalTraceMinutes = _settings.Current.ThermalTraceMinutes,
            CaptureEveryGameExit = CaptureEveryExit.IsChecked == true,
            StartWithWindows = StartWithWindows.IsChecked == true,
            LaunchMinimized = false,
            UseFahrenheit = (MeasurementUnits.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "Imperial",
            AutoRunSafeRepairs = AutoRunSafeRepairs.IsChecked == true,
            AlwaysAskBeforeRepair = AlwaysAskBeforeRepair.IsChecked == true,
            KeepRepairBackups = KeepRepairBackups.IsChecked == true
        };
        if (AutomaticUpdates.IsChecked == true) value.SetAutomaticUpdates(true);
        else
        {
            value.CheckForUpdates = NotifyUpdates.IsChecked == true;
            value.ShareAnonymousUsage = _previousOptions?.ShareAnonymousUsage == true;
        }
        return value;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var value = ReadSettings();
        _settings.Save(value);
        DialogResult = true;
        Close();
    }

    private void Defaults_Click(object sender, RoutedEventArgs e) => LoadSettings(new AppSettings());
    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void WindowsUpdate_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:windowsupdate") { UseShellExecute = true }); }
        catch (Exception ex) { DriverStatus.Text = $"Could not open Windows Update: {ex.Message}"; }
    }

    private void SensorReport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = _monitoring.WriteSensorReport();
            SensorReportText.Text = System.IO.File.ReadAllText(path);
            SensorReportStatus.Text = "Sensor report · Select text to copy individual readings.";
            SensorReportText.Visibility = Visibility.Visible;
            SensorReportText.ScrollToHome();
            SensorReportText.BringIntoView();
        }
        catch (Exception ex)
        {
            SensorReportText.Visibility = Visibility.Collapsed;
            SensorReportStatus.Text = $"Could not create sensor report: {ex.Message}";
        }
    }

    private void AnonymousUsagePreview_Click(object sender, RoutedEventArgs e) =>
        AnonymousUsagePreviewWindow.ShowFor(this, _anonymousUsage);

    private void Privacy_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(AppInfo.PrivacyUrl) { UseShellExecute = true });

    private async void CheckForUpdatesNow_Click(object sender, RoutedEventArgs e)
    {
        CheckForUpdatesNow.IsEnabled = false;
        UpdateCheckStatus.Text = "Checking for updates…";
        try
        {
            var result = await _updates.CheckAsync(force: true, CancellationToken.None);
            UpdateCheckStatus.Text = result.Update is null ? result.Message
                : $"{result.Message} Close Settings to see it in PitMedic.";
        }
        finally
        {
            CheckForUpdatesNow.IsEnabled = true;
        }
    }


}
