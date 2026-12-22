using System.Text.RegularExpressions;
using PitMedic.Models;

namespace PitMedic.Services;

internal static class IRacingSingleContentPolicy
{
    public const string CarId = "iracing-single-car-reacquire";
    public const string TrackId = "iracing-single-track-reacquire";
    public const string RestoreId = "iracing-restore-single-content";
    private const string Archive = "PitMedic Content Backups";
    private static readonly Regex Error = new(@"\bloading\s+error\s*[:#-]?\s*(?:(?<code>[0-9]+)\b(?!\.\d)|\(\s*(?<code>[0-9]+)\s*\)(?!\w))", RegexOptions.IgnoreCase);
    private static readonly Regex Rejected = new(@"\b(?:no|without|not|ignore[ds]?|resolved|fixed|previous|old|historical)\b.{0,30}\bloading\s+error|\bloading\s+error\b.*\b(?:resolved|cleared|fixed|ignored|did not occur|false)\b|[\\/]\s*loading\s+error\b", RegexOptions.IgnoreCase);

    // Null means unrelated evidence. Empty means ambiguous, unsupported or negated.
    internal static string? Code(IEnumerable<string> evidence)
    {
        string? code = null;
        foreach (var raw in evidence)
        {
            var line = RepairEvidencePolicy.OriginalMessage(raw);
            if (!Regex.IsMatch(line, @"\bloading\s+error\b", RegexOptions.IgnoreCase)) continue;
            if (line.Length > 512 || Rejected.IsMatch(line) || Regex.IsMatch(line,
                @"\bloading\s+error\s*[:#-]?\s*\(?\d+\)?(?:[\\/]|[.][A-Za-z]|\s*(?:and|or|,|/)\s*\d+\b)", RegexOptions.IgnoreCase)) return "";
            var matches = Error.Matches(line);
            if (matches.Count != Regex.Matches(line, @"\bloading\s+error\b", RegexOptions.IgnoreCase).Count) return "";
            foreach (Match m in matches)
            {
                var next = m.Groups["code"].Value;
                if (code is not null && next != code) return "";
                code = next;
            }
        }
        return code;
    }

    private static readonly Regex Folder = new(@"(?<![\w.-])(?<kind>cars|tracks)[\\/](?<name>[a-z0-9][a-z0-9_-]*)(?=[\\/\s'""\]\)]|$)", RegexOptions.IgnoreCase);

    public static bool IsStagedError(string line) => Code([line]) is "22" or "61" or "62" or "72";

