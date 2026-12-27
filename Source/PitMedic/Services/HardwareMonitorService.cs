using System.Text;
using Microsoft.Win32;
using LibreHardwareMonitor.Hardware;
using PitMedic.Models;

namespace PitMedic.Services;

public sealed class HardwareMonitorService : IDisposable
{
    private readonly Computer _computer;
    private readonly UpdateVisitor _visitor = new();
    private readonly ProtectedSensorClient _protectedSensors = new();
    private readonly NvidiaThermalMonitor _nvidiaThermals = new();
    private readonly object _gate = new();
    private readonly bool _opened;
    private IReadOnlyList<IHardware> _allHardware = Array.Empty<IHardware>();
    private IReadOnlyList<IHardware> _cpuHardware = Array.Empty<IHardware>();
    private IReadOnlyList<IHardware> _gpuHardware = Array.Empty<IHardware>();
    private IReadOnlyList<IHardware> _memoryHardware = Array.Empty<IHardware>();

    public HardwareMonitorService()
    {
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsMotherboardEnabled = true,
            IsControllerEnabled = true
        };
        try
        {
            _computer.Open();
            _opened = true;
            CacheHardwareTopology();
        }
        catch (Exception ex)
        {
            // Hardware sensors are useful context, but they are not a reason to run the whole
            // application as administrator. Monitoring continues without sensor values when
            // the installed driver or the current Windows policy denies access.
            AppLog.Write($"Hardware sensor access unavailable: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public TelemetrySample Read(AppSettings settings, bool collectThermalLimits = false)
    {
        lock (_gate)
        {
            var gpuThermalLimited = collectThermalLimits ? _nvidiaThermals.Read() : null;
            if (!_opened)
            {
                if (settings.MonitorCpuTemperature || collectThermalLimits) _protectedSensors.EnsureStarted();
                return MergeProtectedCpu(new TelemetrySample { Timestamp = DateTimeOffset.Now, NvidiaGpuThermalLimited = gpuThermalLimited }, collectThermalLimits);
            }

            try
            {
                _computer.Accept(_visitor);
                var all = _allHardware;
                var cpu = _cpuHardware;
                var gpu = _gpuHardware;
                var memory = _memoryHardware;
                (float? vramUsed, float? vramTotal) = settings.MonitorGpuMemory ? ReadGpuMemory(gpu) : (null, null);
                // These are physical-memory Data sensors (GB in LHM 0.9.6), not virtual/commit memory.
                var ramUsed = settings.MonitorSystemMemory
                    ? HardwarePresentation.Megabytes(Named(memory, SensorType.Data, "Memory Used"), true) : null;
                var ramAvailable = settings.MonitorSystemMemory
                    ? HardwarePresentation.Megabytes(Named(memory, SensorType.Data, "Memory Available"), true) : null;

                var sample = new TelemetrySample
                {
                    Timestamp = DateTimeOffset.Now,
                    CpuTempC = settings.MonitorCpuTemperature ? BestCpuTemp(cpu, all) : null,
                    CpuThermalHeadroomC = collectThermalLimits ? CpuSensorPolicy.ThermalHeadroom(Sensors(cpu, SensorType.Temperature).Select(s => (s.Name, s.Value))) : null,
                    CpuLoadPct = settings.MonitorCpuLoad ? (Named(cpu, SensorType.Load, "CPU Total") ?? Max(cpu, SensorType.Load)) : null,
                    CpuClockMhz = settings.MonitorCpuClock ? CpuSensorPolicy.PositiveReading(Max(cpu, SensorType.Clock)) : null,
                    CpuPowerW = settings.MonitorCpuPower ? (Named(cpu, SensorType.Power, "CPU Package") ?? Max(cpu, SensorType.Power)) : null,
                    GpuTempC = settings.MonitorGpuTemperature ? (Named(gpu, SensorType.Temperature, "GPU Core") ?? Max(gpu, SensorType.Temperature)) : null,
                    GpuHotspotC = settings.MonitorGpuHotspot ? NameContains(gpu, SensorType.Temperature, "hot spot", "hotspot") : null,
                    GpuMemoryTempC = settings.MonitorGpuMemoryTemperature ? NameContains(gpu, SensorType.Temperature, "memory junction", "memory temperature", "gpu memory") : null,
                    GpuLoadPct = settings.MonitorGpuLoad ? (Named(gpu, SensorType.Load, "GPU Core") ?? Max(gpu, SensorType.Load)) : null,
                    GpuClockMhz = settings.MonitorGpuClock ? (Named(gpu, SensorType.Clock, "GPU Core") ?? Max(gpu, SensorType.Clock)) : null,
                    GpuPowerW = settings.MonitorGpuPower ? (NameContains(gpu, SensorType.Power, "gpu package", "gpu power", "total board") ?? Max(gpu, SensorType.Power)) : null,
                    NvidiaGpuThermalLimited = gpuThermalLimited,
                    GpuFanRpm = settings.MonitorGpuFan ? Max(gpu, SensorType.Fan) : null,
                    GpuMemoryUsedMb = vramUsed,
                    GpuMemoryTotalMb = vramTotal,
                    MemoryLoadPct = settings.MonitorSystemMemory
                        ? HardwarePresentation.Percent(Named(memory, SensorType.Load, "Memory"))
                            ?? HardwarePresentation.MemoryPercent(ramUsed, HardwarePresentation.MemoryTotal(ramUsed, ramAvailable)) : null,
                    MemoryUsedMb = ramUsed,
                    MemoryTotalMb = HardwarePresentation.MemoryTotal(ramUsed, ramAvailable)
                };

                if ((settings.MonitorCpuTemperature && !sample.CpuTempC.HasValue)
                    || (collectThermalLimits && !sample.CpuThermalHeadroomC.HasValue))
                    _protectedSensors.EnsureStarted();

                if (sample.CpuThermalHeadroomC.HasValue)
                    sample = sample with { CpuThermalReadingAt = sample.Timestamp };
                return MergeProtectedCpu(sample, collectThermalLimits);
            }
            catch (Exception ex)
            {
                AppLog.Write($"Hardware read failed: {ex.GetType().Name}: {ex.Message}");
                if (settings.MonitorCpuTemperature || collectThermalLimits) _protectedSensors.EnsureStarted();
                return MergeProtectedCpu(new TelemetrySample { Timestamp = DateTimeOffset.Now, NvidiaGpuThermalLimited = gpuThermalLimited }, collectThermalLimits);
            }
        }
    }

    public string WriteSensorReport()
    {
        lock (_gate)
        {
            var sb = new StringBuilder();
            sb.AppendLine("PITMEDIC SENSOR REPORT");
            sb.AppendLine(DriverPrerequisites.GetReport());
            sb.AppendLine($"Generated: {DateTimeOffset.Now:O}");
            sb.AppendLine($"LibreHardwareMonitor: 0.9.6");
            sb.AppendLine($"PawnIO: {ReadPawnIoVersion() ?? "Not detected"}");
            sb.AppendLine($"Read-only installed sensor service: {_protectedSensors.GetDiagnosticStatus()}");
            sb.AppendLine();
            if (!_opened)
            {
                sb.AppendLine("Sensor access is unavailable in this Windows session.");
                sb.AppendLine("PitMedic continues simulator monitoring without hardware telemetry.");
            }
            try
            {
                if (_opened)
                {
                    _computer.Accept(_visitor);
                    foreach (var hardware in _allHardware)
                    {
                        sb.AppendLine($"[{hardware.HardwareType}] {hardware.Name}");
                        foreach (var sensor in hardware.Sensors.OrderBy(s => s.SensorType).ThenBy(s => s.Name))
                            sb.AppendLine($"  {sensor.SensorType,-14} {sensor.Name,-38} = {(sensor.Value.HasValue ? sensor.Value.Value.ToString("0.###") : "N/A")}");
                        sb.AppendLine();
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Sensor enumeration failed: {ex}");
            }
            Directory.CreateDirectory(AppPaths.Root);
            File.WriteAllText(AppPaths.SensorReport, sb.ToString());
            return AppPaths.SensorReport;
        }
    }

    private static IEnumerable<IHardware> Flatten(IEnumerable<IHardware> hardware)
    {
        foreach (var item in hardware)
        {
            yield return item;
            foreach (var sub in Flatten(item.SubHardware))
                yield return sub;
        }
    }

    private void CacheHardwareTopology()
    {
        _allHardware = Flatten(_computer.Hardware).ToArray();
        _cpuHardware = _allHardware.Where(h => h.HardwareType == HardwareType.Cpu).ToArray();
        _gpuHardware = _allHardware.Where(IsGpu).ToArray();
        _memoryHardware = _allHardware.Where(h => h.HardwareType == HardwareType.Memory).ToArray();
    }

    private static bool IsGpu(IHardware h) => h.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;

    private static IEnumerable<ISensor> Sensors(IEnumerable<IHardware> hardware, SensorType type) =>
        hardware.SelectMany(h => h.Sensors).Where(s => s.SensorType == type && s.Value.HasValue);

    private static float? Named(IEnumerable<IHardware> hardware, SensorType type, string name) =>
        Sensors(hardware, type).FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

    private static float? NameContains(IEnumerable<IHardware> hardware, SensorType type, params string[] fragments)
    {
        var sensor = Sensors(hardware, type).FirstOrDefault(s => fragments.Any(f => s.Name.Contains(f, StringComparison.OrdinalIgnoreCase)));
        return sensor?.Value;
    }

    private static float? Max(IEnumerable<IHardware> hardware, SensorType type)
    {
        var values = Sensors(hardware, type).Select(s => s.Value!.Value).ToArray();
        return values.Length == 0 ? null : values.Max();
    }

    private static float? BestCpuTemp(IEnumerable<IHardware> cpu, IEnumerable<IHardware> all)
    {
        var cpuTemps = Sensors(cpu, SensorType.Temperature)
            .Where(s => !CpuSensorPolicy.IsThermalHeadroomName(s.Name))
            .Where(s => CpuSensorPolicy.PositiveReading(s.Value).HasValue).ToList();
        var preferredNames = new[] { "CPU Package", "Package", "Tctl/Tdie", "Tctl", "Tdie", "Core Max", "Core Average" };
        foreach (var preferred in preferredNames)
        {
            var sensor = cpuTemps.FirstOrDefault(s => s.Name.Equals(preferred, StringComparison.OrdinalIgnoreCase))
                      ?? cpuTemps.FirstOrDefault(s => s.Name.Contains(preferred, StringComparison.OrdinalIgnoreCase));
            if (sensor?.Value is float value) return value;
        }
        if (cpuTemps.Count > 0) return cpuTemps.Max(s => s.Value!.Value);

        // Some boards expose CPU temperature through the Super I/O / motherboard tree instead of the CPU node.
        var fallback = Sensors(all.Where(h => h.HardwareType is HardwareType.Motherboard or HardwareType.SuperIO), SensorType.Temperature)
            .Where(s => CpuSensorPolicy.PositiveReading(s.Value).HasValue)
            .Where(s => s.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase)
                     || s.Name.Contains("Tctl", StringComparison.OrdinalIgnoreCase)
                     || s.Name.Contains("Tdie", StringComparison.OrdinalIgnoreCase)
                     || s.Name.Contains("Package", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(s => ScoreCpuTemperatureName(s.Name))
            .FirstOrDefault();
        return fallback?.Value;
    }

    private static int ScoreCpuTemperatureName(string name)
    {
        if (name.Contains("CPU Package", StringComparison.OrdinalIgnoreCase)) return 100;
        if (name.Contains("Tctl", StringComparison.OrdinalIgnoreCase) || name.Contains("Tdie", StringComparison.OrdinalIgnoreCase)) return 90;
        if (name.Contains("CPU", StringComparison.OrdinalIgnoreCase)) return 80;
        if (name.Contains("Package", StringComparison.OrdinalIgnoreCase)) return 60;
        return 0;
    }

    private static (float? Used, float? Total) ReadGpuMemory(IEnumerable<IHardware> gpu)
    {
        // In LibreHardwareMonitor 0.9.6 SmallData is MB and Data is GB.
        // Match used/total on the same adapter and from the same sensor family.
        // A small MB value is not a GB reading.
        (float? Used, float? Total) partial = (null, null);
        foreach (var adapter in gpu)
        {
            foreach (var (usedName, totalName) in new[]
            {
                ("GPU Memory Used", "GPU Memory Total"),
                ("D3D Dedicated Memory Used", "D3D Dedicated Memory Total"),
                ("Dedicated Memory Used", "Dedicated Memory Total")
            })
            {
                foreach (var type in new[] { SensorType.SmallData, SensorType.Data })
                {
                    var used = HardwarePresentation.Megabytes(Named(new[] { adapter }, type, usedName), type == SensorType.Data);
                    var total = HardwarePresentation.Megabytes(Named(new[] { adapter }, type, totalName), type == SensorType.Data);
                    if (used.HasValue && total is > 0 && used.Value <= total.Value) return (used, total);
                    if (!partial.Used.HasValue && !partial.Total.HasValue && (used.HasValue || total is > 0))
                        partial = (used, total is > 0 ? total : null);
                }
            }
        }
        return partial;
    }

    private TelemetrySample MergeProtectedCpu(TelemetrySample sample, bool collectThermalLimits)
    {
        if (!_protectedSensors.TryGetRecent(out var protectedSample)) return sample;
        if (collectThermalLimits && !sample.CpuThermalHeadroomC.HasValue && protectedSample.CpuThermalHeadroomC.HasValue)
            sample = sample with
            {
                CpuThermalHeadroomC = protectedSample.CpuThermalHeadroomC,
                CpuThermalReadingAt = protectedSample.Timestamp
            };
        return sample with
        {
            CpuTempC = CpuSensorPolicy.PreferValid(sample.CpuTempC, protectedSample.CpuTempC),
            CpuLoadPct = sample.CpuLoadPct ?? protectedSample.CpuLoadPct,
            CpuClockMhz = CpuSensorPolicy.PreferValid(sample.CpuClockMhz, protectedSample.CpuClockMhz),
            CpuPowerW = sample.CpuPowerW ?? protectedSample.CpuPowerW
        };
    }

    private static string? ReadPawnIoVersion()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO");
                var version = key?.GetValue("DisplayVersion")?.ToString();
                if (!string.IsNullOrWhiteSpace(version)) return version;
            }
            catch { }
        }
        return null;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_opened) _computer.Close();
        }
        _protectedSensors.Dispose();
        _nvidiaThermals.Dispose();
    }

    private sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);
        public void VisitHardware(IHardware hardware)
        {
            hardware.Update();
            foreach (var subHardware in hardware.SubHardware)
                subHardware.Accept(this);
        }
        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}
