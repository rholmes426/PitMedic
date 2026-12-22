using System.Diagnostics;
using PitMedic.Models;

namespace PitMedic.Services;

public sealed class LogCollector
{
    private static readonly string[] StrongCrashTokens =
    {
        "fatal error",
        "onfatalerror",
        "crash submitted",
        "access violation",
        "unhandled exception",
        "dxgi_error_device_removed",
        "dxgi_error_device_hung",
        "device removed",
        "out of memory",
        "gpu hang",
        "error decompressing file",
        "error initializing scene file",
        "cube error loading scene file"
    };

    private static readonly string[] LmuCleanExitTokens =
    {
        "Executing NAV_EXIT",
        "Changing state from Setup to Exit",
        "Entered Game::Exit()",
        "Entered OSMan::Exit()",
        "Still has 0 bytes allocated"
    };

    public CollectedEvidence Collect(GameDefinition game, DateTimeOffset sessionStarted, DateTimeOffset incidentTime, string incidentFolder,
        string? executablePath = null)
    {
        var logsDest = Path.Combine(incidentFolder, "Logs");
        var dumpsDest = Path.Combine(incidentFolder, "Dumps");
        Directory.CreateDirectory(logsDest);
        Directory.CreateDirectory(dumpsDest);

        var sessionCutoff = sessionStarted.AddSeconds(-5);
        var logCutoff = incidentTime.AddMinutes(-15);
        if (sessionCutoff > logCutoff) logCutoff = sessionCutoff;
        var dumpCutoff = incidentTime.AddSeconds(-90);
        if (sessionCutoff > dumpCutoff) dumpCutoff = sessionCutoff;
        var logFiles = 0;
        var dumpFiles = 0;
        var hints = new List<string>();
        var cleanHints = new List<string>();
        var cleanExitDetected = false;
        var affectedContent = new List<string>();
        var repairSignatures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var currentSessionLogs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void RememberSessionLog(FileInfo source, string copied)
        {
            if (source.CreationTimeUtc >= sessionCutoff.UtcDateTime && source.LastWriteTimeUtc <= incidentTime.UtcDateTime.AddSeconds(1))
                currentSessionLogs.Add(copied);
        }

        if (game.Kind == GameKind.IRacing)
        {
            var iracing = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "iRacing");
            logFiles += CopyRecent(iracing, logsDest, logCutoff, f =>
                f.Name.StartsWith("iRacingSim64Dx11", StringComparison.OrdinalIgnoreCase)
                || f.Name.Equals("eos_anticheat_errors.txt", StringComparison.OrdinalIgnoreCase)
                || f.Name.Equals("sim_launch.txt", StringComparison.OrdinalIgnoreCase)
                || f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase), copiedFile: RememberSessionLog);
        }
        else if (game.Kind == GameKind.LeMansUltimate)
        {
            var lmu = SteamLibraryLocator.FindLeMansUltimateRoot();
            if (lmu is not null)
            {
                logFiles += CopyRecent(Path.Combine(lmu, "UserData", "Log"), logsDest, logCutoff,
                    f => f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase)
                      || f.Name.StartsWith("trace_", StringComparison.OrdinalIgnoreCase)
                      || f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase));
                dumpFiles += CopyRecent(Path.Combine(lmu, "UserData"), dumpsDest, dumpCutoff,
                    f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase));
            }
        }
        else if (game.Kind == GameKind.AssettoCorsa)
        {
            logFiles += CopyRecent(Path.Combine(AssettoCorsaPolicy.DocumentsRoot, "logs"), logsDest, logCutoff,
                f => f.Name.Equals("log.txt", StringComparison.OrdinalIgnoreCase)
                    || f.Name.Equals("errors.txt", StringComparison.OrdinalIgnoreCase)
                    || f.Name.Equals("launcher_debug.log", StringComparison.OrdinalIgnoreCase));
        }
        else if (game.Kind == GameKind.AssettoCorsaEvo)
        {
            foreach (var ace in GetAceUserDataRoots())
            {
                logFiles += CopyRecent(ace, logsDest, logCutoff, f =>
                    f.Name.Equals("log.txt", StringComparison.OrdinalIgnoreCase)
                    || f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase));
                dumpFiles += CopyRecent(ace, dumpsDest, dumpCutoff, f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase));
            }
        }
        else if (game.Kind == GameKind.RaceRoom)
        {
            foreach (var raceroom in GetRaceRoomUserRoots())
            {
                logFiles += CopyRecent(Path.Combine(raceroom, "UserData", "Log"), logsDest, logCutoff, f =>
                    f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase)
                    || f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase));
            }
            foreach (var simbin in GetRaceRoomSimBinRoots())
                dumpFiles += CopyRecent(Path.Combine(simbin, "Crash Dumps"), dumpsDest, dumpCutoff, f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase));
        }
        else if (game.Kind == GameKind.AssettoCorsaCompetizione)
        {
            var saved = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AC2", "Saved");
            logFiles += CopyRecent(Path.Combine(saved, "Logs"), logsDest, logCutoff, f => f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase), copiedFile: RememberSessionLog);
            dumpFiles += CopyRecent(Path.Combine(saved, "Crashes"), dumpsDest, dumpCutoff, f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase));
        }
        else if (game.Kind == GameKind.RFactor2)
        {
            var traceFolder = RFactor2TraceFolder(executablePath);
            if (traceFolder is not null)
                logFiles += CopyRecent(traceFolder, logsDest, sessionStarted,
                    f => f.LastWriteTimeUtc <= incidentTime.UtcDateTime.AddSeconds(2)
                        && f.Name.StartsWith("trace", StringComparison.OrdinalIgnoreCase)
                        && f.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase),
                    SearchOption.TopDirectoryOnly);
        }
        else if (game.Kind == GameKind.Automobilista2)
        {
            var ams2 = GetAms2DocumentsRoot();
            // AMS2 does not provide a consistently documented always-on support log. Collect any
            // recent simulator-owned diagnostic text that exists, plus Windows/CrashDumps below.
            logFiles += CopyRecent(ams2, logsDest, logCutoff, f => f.Extension.Equals(".log", StringComparison.OrdinalIgnoreCase), copiedFile: RememberSessionLog);
        }

        var crashDumps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashDumps");
        dumpFiles += CopyRecent(crashDumps, dumpsDest, dumpCutoff,
            f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase)
              && (game.Kind == GameKind.AssettoCorsa ? AssettoCorsaPolicy.IsEngineDumpFile(f.Name)
                  : game.Kind == GameKind.RFactor2 ? IsRFactor2CrashDump(f.Name)
                  : game.ProcessNames.Any(p => f.Name.Contains(p, StringComparison.OrdinalIgnoreCase))));

        if (game.Kind != GameKind.RFactor2)
            dumpFiles += CopyRecent(Path.GetTempPath(), dumpsDest, dumpCutoff,
                f => f.Extension.Equals(".dmp", StringComparison.OrdinalIgnoreCase)
                  && (game.Kind == GameKind.AssettoCorsa ? AssettoCorsaPolicy.IsEngineDumpFile(f.Name)
                      : game.ProcessNames.Any(p => f.Name.Contains(p.Split(' ')[0], StringComparison.OrdinalIgnoreCase))));

        try
        {
            foreach (var file in Directory.EnumerateFiles(logsDest, "*", SearchOption.TopDirectoryOnly))
            {
                string text;
                try { text = ReadTail(file, 1024 * 1024); }
                catch { continue; }

                foreach (var token in StrongCrashTokens)
                {
                    if (text.Contains(token, StringComparison.OrdinalIgnoreCase))
                    {
                        hints.Add($"{Path.GetFileName(file)} contains strong failure marker '{token}'.");
                        break;
                    }
                }

                if (game.Kind == GameKind.LeMansUltimate)
                    foreach (var relative in LmuLogEvidenceParser.ExtractAffectedInstalledContent(text))
                        affectedContent.Add(relative);

                DetectRepairSignatures(game, text, repairSignatures, hints, currentSessionLogs.Contains(file));

                if (game.Kind == GameKind.LeMansUltimate
                    && Path.GetFileName(file).StartsWith("trace", StringComparison.OrdinalIgnoreCase))
                {
                    string tail;
                    try { tail = ReadTail(file, 96 * 1024); }
                    catch { continue; }

                    var fileCleanHints = new List<string>();
                    foreach (var token in LmuCleanExitTokens)
                    {
                        if (tail.Contains(token, StringComparison.OrdinalIgnoreCase))
                            fileCleanHints.Add($"{Path.GetFileName(file)} contains clean shutdown marker '{token}'.");
                    }
                    if (fileCleanHints.Count >= 3)
                    {
                        cleanExitDetected = true;
                        cleanHints.AddRange(fileCleanHints);
                    }
                }
            }
        }
        catch { }

        if (game.Kind == GameKind.LeMansUltimate && hints.Count > 0)
        {
            // Community reports are secondary evidence only. These signatures are intentionally
            // lower priority than official/content-specific signatures and their repairs require
            // explicit approval before PitMedic closes any third-party process.
            if (IsAnyProcessRunning("MSIAfterburner", "RTSS", "RivaTunerStatisticsServer"))
                repairSignatures.Add("lmu-overlay-conflict");
            if (IsAnyProcessRunning("lghub", "lghub_agent", "lghub_updater"))
                repairSignatures.Add("lmu-ghub-conflict");
        }

        var collected = new CollectedEvidence(
            logFiles,
            dumpFiles,
            hints.Distinct().Take(8).ToArray(),
            cleanExitDetected,
            cleanHints.Distinct().Take(6).ToArray(),
            affectedContent.Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToArray(),
            repairSignatures.Take(12).ToArray());
        return ExitLogEvidencePolicy.Normalize(game.Kind, collected) with
        {
            // Context for an independently confirmed failure, never evidence of a crash by itself.
            ConfigurationHints = game.Kind == GameKind.Automobilista2
                ? hints.Where(l => ProfileRecovery.ProfileLine(l) && ProfileRecovery.Failure(l)).Distinct().Take(8).ToArray() : []
        };
    }

    internal static void DetectRepairSignatures(GameDefinition game, string text, ISet<string> signatures, ICollection<string> hints, bool currentSessionFile = true)
    {
        foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (game.Kind == GameKind.IRacing && currentSessionFile && IRacingSingleContentPolicy.IsStagedError(line) && line.Length <= 512 && hints.Count < 8)
                hints.Add(line);
            if (game.Kind == GameKind.AssettoCorsaCompetizione && RepairEvidencePolicy.AccControlFailure(line) is not null)
            {
                if (!currentSessionFile || line.Length > 512) continue;
                if (hints.Count < 8) hints.Add(line);
            }
            if (game.Kind == GameKind.Automobilista2 && (ChampionshipSavePolicy.IsFailure(line) || ProfileRecovery.ProfileLine(line))
                || game.Kind == GameKind.LeMansUltimate && ProfileRecovery.Dx11Failure(line))
            {
                if (!currentSessionFile || line.Length > 512) continue;
                if (hints.Count < 8) hints.Add(line);
            }
            if (game.Kind == GameKind.RaceRoom && hints.Count < 12)
            {
                if (RepairEvidencePolicy.RaceRoomLocalCacheFailure(line)) hints.Add("RaceRoom local cache failure: " + line[..Math.Min(512, line.Length)]);
                else if (RepairEvidencePolicy.IsServiceUnavailable(line))
                {
                    signatures.Add("raceroom-service-unavailable");
                    hints.Add("RaceRoom service unavailable: " + line[..Math.Min(512, line.Length)]);
                }
            }
            DetectRepairSignaturesForLine(game, line, signatures);
        }
    }

    private static void DetectRepairSignaturesForLine(GameDefinition game, string text, ISet<string> signatures)
    {
        foreach (var rawLine in text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries))
            DetectRepairSignatureLine(game, rawLine.Trim().ToLowerInvariant(), signatures);
    }

    private static void DetectRepairSignatureLine(GameDefinition game, string lower, ISet<string> signatures)
    {
        if (lower.Length == 0) return;
        if (game.Kind == GameKind.LeMansUltimate)
        {
            if (lower.Contains("error decompressing file") || lower.Contains("cube error loading scene file")) signatures.Add("lmu-content-corruption");
            if ((lower.Contains("shader") || lower.Contains("dynamic.cache")) && IsFailureText(lower)) signatures.Add("lmu-shader-cache");
            if (ProfileRecovery.Dx11Failure(lower)) signatures.Add("lmu-startup-config");
            if (lower.Contains("custompluginvariables") || (lower.Contains("plugin") && (lower.Contains("crash") || lower.Contains("exception") || lower.Contains("failed")))) signatures.Add("lmu-plugin-conflict");
            if (lower.Contains("failed to allocate a section of memory") || lower.Contains("out of memory")) signatures.Add("lmu-memory-allocation");
            if (lower.Contains("easy anti-cheat") || lower.Contains("easyanticheat") || lower.Contains("eac"))
            {
                if (lower.Contains("error") || lower.Contains("failed") || lower.Contains("not installed")) signatures.Add("lmu-eac");
            }
            if (lower.Contains("0xc000007b") || (lower.Contains("reshade") && IsFailureText(lower))) signatures.Add("lmu-reshade-runtime");
        }
        else if (game.Kind == GameKind.AssettoCorsa)
        {
            var match = AssettoCorsaPolicy.MatchLog(lower);
            if (match is not null) signatures.Add(match.Value.Id);
        }
        else if (game.Kind == GameKind.AssettoCorsaEvo)
        {
            if (lower.Contains("vr.videosettings") && IsFailureText(lower)) signatures.Add("ace-vr-video-settings");
            if (!lower.Contains("vr.videosettings") && (lower.Contains("video.videosettings") || lower.Contains("video") || lower.Contains("graphics")) && IsFailureText(lower))
                signatures.Add("ace-video-settings");
            if ((lower.Contains("file") && (lower.Contains("missing") || lower.Contains("corrupt") || lower.Contains("failed to load")))
                || lower.Contains("content error"))
                signatures.Add("ace-steam-content");
            if (lower.Contains("profile") && (lower.Contains("corrupt") || lower.Contains("failed")))
                signatures.Add("ace-user-profile");
        }
        else if (game.Kind == GameKind.RaceRoom)
        {
            if (RepairEvidencePolicy.RaceRoomLocalCacheFailure(lower))
                signatures.Add("raceroom-browser-cache");
            if ((lower.Contains("shadercache") || lower.Contains("shader")) && IsFailureText(lower))
                signatures.Add("raceroom-shader-cache");
            if ((lower.Contains("graphics_options") || lower.Contains("resolution") || lower.Contains("refresh rate") || lower.Contains("display mode")) && IsFailureText(lower))
                signatures.Add("raceroom-graphics-config");
            if (lower.Contains("userdata") && (lower.Contains("corrupt") || lower.Contains("parse error") || lower.Contains("invalid setting")))
                signatures.Add("raceroom-user-config");
            if (lower.Contains("file") && (lower.Contains("missing") || lower.Contains("corrupt") || lower.Contains("failed to load")))
                signatures.Add("raceroom-steam-content");
        }
        else if (game.Kind == GameKind.AssettoCorsaCompetizione)
        {
            if ((lower.Contains("gameusersettings") || lower.Contains("resolution") || lower.Contains("fullscreen")) && IsFailureText(lower)) signatures.Add("acc-game-user-settings");
            if (IsAccGraphicsFailure(lower)) signatures.Add("acc-engine-config");
            if (RepairEvidencePolicy.AccControlFailure(lower) is { } control) signatures.Add(control);
            if (lower.Contains("ffb") && (lower.Contains("failed") || lower.Contains("invalid") || lower.Contains("error"))) signatures.Add("acc-ffb");
            if (lower.Contains("customs\\controls") && (lower.Contains("crash") || lower.Contains("failed") || lower.Contains("invalid"))) signatures.Add("acc-control-presets");
            if (IsAccContentFailure(lower)) signatures.Add("acc-steam-content");
            if (lower.Contains("config") && (lower.Contains("corrupt") || lower.Contains("parse error"))) signatures.Add("acc-user-profile");
        }
        else if (game.Kind == GameKind.Automobilista2)
        {
            if (lower.Contains("graphicsconfigdx11") && IsFailureText(lower)) signatures.Add("ams2-graphics-config");
            if ((lower.Contains("openvr") || lower.Contains("oculus")) && IsFailureText(lower)) signatures.Add("ams2-vr-config");
            if ((lower.Contains("controllersettings") || lower.Contains("controller config")) && IsFailureText(lower)) signatures.Add("ams2-controller-config");
            if (lower.Contains("ffb_custom_settings") && IsFailureText(lower)) signatures.Add("ams2-ffb-custom");
            if ((lower.Contains("tuningsetups") || lower.Contains("tuning setup")) && IsFailureText(lower)) signatures.Add("ams2-tuning-setups");
            if (ChampionshipSavePolicy.IsFailure(lower)) signatures.Add("ams2-championship-state");
            if (lower.Contains("default.sav") && ProfileRecovery.Failure(lower)) signatures.Add("ams2-default-profile");
            if (!ProfileRecovery.ProfileLine(lower) && (lower.Contains("file") || lower.Contains("package")) && (lower.Contains("missing") || lower.Contains("corrupt") || lower.Contains("failed to load"))) signatures.Add("ams2-steam-content");
            if (lower.Contains("profile") && (lower.Contains("corrupt") || lower.Contains("invalid") || lower.Contains("parse"))) signatures.Add("ams2-user-profile");
        }
    }

    private static bool IsAccGraphicsFailure(string lower) =>
        (lower.Contains("engine.ini") && IsFailureText(lower))
        || lower.Contains("dxgi_error")
        || lower.Contains("d3d device lost")
        || lower.Contains("device being lost")
        || lower.Contains("device removed")
        || lower.Contains("gpu crashed")
        || lower.Contains("rendering thread exception");

    private static bool IsAccContentFailure(string lower)
    {
        if (lower.Contains("logdlssngx") || lower.Contains("nvngx") || lower.Contains("driverstore")
            || lower.Contains("\\windows\\system32")) return false;
        var damaged = lower.Contains("missing") || lower.Contains("corrupt")
            || lower.Contains("failed to load") || lower.Contains("failed to open")
            || lower.Contains("failed to read") || lower.Contains("couldn't find")
            || lower.Contains("cannot find") || lower.Contains("can't find");
        var package = lower.Contains(".pak") || lower.Contains("pak file")
            || lower.Contains("package /game/") || lower.Contains("file for package")
            || lower.Contains("file for asset") || lower.Contains("asset registry");
        return damaged && package;
    }

    private static bool IsFailureText(string lower) => lower.Contains("error")
        || lower.Contains("failed") || lower.Contains("failure") || lower.Contains("invalid")
        || lower.Contains("corrupt") || lower.Contains("fatal") || lower.Contains("missing")
        || lower.Contains("unable") || lower.Contains("cannot") || lower.Contains("can't")
        || lower.Contains("could not") || lower.Contains("couldn't");

    private static bool IsHttp503Failure(string lower) => lower.Contains("http 503")
        || lower.Contains("status 503") || lower.Contains("503 service unavailable");

    private static IReadOnlyList<string> GetAceUserDataRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var path in new[]
        {
            Path.Combine(documents, "ACE"),
            Path.Combine(profile, "Saved Games", "ACE"),
            Path.Combine(profile, "Documents", "ACE")
        })
        {
            if (Directory.Exists(path)) roots.Add(Path.GetFullPath(path));
        }
        return roots.ToArray();
    }

    private static IReadOnlyList<string> GetRaceRoomSimBinRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var path in new[]
        {
            Path.Combine(documents, "My Games", "SimBin"),
            Path.Combine(profile, "Documents", "My Games", "SimBin")
        })
        {
            if (Directory.Exists(path)) roots.Add(Path.GetFullPath(path));
        }
        return roots.ToArray();
    }

    private static IReadOnlyList<string> GetRaceRoomUserRoots()
    {
        var roots = new List<string>();
        foreach (var simbin in GetRaceRoomSimBinRoots())
        {
            foreach (var name in new[] { "RaceRoom Racing Experience", "RaceRoom Racing Experience Install 2", "RaceRoom Racing Experience Install 3" })
            {
                var path = Path.Combine(simbin, name);
                if (Directory.Exists(path)) roots.Add(path);
            }
        }
        return roots.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string GetAms2DocumentsRoot() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Automobilista 2");

    private static bool IsAnyProcessRunning(params string[] names)
    {
        foreach (var name in names)
        {
            Process[] processes;
            try { processes = Process.GetProcessesByName(name); } catch { continue; }
            try { if (processes.Length > 0) return true; }
            finally { foreach (var process in processes) process.Dispose(); }
        }
        return false;
    }

    public static IReadOnlyList<string> FindAffectedContentInIncidentFolder(string incidentFolder)
    {
        var logs = Path.Combine(incidentFolder, "Logs");
        if (!Directory.Exists(logs)) return Array.Empty<string>();
        var found = new List<string>();
        try
        {
            foreach (var file in Directory.EnumerateFiles(logs, "*", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    var text = ReadTail(file, 1024 * 1024);
                    found.AddRange(LmuLogEvidenceParser.ExtractAffectedInstalledContent(text));
                }
                catch { }
            }
        }
        catch { }
        return found.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string ReadTail(string file, int maxBytes)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var length = Math.Min(stream.Length, maxBytes);
        if (stream.Length > length) stream.Seek(-length, SeekOrigin.End);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static bool IsRFactor2CrashDump(string fileName)
        => fileName.Equals("rFactor2.dmp", StringComparison.OrdinalIgnoreCase)
            || fileName.StartsWith("rFactor2.exe.", StringComparison.OrdinalIgnoreCase);

    private static string? RFactor2TraceFolder(string? executablePath)
    {
        if (string.IsNullOrEmpty(executablePath) || !Path.IsPathFullyQualified(executablePath)
            || !Path.GetFileName(executablePath).Equals("rFactor2.exe", StringComparison.OrdinalIgnoreCase))
            return null;

        var bin = Path.GetDirectoryName(executablePath);
        if (bin is null || !Path.GetFileName(bin).Equals("Bin64", StringComparison.OrdinalIgnoreCase))
            return null;

        var root = Path.GetDirectoryName(bin);
        return root is null ? null : Path.Combine(root, "UserData", "Log");
    }

    private static int CopyRecent(string source, string destination, DateTimeOffset cutoff,
        Func<FileInfo, bool> predicate, SearchOption searchOption = SearchOption.AllDirectories, Action<FileInfo, string>? copiedFile = null)
    {
        if (!Directory.Exists(source)) return 0;
        var copied = 0;
        try
        {
            foreach (var path in Directory.EnumerateFiles(source, "*", searchOption))
            {
                FileInfo info;
                try { info = new FileInfo(path); } catch { continue; }
                if (info.LastWriteTimeUtc < cutoff.UtcDateTime || !predicate(info)) continue;
                try
                {
                    var safe = Sanitize(info.Name);
                    var target = Path.Combine(destination, safe);
                    if (File.Exists(target)) target = Path.Combine(destination, $"{Path.GetFileNameWithoutExtension(safe)}_{Guid.NewGuid():N}{info.Extension}");
                    info.CopyTo(target, false);
                    copiedFile?.Invoke(info, target);
                    copied++;
                }
                catch { }
            }
        }
        catch { }
        return copied;
    }

    private static string Sanitize(string fileName)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) fileName = fileName.Replace(c, '_');
        return fileName;
    }
}
