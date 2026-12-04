using System.Text.RegularExpressions;

namespace PitMedic.Services;

public static class RepairEvidencePolicy
{
    public static bool RaceRoomLocalCacheFailure(string line)
    {
        var text = line.ToLowerInvariant();
        if (IsServiceUnavailable(text)) return false;
        return (text.Contains("browserdata") || text.Contains("cef") && text.Contains("cache"))
            && new[] { "corrupt", "failed to open", "cannot open", "unable to open", "access denied", "write failed", "read failed", "invalid cache", "parse error" }.Any(text.Contains);
    }

    public static bool IsServiceUnavailable(string line) => Regex.IsMatch(line,
        @"\b(?:http(?:/\d(?:\.\d)?)?\s*[:=-]?\s*503|status\s*[:=-]?\s*503|503\s+service unavailable)\b", RegexOptions.IgnoreCase);

    public static string? RendererRepair(IEnumerable<string> evidence)
    {
        // Only a named file on a failing line identifies a mode. A list of files does not.
        var matches = evidence.Where(line => Regex.IsMatch(line, @"\b(error|failed|failure|corrupt|invalid|cannot|unable)\b", RegexOptions.IgnoreCase))
            .SelectMany(line => Regex.Matches(line, @"\brendererDX11(?<mode>Monitor|OpenXR|OpenVR|Oculus)\.ini\b", RegexOptions.IgnoreCase)
                .Select(match => "iracing-renderer-" + match.Groups["mode"].Value.ToLowerInvariant()))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }
}
