namespace PitMedic.Services;

// Presentation helpers are independent of polling and work with unavailable/disabled sensors.
internal static class HardwarePresentation
{
    internal static float? Percent(float? value) =>
        value is float number && float.IsFinite(number) && number is >= 0 and <= 100 ? number : null;

    internal static float? Megabytes(float? raw, bool gigabytes)
    {
        if (raw is not float number || !float.IsFinite(number) || number < 0) return null;
        var mb = gigabytes ? number * 1024f : number;
        return float.IsFinite(mb) ? mb : null;
    }

    internal static float? MemoryTotal(float? used, float? available)
    {
        if (Megabytes(used, false) is not float u || Megabytes(available, false) is not float a) return null;
        var total = u + a;
        return float.IsFinite(total) && total > 0 ? total : null;
    }

    internal static float? MemoryPercent(float? used, float? total)
    {
        if (Megabytes(used, false) is not float u || Megabytes(total, false) is not float t || t <= 0 || u > t)
            return null;
        return Percent(u / t * 100f);
    }

    internal static string MemoryDetail(float? used, float? total)
    {
        var u = Megabytes(used, false);
        var t = Megabytes(total, false);
        if (u.HasValue && t is > 0 && u.Value > t.Value) return "Capacity reading unavailable";
        if (u.HasValue && t is > 0) return $"{u.Value / 1024f:0.0} / {t.Value / 1024f:0.0} GB used";
        if (u.HasValue) return $"{u.Value / 1024f:0.0} GB used";
        if (t is > 0) return $"{t.Value / 1024f:0.0} GB capacity";
        return "Capacity unavailable";
    }

    internal static string TemperatureDetail(float? celsius, bool fahrenheit)
    {
        if (celsius is not float raw || !float.IsFinite(raw)) return "Temperature unavailable";
        var value = fahrenheit ? raw * 1.8f + 32 : raw;
        return float.IsFinite(value) ? $"Temp {value:0}°{(fahrenheit ? "F" : "C")}" : "Temperature unavailable";
    }
}
