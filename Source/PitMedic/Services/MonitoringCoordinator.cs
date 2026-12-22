using PitMedic.Models;

namespace PitMedic.Services;

public sealed class MonitoringCoordinator : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private readonly HardwareMonitorService _hardware = new();
    private readonly TelemetryBuffer _buffer = new(3600);
    private readonly IncidentRecorder _incidents = new();
    private readonly RepairService _repairs;
    private readonly GameWatchService _games;
    private readonly CompanionSoftwareWatchService _companions;
    private readonly SettingsService _settings;
    private readonly UsageStatsService _usage = new();
    private readonly SimulatorSessionStore _lastSessions = new();
    private readonly PassiveHealthMonitor _health = new();
    private Task? _loop;

    public event Action<TelemetrySample>? TelemetryUpdated;
    public event Action<GameKind, bool>? GameStatusChanged;
    public event Action<CompanionSoftwareStatus>? CompanionSoftwareStatusChanged;
    public event Action<LiveFaultEvidence>? LiveFaultDetected;
    public event Action<IncidentSummary>? IncidentCreated;
    public event Action<RepairStatus>? RepairStatusChanged;
    public event Action<AppSettings>? SettingsChanged;
    public event Action<SimulatorSessionSummary>? SessionCompleted;
    internal event Action? PassiveHealthChanged;
    internal PassiveHealthStatus PassiveHealth => _health.Status;

    public MonitoringCoordinator(SettingsService settings)
    {
        _settings = settings;
        _games = new GameWatchService(_buffer, _incidents, _settings);
        _companions = new CompanionSoftwareWatchService(_buffer, _incidents, _settings);
        _repairs = new RepairService(_usage, games: _games) { ExpectCompanionExit = _companions.ExpectRecoveryExit };
        _games.GameStatusChanged += (g, running) =>
        {
            if (running) _usage.RecordSessionStarted();
            GameStatusChanged?.Invoke(g, running);
        };
        _games.LiveFaultDetected += fault => LiveFaultDetected?.Invoke(fault);
        _games.SessionCompleted += session =>
        {
            _lastSessions.Save(session);
            SessionCompleted?.Invoke(session);
        };
        _companions.StatusChanged += status => CompanionSoftwareStatusChanged?.Invoke(status);
        _incidents.IncidentCreated += i =>
        {
            IncidentCreated?.Invoke(i);
        };
        _repairs.StatusChanged += s => RepairStatusChanged?.Invoke(s);
        _settings.SettingsChanged += s => SettingsChanged?.Invoke(s);
    }

    public SettingsService Settings => _settings;
    public RepairStatus? CurrentRepair => _repairs.Current;

    public void Start()
    {
        if (_loop is not null) return;
        _loop = Task.Run(RunAsync);
    }

    private async Task RunAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                var settings = _settings.Current;
                var sample = _hardware.Read(settings, settings.MonitorThermalLimits && _games.HasTrackedSession);
                _buffer.Add(sample);
                TelemetryUpdated?.Invoke(sample);
                _games.Scan();
                _games.RecordThermalSample(sample, settings.MonitorThermalLimits);
                if (_health.Update(settings.MonitorWindowsHealth, _games.HasTrackedSession, _games))
                    PassiveHealthChanged?.Invoke();
                _companions.Scan();
                await Task.Delay(TimeSpan.FromSeconds(settings.SamplingSeconds), _cts.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            AppLog.Write($"Monitoring loop stopped unexpectedly: {ex}");
        }
    }

    public bool IsGameRunning(GameKind kind) => _games.IsRunning(kind);
    public SimulatorSessionSummary? LastSession(GameKind kind) => _lastSessions.Get(kind);
    public IReadOnlyList<CompanionSoftwareStatus> CompanionSoftwareStatuses() => _companions.StatusSnapshot();
    public IReadOnlyList<IncidentSummary> RecentIncidents() => _incidents.LoadRecent();
    public IReadOnlyList<IncidentSummary> IncidentHistory() => _incidents.LoadHistory();
    public IncidentRecord? GetIncident(string folder) => _incidents.LoadRecord(folder);
    public IncidentDetailsData? GetIncidentDetails(string folder)
    {
        var incident = _incidents.LoadRecord(folder);
        return incident is null ? null : IncidentDetailsService.Build(incident);
    }
    public IncidentSummary CreateConfigurationRepairRequest(GameKind game, string id) => _incidents.CreateConfigurationRepairRequest(game, id);
    public IncidentSummary CreateWindowsRepairRequest(string id) => _incidents.CreateWindowsRepairRequest(id);

    public bool AcknowledgeIncident(string folder) => _incidents.Acknowledge(folder);

    public void CancelRepair() => _repairs.Cancel();

    internal bool HasRunningMozaReplacement(IncidentSummary summary) =>
        CompanionRecoveryPolicy.IsMoza(summary.Game)
        && _incidents.LoadRecord(summary.Folder) is { } incident
        && RepairService.HasRunningMozaReplacement(incident);

    public bool BeginRepair(string incidentFolder, bool automatic = false, string? approvedId = null)
    {
        var incident = _incidents.LoadRecord(incidentFolder);
        if (incident is null) return false;
        var plan = RepairPlanner.TryCreateFromIncident(incident);
        if (plan is null || approvedId is not null && plan.Id != approvedId) return false;
        return _repairs.Begin(incident, plan, _settings.Current, automatic);
    }

    public CapabilitiesSnapshot CapabilitiesStats() => _usage.Snapshot();

    public Task<IncidentSummary> CaptureSnapshotAsync()
    {
        var settings = _settings.Current;
        return _incidents.CaptureSnapshotAsync(_buffer.Snapshot(settings.BufferMinutes));
    }

    public string WriteSensorReport() => _hardware.WriteSensorReport();

    public void Dispose()
    {
        _cts.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(2)); } catch { }
        _repairs.Dispose();
        _companions.Dispose();
        _games.Dispose();
        _hardware.Dispose();
        _cts.Dispose();
    }
}
