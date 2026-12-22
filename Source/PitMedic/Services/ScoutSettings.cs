using System.Text.RegularExpressions;
using PitMedic.Models;

namespace PitMedic.Services;

internal static class ScoutSettings
{
    internal const string Dx11 = "lmu-reset-dx11-config";
    internal const string Overlay = "iracing-racelab-overlay";
    internal const string Boot = "iracing-ipv6-service-start";
    internal const string Farm = "iracing-ipv6-farm-routing";
    private static readonly Dictionary<string,string> Farms = new()
    {
        ["apne1"]="Tokyo", ["apse2"]="Sydney", ["euc1"]="Frankfurt",
        ["sae1"]="São Paulo", ["use2"]="US East", ["usw1"]="US West"
    };

    internal static IEnumerable<ConfigurationRepairOption> Options()
    {
        yield return new(Dx11, GameKind.LeMansUltimate, "LMU fails to read its graphics configuration",
            "Preserve only UserData/config_dx11.ini and let LMU regenerate it. Check display preferences after restarting. Restore is available.", ["config_dx11.ini"]);
        yield return new(Overlay, GameKind.IRacing, "Racelab overlay hidden while driving",
            "Confirm Racelab is running with the overlay enabled on a single monitor. Verify the Monitor profile uses fullScreen and border for these options. Set both to 0 for borderless windowed mode. Focus and frame pacing may change. Restart to retest. Exclude VR and triples.", ["rendererDX11Monitor.ini"]);
        yield return new(Boot, GameKind.IRacing, "IPv6 works only after restarting the iRacing service",
            "Confirm IPv6 works in Windows and restarting the service fixes the switch after boot. Direct installations only. Set dependOnLanManWorkstation=1 in the installation core.ini. This may delay startup for all users. Reboot manually to test or after Restore.", ["core.ini"]);
        foreach (var (code, name) in Farms)
            yield return new(Farm + "-" + code, GameKind.IRacing, "Test IPv4 for " + name + " (" + code + ")",
                "Confirm iRacing IPv6 is enabled and repeated comparisons on " + name + " favor IPv4. Add only " + code + " to excludeIPv6OnFarms in app.ini. Retest that farm and an unaffected farm. Restore if it gets worse.", ["app.ini"]);
    }

    internal static byte[] Borderless(byte[] bytes)
    {
        var next = ScopedConfigurationRepair.SetExistingBoolean(bytes, "Display", "fullScreen", "0");
        return ScopedConfigurationRepair.SetExistingBoolean(next, "Display", "border", "0");
    }

    internal static byte[] Edit(byte[] bytes, string? farm = null)
    {
        var boot = farm is null;
        if (!boot && !Farms.ContainsKey(farm!)) throw new InvalidDataException("Unsupported server farm.");
        var (encoding, bom) = ScopedConfigurationRepair.EncodingFor(bytes);
        var text = encoding.GetString(bytes, bom, bytes.Length - bom);
        if (text.Contains('\0') || Regex.IsMatch(text, @"\r(?!\n)")) throw new InvalidDataException("Unsupported INI format.");
        var eol = text.Contains("\r\n") ? "\r\n" : "\n";
        var section = boot ? "iRacingService" : "Misc";
        var key = boot ? "dependOnLanManWorkstation" : "excludeIPv6OnFarms";
        var sections = Regex.Matches(text, @"(?im)^[ \t]*\[[ \t]*" + section + @"[ \t]*\][ \t]*(?:[;#][^\r\n]*)?\r?$");
        var keys = Regex.Matches(text, @"(?im)^[ \t]*" + key + @"\b");
        if (sections.Count > 1 || keys.Count > 1 || sections.Count == 0 && (!boot || keys.Count > 0))
            throw new InvalidDataException("Missing or ambiguous INI section or key.");
        if (sections.Count == 0)
            text += (text.Length == 0 || text.EndsWith('\n') ? "" : eol) + "[" + section + "]" + eol + key + "=1" + eol;
        else
        {
            var start = sections[0].Index + sections[0].Length;
            var following = Regex.Match(text[start..], @"(?m)^[ \t]*\[");
            var end = following.Success ? start + following.Index : text.Length;
            if (keys.Count == 0)
                text = text.Insert(end, (text[..end].EndsWith('\n') ? "" : eol) + key + "=" + (farm ?? "1") + eol);
            else if (boot)
                return ScopedConfigurationRepair.SetExistingBoolean(bytes, section, key, "1");
            else
            {
                var match = Regex.Match(text[start..end], @"(?im)^[ \t]*excludeIPv6OnFarms[ \t]*=[ \t]*(?<value>[^;#\r\n]*)");
                if (!match.Success) throw new InvalidDataException("Unexpected farm setting.");
                var group = match.Groups["value"];
                var previous = group.Value.TrimEnd();
                string[] codes = previous.Length == 0 ? [] : previous.Split(',', StringSplitOptions.TrimEntries);
                if (codes.Any(c => !Farms.ContainsKey(c)) || codes.Distinct().Count() != codes.Length)
                    throw new InvalidDataException("Unsupported or duplicate farm code.");
                if (codes.Contains(farm)) return bytes;
                text = text.Insert(start + group.Index + previous.Length, (codes.Length > 0 ? "," : "") + farm);
            }
        }
        return bytes[..bom].Concat(encoding.GetBytes(text)).ToArray();
    }
}
