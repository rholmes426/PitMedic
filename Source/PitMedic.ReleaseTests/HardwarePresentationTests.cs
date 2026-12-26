using System.Globalization;
using PitMedic.Services;

internal static class HardwarePresentationTests
{
    public static void Run()
    {
        Check(HardwarePresentation.Megabytes(128, false) == 128, "Low VRAM in MB must stay in MB.");
        Check(HardwarePresentation.Megabytes(8, true) == 8192, "GB sensors convert to MB.");
        Check(HardwarePresentation.Megabytes(0, false) == 0, "Zero use is a real reading.");
        Check(HardwarePresentation.Megabytes(float.NaN, true) is null &&
              HardwarePresentation.Megabytes(-1, false) is null, "Invalid capacity is unavailable.");
        Check(HardwarePresentation.MemoryTotal(16384, 16384) == 32768, "Two physical memory counters form capacity.");
        Check(HardwarePresentation.MemoryTotal(8192, null) is null, "Missing available memory does not invent capacity.");
        Check(HardwarePresentation.MemoryPercent(0, 8192) == 0 &&
              HardwarePresentation.MemoryPercent(6144, 8192) == 75, "Usage reflects measured capacity.");
        Check(HardwarePresentation.MemoryPercent(8193, 8192) is null &&
              HardwarePresentation.MemoryPercent(500, 0) is null &&
              HardwarePresentation.MemoryPercent(null, 8192) is null, "Inconsistent capacity or missing sensors are unavailable.");
        Check(HardwarePresentation.Percent(float.PositiveInfinity) is null &&
              HardwarePresentation.Percent(101) is null &&
              HardwarePresentation.Percent(0) == 0 && HardwarePresentation.Percent(100) == 100, "Do not clamp bogus loads to healthy values.");
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Check(HardwarePresentation.MemoryDetail(6144, 8192) == "6.0 / 8.0 GB used", "Readable used and total.");
            Check(HardwarePresentation.MemoryDetail(6144, null) == "6.0 GB used", "Show known used amount without guessing.");
            Check(HardwarePresentation.MemoryDetail(null, 8192) == "8.0 GB capacity", "Show known capacity without guessing.");
            Check(HardwarePresentation.MemoryDetail(null, null) == "Capacity unavailable", "Missing counters stay honest.");
            Check(HardwarePresentation.TemperatureDetail(70, false) == "Temp 70°C" &&
                  HardwarePresentation.TemperatureDetail(70, true) == "Temp 158°F" &&
                  HardwarePresentation.TemperatureDetail(null, false) == "Temperature unavailable", "Temperature units and missing reading.");
        }
        finally { CultureInfo.CurrentCulture = culture; }
        Console.WriteLine("Hardware presentation and capacity tests passed.");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
}