    // Keep a generic header from hiding a later line that identifies the item.
    // Repeated timestamps and other text should not generate fresh alerts.
    public static string EvidenceKey(string line) => string.Join(",", Error.Matches(line)
        .Select(m => m.Groups["code"].Value).Distinct().Order()) + "|" + string.Join(",", Folder.Matches(line)
        .Select(m => m.Groups["kind"].Value + "/" + m.Groups["name"].Value).Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase));

    public static string BoundedEvidence(string line) => line.Length <= 240 ? line :
        string.Join(" / ", Error.Matches(line).Select(m => "Loading Error " + m.Groups["code"].Value).Distinct().Take(2));

    public static RepairPlan? Create(IEnumerable<string> evidence, bool verifiedDirect)
    {
        var lines = evidence.Select(RepairEvidencePolicy.OriginalMessage).ToArray();
        if (!verifiedDirect || Code(lines) is not ("22" or "61" or "62" or "72")) return null;
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var codes = new HashSet<string>();
        foreach (var line in lines)
        {
            var errors = Error.Matches(line);
            foreach (Match match in errors) codes.Add(match.Groups["code"].Value);
            if (errors.Count == 0) continue;
            if (line.Length > 512 || line.Contains("..", StringComparison.Ordinal) || line.Contains('…')
                || Regex.IsMatch(line, @"\b(?:successfully|succeeded|loaded successfully)\b", RegexOptions.IgnoreCase)) return null;
            var kind = errors[0].Groups["code"].Value == "22" ? "cars" : "tracks";
            foreach (Match match in Folder.Matches(line))
            {
                if (!kind.Equals(match.Groups["kind"].Value, StringComparison.OrdinalIgnoreCase)) return null;
                targets.Add(kind + "/" + match.Groups["name"].Value);
            }
        }
        if (codes.Count != 1 || codes.Single() is not ("22" or "61" or "62" or "72") || targets.Count != 1) return null;
        var target = targets.Single();
        return new RepairPlan
        {
            Id = target.StartsWith("cars/") ? CarId : TrackId, Game = "iRacing",
            Title = "Reacquire " + target, EstimatedMinutes = 10, RequiresApproval = true, Safety = RepairSafety.Significant,
            Summary = (codes.Single() == "62" ? "Only continue if signing in again and restarting did not fix Error 62. " : "") + $"Preserve {target} and start the direct iRacing updater. Other cars, tracks and shared indexes stay in place. Wait for downloads and retry the same session. Restore is available in Repair Tools.",
            Steps = new[] { "Confirm iRacing and updates are closed", "Preserve " + target, "Start the updater and retest" },
            AffectedContentRelativePaths = new[] { target },
            References = RepairKnowledgeBase.ReferencesForPlan(target.StartsWith("cars/") ? CarId : TrackId)
        };
    }

    public static RepairPlan RestorePlan() => new()
    {
        Id = RestoreId, Game = "iRacing", Title = "Restore the last single-car or track backup",
        EstimatedMinutes = 2, RequiresApproval = true, Safety = RepairSafety.Significant,
        Summary = "Put back the most recent original car or track isolated by this repair. Preserve any replacement download separately first. Close iRacing and its updater.",
        Steps = new[] { "Locate the last pending single-item backup", "Preserve any replacement", "Restore the original folder" }
    };

    // A same-volume rename preserves the complete item without a partial copy. Only
    // fixed archive paths are used. An unfinished handoff stays discoverable by Restore.
    public static string Reacquire(string root, string relative, Action startUpdater, CancellationToken token)
    {
        var target = IRacingLoadingError77Policy.ValidateTarget(root, relative);
        var archive = ScopedConfigurationRepair.CheckPath(root, Archive);
        Directory.CreateDirectory(archive);
        using var gate = OpenLock(archive);
        token.ThrowIfCancellationRequested();
        if (Generations(archive).Any(folder => Directory.Exists(ScopedConfigurationRepair.CheckPath(folder, relative))))
            throw new InvalidOperationException("An original backup already exists for this item. Let downloads finish and retry the same session. If the exact error returns, review the linked iRacing escalation or use Restore in Repair Tools.");
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff", System.Globalization.CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N");
        var backup = ScopedConfigurationRepair.CheckPath(archive, Path.Combine(stamp, relative));
        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
        Directory.Move(target, backup);
        try { token.ThrowIfCancellationRequested(); startUpdater(); }
        catch
        {
            if (!Directory.Exists(target) && !File.Exists(target)) Directory.Move(backup, target);
            throw;
        }
        return $"The original {relative} is preserved in '{backup}'. The updater started. Wait for downloads and retest the same session.";
    }

    public static string Restore(string root, CancellationToken token)
    {
        var archive = ScopedConfigurationRepair.CheckPath(root, Archive);
        if (!Directory.Exists(archive)) throw new DirectoryNotFoundException("No single-item content backup exists.");
        using var gate = OpenLock(archive);
        foreach (var folder in Generations(archive))
        {
            var candidates = new List<string>();
            foreach (var kind in new[] { "cars", "tracks" })
            {
                var group = ScopedConfigurationRepair.CheckPath(folder, kind);
                if (Directory.Exists(group)) candidates.AddRange(Directory.EnumerateDirectories(group).Take(2)
                    .Select(path => kind + "/" + Path.GetFileName(path)));
            }
            if (candidates.Count == 0) continue;
            if (candidates.Count != 1) throw new InvalidDataException("The backup is ambiguous. No files were changed.");
            var relative = candidates[0];
            var original = IRacingLoadingError77Policy.ValidateTarget(folder, relative);
            var active = ScopedConfigurationRepair.CheckPath(root, relative);
            var replacement = ScopedConfigurationRepair.CheckPath(folder, "replacement");
            token.ThrowIfCancellationRequested();
            var hasActive = Directory.Exists(active);
            if (hasActive)
            {
                IRacingLoadingError77Policy.ValidateTarget(root, relative);
                if (Directory.Exists(replacement)) throw new IOException("A replacement copy is already preserved. No files were changed.");
                Directory.Move(active, replacement);
            }
            try { Directory.Move(original, active); }
            catch
            {
                if (hasActive && !Directory.Exists(active)) Directory.Move(replacement, active);
                throw;
            }
            return $"Restored {relative}." + (hasActive ? $" The replacement is preserved in '{replacement}'." : "");
        }
        throw new FileNotFoundException("No pending single-item backup was found.");
    }

    private static IEnumerable<string> Generations(string archive) => Directory.EnumerateDirectories(archive)
        .Where(folder => Regex.IsMatch(Path.GetFileName(folder), @"\A[0-9]{21}-[a-f0-9]{32}\z"))
        .OrderByDescending(Path.GetFileName, StringComparer.Ordinal);

    private static FileStream OpenLock(string archive) => new(ScopedConfigurationRepair.CheckPath(archive, "repair.lock"),
        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
}
