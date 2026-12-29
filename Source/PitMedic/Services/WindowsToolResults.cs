using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PitMedic.Models;
using static PitMedic.Services.WindowsRepairPolicy;

namespace PitMedic.Services;

internal sealed record ProcessCaptureResult(int ExitCode, string StandardOutput, string StandardError)
{
    public bool Ok => ExitCode == 0 && string.IsNullOrWhiteSpace(StandardError);
    public string Code => $"0x{unchecked((uint)ExitCode):X8}";
}

internal static class WindowsToolResults
{
    public const string IRacingIntegrity = "iracing-windows-integrity";
    private const string CheckAgain = "Open Home → Windows repair tools and run Check Windows system files again.";
    private const string Review = "Expand Windows output in Findings to see what Windows reported.";
    private const int MaxLogBytes = 512 * 1024;

    public static bool Supports(string? id) => id is IntegrityCheckId or IntegrityRepairId or IRacingIntegrity
        or AudioServiceId or DnsCacheId or ClockSyncId;

    // Only interpret the final statements from the correct tool. Exit code zero alone is not a clean scan.
    public static WindowsToolResult Describe(string id, ProcessCaptureResult first, ProcessCaptureResult? second = null)
    {
        var scan = id == IntegrityCheckId;
        var names = Names(id);
        var a = Clean(first);
        var b = second is null ? null : Clean(second);
        var output = Format(names.First, a);
        if (names.Second != null) output += "\n\n" + Format(names.Second, b);

        WindowsToolResult Result(bool ok, string label, string headline, string summary, string next) =>
            new(ok, label, headline, summary, next, output);

        if (id == DnsCacheId)
            return a.Ok
                ? Result(true, "Cache cleared", "DNS cache cleared", "Windows cleared the local name cache.", "Retry the website or connection that failed.")
                : Result(false, "Needs attention", "DNS cache refresh failed", Error(a), "Check the Windows message below before retrying the refresh.");

        if (id == AudioServiceId)
        {
            string Service(string key, string label)
            {
                var before = Field(a, key + " before");
                var after = Field(a, key + " after");
                if (after == "Running")
                    return label + (before == "Stopped" ? " started." : before == "Running" ? " was already running." : " is running.");
                return label + (before == "" ? " was not verified." : $" was {before}. Its final state is unknown.");
            }
            var ok = a.Ok && Field(a, "AudioEndpointBuilder after") == "Running" && Field(a, "Audiosrv after") == "Running";
            var message = Service("AudioEndpointBuilder", "Audio Endpoint Builder") + "\n" + Service("Audiosrv", "Windows Audio");
            return ok
                ? Result(true, "Services running", "Both audio services are running", message, "Play audio again. If you still hear nothing, check the output device and volume mixer.")
                : Result(false, "Needs attention", "Audio services need attention", message + (a.Ok ? "" : "\n" + Error(a)),
                    "Check the two services in Windows Services. PitMedic leaves disabled services unchanged.");
        }

        if (id == ClockSyncId)
        {
            var summary = a.Ok ? "Windows accepted the sync request." : "Time sync failed. " + Error(a);
            if (b?.Ok != true)
                summary += "\nClock status unavailable. " + Error(b);
            else
            {
                var last = Field(b, "Last Successful Sync Time");
                var source = Field(b, "Source");
                if (last != "") summary += "\nLast successful sync at " + last + ".";
                if (source != "") summary += " Time source: " + source + ".";
                if (last == "" && source == "") summary += "\n" + Excerpt(b.StandardOutput);
            }
            return a.Ok && b?.Ok == true
                ? Result(true, "Sync requested", "Clock sync requested", summary, "Check the clock and retry the affected app.")
                : Result(false, "Needs attention", "Clock sync needs attention", summary, "Check your connection and Windows Time service before trying again.");
        }

        var dism = a.StandardOutput;
        var sfc = b?.StandardOutput ?? "";
        bool Dism(string text) => dism.Contains(text, StringComparison.OrdinalIgnoreCase);
        bool Sfc(string text) => sfc.Contains(text, StringComparison.OrdinalIgnoreCase);
        var sourceMissing = a.Code == "0x800F081F" || Dism("0x800f081f")
            || a.StandardError.Contains("0x800f081f", StringComparison.OrdinalIgnoreCase);
        var beyondRepair = Dism("component store cannot be repaired") || Dism("component store is not repairable")
            || Dism("component store is non-repairable");
        var repairable = Dism("component store is repairable") || Dism("component store can be repaired");
        var corrupt = Sfc("found integrity violations") || Sfc("found corrupt files") || Sfc("found corrupted files");
        var remaining = Sfc("unable to fix") || Sfc("unable to repair") || Sfc("could not repair");
        var blocked = Sfc("could not perform the requested operation") || Sfc("could not start the repair service");
        var repaired = !scan && b?.Ok == true && !remaining && !blocked && Sfc("successfully repaired");
        var restart = a.ExitCode == 3010 || b?.ExitCode == 3010 || Sfc("system repair pending")
            || Sfc("requires reboot") || Sfc("after the next reboot") || Line(dism, "A restart is required.");
        var storeOk = a.Ok && !beyondRepair && !repairable && !sourceMissing && !Dism("Error:")
            && (Line(dism, "No component store corruption detected.") || (!scan && Line(dism, "The restore operation completed successfully.")));
        var filesOk = b?.Ok == true && !blocked && !remaining && !corrupt
            && Line(sfc, "Windows Resource Protection did not find any integrity violations.");
        var store = sourceMissing ? "repair source missing (0x800F081F)."
            : beyondRepair ? "Windows cannot repair the component store."
            : repairable ? "repairable corruption found."
            : !a.Ok ? Error(a)
            : storeOk ? scan ? "no corruption found." : "restore completed."
            : "result unclear. " + Excerpt(dism);
        var files = b == null ? "no result available."
            : blocked ? "Windows could not complete the check."
            : remaining ? "some damaged files could not be repaired."
            : repaired ? "damaged files repaired."
            : corrupt ? "integrity violations found."
            : !b.Ok ? Error(b)
            : filesOk ? "no integrity violations found."
            : "result unclear. " + Excerpt(sfc);
        var details = $"Component store (DISM) — {store}\nProtected files (SFC) — {files}";
        if (beyondRepair)
            return Result(false, "Needs attention", "Windows cannot repair the component store", details, "Back up your files and contact Windows support about recovery options.");
        if (sourceMissing)
            return Result(false, "Needs attention", "Windows needs repair files", details, "Check Windows Update for a repair source or use matching Windows installation media.");
        if (restart)
            return Result(false, "Restart needed", "Windows needs a restart", details, "Save your work and restart Windows. " + CheckAgain);
        if (repairable || remaining || (corrupt && !repaired))
            return Result(false, "Issues found", scan ? "Windows found integrity issues" : "Integrity issues remain", details,
                scan ? "Open Home → Windows repair tools and review Repair Windows system files. This scan changed nothing."
                     : "Restart Windows and repeat the check. If damage remains, contact Windows support.");
        if (!storeOk || !(filesOk || repaired))
            return Result(false, "Needs review", scan ? "Windows check inconclusive" : "Windows repair unconfirmed", details,
                blocked || !a.Ok || b?.Ok != true ? "Restart Windows and retry the check. " + Review : Review);
        return scan
            ? Result(true, "No issues found", "No Windows integrity issues found", details, "No system file repair is needed. This scan made no changes.")
            : Result(true, "Retest needed", repaired ? "Windows repaired damaged files" : "Windows servicing completed", details,
                repaired ? "Restart Windows, then retry the original activity." : "Retry the original activity to check whether it works.");
    }

