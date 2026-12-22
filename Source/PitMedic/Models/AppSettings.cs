namespace PitMedic.Models;

public sealed class AppSettings
{
    public bool MonitorLeMansUltimate { get; set; } = true;
    public bool MonitorIRacing { get; set; } = true;
    public bool MonitorAssettoCorsa { get; set; } = true;
    public bool MonitorAssettoCorsaEvo { get; set; } = true;
    public bool MonitorRaceRoom { get; set; } = true;
    public bool MonitorAssettoCorsaCompetizione { get; set; } = true;
    public bool MonitorRFactor2 { get; set; } = true;
    public bool MonitorAutomobilista2 { get; set; } = true;
    public bool MonitorCompanionSoftware { get; set; } = true;

    public bool MonitorCpuTemperature { get; set; } = true;
    public bool MonitorCpuLoad { get; set; } = true;
    public bool MonitorCpuClock { get; set; } = true;
    public bool MonitorCpuPower { get; set; } = true;
    public bool MonitorGpuTemperature { get; set; } = true;
    public bool MonitorGpuHotspot { get; set; } = true;
    public bool MonitorGpuMemoryTemperature { get; set; } = true;
    public bool MonitorGpuLoad { get; set; } = true;
    public bool MonitorGpuClock { get; set; } = true;
    public bool MonitorGpuPower { get; set; } = true;
    public bool MonitorGpuFan { get; set; } = true;
    public bool MonitorGpuMemory { get; set; } = true;
    public bool MonitorSystemMemory { get; set; } = true;
    public bool MonitorThermalLimits { get; set; } = true;
    public bool MonitorWindowsHealth { get; set; } = true;

    public int SamplingSeconds { get; set; } = 2;
    public int BufferMinutes { get; set; } = 10;
    public int ThermalTraceMinutes { get; set; } = 10;
    public bool CaptureEveryGameExit { get; set; } = false;
    public bool StartWithWindows { get; set; } = true;
    public bool LaunchMinimized { get; set; } = false;
    public bool UseFahrenheit { get; set; } = false;
    // Older builds saved startup checks and usage separately. Neither is consent to download.
    public bool CheckForUpdates { get; set; }
    public bool DownloadUpdatesAutomatically { get; set; }
    internal bool AutoDownloadEnabled => CheckForUpdates && DownloadUpdatesAutomatically && ShareAnonymousUsage == true;

    internal void SetAutomaticUpdates(bool enabled)
    {
        CheckForUpdates = enabled;
        DownloadUpdatesAutomatically = enabled;
        ShareAnonymousUsage = enabled;
    }

    internal void CompleteFirstRun(bool confirmed, bool enabled)
    {
        if (ShareAnonymousUsage is null) SetAutomaticUpdates(confirmed && enabled);
    }

    public bool AutoRunSafeRepairs { get; set; } = true;
    public bool AlwaysAskBeforeRepair { get; set; } = false;
    public bool KeepRepairBackups { get; set; } = true;

    // null means the one-time consent choice has not been shown yet.
    public bool? ShareAnonymousUsage { get; set; }

}
