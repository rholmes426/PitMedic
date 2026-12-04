using System.Text.Json;

namespace PitMedic.Services;

/// <summary>Edits only immediate numeric switches in top-level simulator DLL entries.</summary>
public static class PluginConfigurationPolicy
{
    public static byte[] DisableEnabled(byte[] original)
    {
        var bom = original.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ? 3 : 0;
        using var document = JsonDocument.Parse(original.AsMemory(bom));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Plugin configuration must be a JSON object.");
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var selected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in document.RootElement.EnumerateObject())
        {
            if (!roots.Add(entry.Name)) throw new InvalidDataException("Duplicate plugin entries are ambiguous.");
            if (!entry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
            if (entry.Name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || entry.Name.Contains("..", StringComparison.Ordinal)
                || entry.Value.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("A plugin entry has an unsupported name or layout.");
            var switches = entry.Value.EnumerateObject().Where(p => p.Name.Trim().Equals("Enabled", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (switches.Length == 0) continue;
            if (switches.Length != 1 || switches[0].Name is not (" Enabled" or "Enabled")
                || switches[0].Value.ValueKind != JsonValueKind.Number || !switches[0].Value.TryGetInt32(out var value) || value is not (0 or 1))
                throw new InvalidDataException("A plugin enable switch is duplicated or unsupported. Nothing was changed.");
            if (value == 1) selected.Add(entry.Name);
        }
        var next = original.ToArray();
        var reader = new Utf8JsonReader(original.AsSpan(bom));
        string? plugin = null;
        var enabled = false;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1)
                plugin = reader.GetString();
            if (reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 2)
                enabled = selected.Contains(plugin ?? "") && reader.GetString() is " Enabled" or "Enabled";
            else if (reader.CurrentDepth == 2 && enabled && reader.TokenType == JsonTokenType.Number)
            {
                // Require the documented literal integer; preserve every other byte.
                if (!reader.ValueSpan.SequenceEqual("1"u8)) throw new InvalidDataException("Unsupported plugin switch representation.");
                next[checked((int)reader.TokenStartIndex) + bom] = (byte)'0';
                enabled = false;
            }
        }
        return next;
    }
}
