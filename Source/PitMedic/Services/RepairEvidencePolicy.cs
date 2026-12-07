using System.Text.RegularExpressions;

namespace PitMedic.Services;

public static class RepairEvidencePolicy
{
    // Evaluate the original message. A formatted live incident adds the words "error"
    // and the detected category even when neither appears in the original log line.
    public static string OriginalMessage(string line)
    {
        var signature = line.LastIndexOf(" [PitMedic diagnostic signature: ", StringComparison.Ordinal);
        var separator = line.IndexOf(" — ", StringComparison.Ordinal);
        return line.StartsWith("Live ", StringComparison.Ordinal) && separator >= 0 && signature > separator
            ? line[(separator + 3)..signature] : line;
    }

    public static string? AccControlFailure(string line)
    {
        var text = OriginalMessage(line).ToLowerInvariant();
        if (Regex.IsMatch(text, @"\b(?:no errors?|without errors?|error count\s*[:=]\s*0)\b")) return null;
        if (!Regex.IsMatch(text, @"\b(?:failed|failure|error|crash(?:ed)?|corrupt(?:ed)?|invalid|unreadable|cannot|unable)\b"))
            return null;
        if (text.Contains("trueforce") || text.Contains("manufacturerextras") || text.Contains("manufacturer extras"))
            return "acc-trueforce";
        if (text.Contains("controls.json") && Regex.IsMatch(text, @"\b(?:parse|parsing|read|open|load|corrupt(?:ed)?|invalid|unreadable)\b"))
            return "acc-controls";
        return null;
    }

    public static string AccConfigRoot(string documentsRoot)
    {
        var roots = new[] { "Config", "cfg" }.Select(dir => Path.Combine(documentsRoot, dir))
            .Where(root => File.Exists(Path.Combine(root, "controls.json"))).ToArray();
        return roots.Length == 1 ? roots[0] : throw new InvalidDataException("One active ACC controls.json must be identifiable. No file was changed.");
    }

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