    private static bool Line(string text, string expected) => text.Split('\n').Any(s =>
        s.Trim().TrimEnd('.').Equals(expected.TrimEnd('.'), StringComparison.OrdinalIgnoreCase));

    private static string Field(ProcessCaptureResult run, string name) =>
        run.StandardOutput.Split('\n').FirstOrDefault(s => s.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))
            ?[(name.Length + 1)..].Trim() ?? "";

    private static string Error(ProcessCaptureResult? run)
    {
        if (run == null) return "No response was recorded.";
        var reason = Excerpt(run.StandardError.Length > 0 ? run.StandardError : run.StandardOutput);
        return run.ExitCode == 0 ? reason : $"Windows returned {run.Code}. {reason}";
    }

    private static string Excerpt(string text)
    {
        var line = text.Split('\n').FirstOrDefault(s => s.StartsWith("Error", StringComparison.OrdinalIgnoreCase))
            ?? text.Split('\n').LastOrDefault(s => !s.StartsWith("Details are included", StringComparison.OrdinalIgnoreCase)
                && !s.StartsWith("The DISM log file", StringComparison.OrdinalIgnoreCase)) ?? "";
        return line.Length > 180 ? line[..179] + "…" : line;
    }

    private static ProcessCaptureResult Clean(ProcessCaptureResult run) =>
        new(run.ExitCode, Compact(run.StandardOutput), Compact(run.StandardError));

    private static string Compact(string text)
    {
        // Older SFC captures contain interleaved NULs and hundreds of carriage-return progress lines.
        var lines = text.Replace("\0", "").Replace("\uFEFF", "").Split(['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !(s.Contains('%') && (s.StartsWith('[') || s.StartsWith("Verification ", StringComparison.OrdinalIgnoreCase)))
                && s is not "(no output)" and not "(no error output)");
        var result = string.Join("\n", lines);
        return result.Length <= 4096 ? result : result[..1900] + "\n…\n" + result[^2100..];
    }

    private static string Format(string name, ProcessCaptureResult? run) => run == null ? name + " — no response"
        : $"{name}  ·  Exit {run.ExitCode} ({run.Code})\n{run.StandardOutput}\n{run.StandardError}".TrimEnd();

    private static (string First, string? Second, string File) Names(string id) => id switch
    {
        IntegrityCheckId => ("DISM /ScanHealth", "SFC /verifyonly", "windows-integrity-results.txt"),
        IntegrityRepairId or IRacingIntegrity => ("DISM /RestoreHealth", "SFC /scannow", "windows-integrity-results.txt"),
        ClockSyncId => ("w32tm /resync", "w32tm /query /status", "windows-time-results.txt"),
        DnsCacheId => ("ipconfig /flushdns", null, "windows-dns-results.txt"),
        AudioServiceId => ("Windows audio services", null, "windows-audio-results.txt"),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    // New records carry a bounded, self-contained result. Older records only point to the helper backup.
    public static WindowsToolResult? Read(string? id, JsonElement state)
    {
        if (id == null || !Supports(id) || !state.TryGetProperty("IsComplete", out var completed)
            || completed.ValueKind != JsonValueKind.True) return null;
        if (state.TryGetProperty("WindowsResult", out var stored) && stored.ValueKind == JsonValueKind.Object)
            return stored.Deserialize<WindowsToolResult>();
        if (state.TryGetProperty("Stage", out var stage) && stage.GetString()?.Contains("cancel", StringComparison.OrdinalIgnoreCase) == true)
            return null;
        if (state.TryGetProperty("BackupFolder", out var saved) && saved.ValueKind == JsonValueKind.String
            && LoadLegacy(id, saved.GetString()!) is { } report) return report;
        if ((state.TryGetProperty("Success", out var success) && success.ValueKind == JsonValueKind.True)
            || (state.TryGetProperty("Message", out var message) && message.GetString() is { } text
                && (text.Contains("results.txt", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("saved to the repair log", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("Review the recorded", StringComparison.OrdinalIgnoreCase))))
            return new(false, "Unavailable", "Windows results unavailable", "PitMedic cannot verify the outcome of this earlier run.",
                id is IntegrityCheckId or IntegrityRepairId or IRacingIntegrity ? CheckAgain : "Repeat the action in Home → Windows repair tools.", "");
        return null;
    }

    private static WindowsToolResult? LoadLegacy(string id, string folder)
    {
        try
        {
            var root = Path.Combine(AppPaths.ElevatedRepairs, "Backups");
            if (!IsBackupPath(root, folder, id)) return null;
            var file = Path.Combine(folder, Names(id).File);
            if (new[] { AppPaths.ElevatedRoot, AppPaths.ElevatedRepairs, root, folder, file }
                .Any(path => File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))) return null;
            using var stream = File.OpenRead(file);
            if (stream.Length is 0 or > MaxLogBytes) return null;
            var bytes = new byte[(int)stream.Length];
            stream.ReadExactly(bytes);
            return ParseLegacy(id, Encoding.UTF8.GetString(bytes));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        { return null; }
    }

    internal static bool IsBackupPath(string root, string folder, string id) =>
        Supports(id) && string.Equals(Path.GetDirectoryName(folder), root, StringComparison.OrdinalIgnoreCase)
        && Regex.IsMatch(Path.GetFileName(folder), @"\A[0-9]{8}_[0-9]{6}_[0-9a-fA-F]{32}_" + Regex.Escape(id) + @"\z");

    internal static WindowsToolResult? ParseLegacy(string id, string text)
    {
        var names = Names(id);
        var lines = text.TrimStart('\uFEFF').Replace("\0", "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        ProcessCaptureResult? ReadCommand(string label)
        {
            var prefix = label + " exit code: ";
            var start = Array.FindIndex(lines, l => l.StartsWith(prefix, StringComparison.Ordinal));
            if (start < 0 || !int.TryParse(lines[start][prefix.Length..].Split(' ')[0], out var code)) return null;
            var stop = Array.FindIndex(lines, start + 1, l => l.Contains(" exit code: ", StringComparison.Ordinal));
            if (stop < 0) stop = lines.Length;
            if (start + 1 >= stop || lines[start + 1] != "--- standard output ---") return null;
            var error = Array.IndexOf(lines, "--- standard error ---", start + 2, stop - start - 2);
            if (error < 0) return null;
            return new(code, string.Join('\n', lines[(start + 2)..error]), string.Join('\n', lines[(error + 1)..stop]));
        }
        return ReadCommand(names.First) is { } first
            ? Describe(id, first, names.Second == null ? null : ReadCommand(names.Second)) : null;
    }
}
