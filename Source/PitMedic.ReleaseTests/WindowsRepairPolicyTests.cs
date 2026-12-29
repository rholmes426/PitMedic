using System.Text.Json;
using PitMedic.Models;
using PitMedic.Services;

internal static class WindowsRepairPolicyTests
{
    public static void Run()
    {
        foreach (var plan in WindowsRepairPolicy.Options)
        {
            var request = new IncidentRecord
            {
                Game = WindowsRepairPolicy.Product,
                Classification = new CrashClassification(ScopedConfigurationRepair.RequestCategory, 100,
                    "Windows troubleshooting", new[] { ScopedConfigurationRepair.RequestPrefix + plan.Id })
            };
            if (!plan.RequiresApproval || ElevatedRepairPolicy.RequiresElevation(plan.Id) != (plan.Id is not (GHubSettings.Id or GHubSettings.RestoreId))
                || plan.References.Count == 0 || RepairPlanner.TryCreateFromIncident(request)?.Id != plan.Id)
                throw new InvalidOperationException("Windows actions must reconstruct from a valid approved request and use supported references and elevation.");
            if (RepairPlanner.TryCreateFromIncident(request with { Game = "rFactor 2" }) is not null
                || RepairPlanner.TryCreateFromIncident(request with { Classification = request.Classification with { Evidence = new[] { "untrusted", ScopedConfigurationRepair.RequestPrefix + plan.Id } } }) is not null)
                throw new InvalidOperationException("Windows action must reject requests from another product or ambiguous evidence.");
        }
        var generic = new IncidentRecord
        {
            Game = WindowsRepairPolicy.Product,
            Classification = new CrashClassification(CrashClassification.ApplicationFault, 88, "Generic exception", new[] { "0xc0000005" }),
            RecommendedRepair = WindowsRepairPolicy.Options[0]
        };
        if (RepairPlanner.TryCreateFromIncident(generic) is not null || WindowsRepairPolicy.CreatePlan("windows-arbitrary-action") is not null)
            throw new InvalidOperationException("A generic fault or unknown action must not select or elevate a Windows operation.");
        VerifyResults();
        Console.WriteLine("Windows repair request policy and result tests passed.");
    }

    private static void VerifyResults()
    {
        static void Check(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
        }

        const string scan = WindowsRepairPolicy.IntegrityCheckId;
        const string repair = WindowsRepairPolicy.IntegrityRepairId;
        var store = new ProcessCaptureResult(0, "No component store corruption detected.\r\nThe operation completed successfully.", "");
        var files = new ProcessCaptureResult(0, "Windows Resource Protection did not find any integrity violations.", "");
        var clean = WindowsToolResults.Describe(scan, store, files);
        Check(clean.Success && clean.Label == "No issues found" && clean.Summary.Contains("DISM")
            && clean.Summary.Contains("SFC") && !clean.NextStep.Contains(".txt"), "Show both clean scan results.");
        var damaged = WindowsToolResults.Describe(scan, store, new(0, "Windows Resource Protection found integrity violations.", ""));
        Check(!damaged.Success && damaged.Label == "Issues found", "Exit code zero can still mean damaged files.");
        Check(WindowsToolResults.Describe(scan, new(0, "The component store is repairable.", ""), files)
            is { Success: false, Label: "Issues found" }, "Report component store damage.");
        Check(!WindowsToolResults.Describe(scan, new(0, "The component store cannot be repaired.", ""), files).Success,
            "Unrepairable damage needs attention.");
        Check(!WindowsToolResults.Describe(scan, store).Success, "Missing SFC output cannot clear a finding.");
        Check(!WindowsToolResults.Describe(scan, store, files with { ExitCode = 1 }).Success, "An error must override clean text.");
        Check(!WindowsToolResults.Describe(scan, store with { StandardError = "Interrupted" }, files).Success, "Check standard error.");
        var unknown = WindowsToolResults.Describe(scan, store, new(0, "Résultat inconnu", ""));
        Check(!unknown.Success && unknown.Output.Contains("Résultat inconnu") && unknown.Label == "Needs review",
            "Keep unfamiliar output visible without guessing.");
        Check(WindowsToolResults.Describe(scan, store, new(0, "Windows Resource Protection could not perform the requested operation.", ""))
            is { Success: false, Label: "Needs review" }, "A blocked scan is inconclusive.");
        var restored = new ProcessCaptureResult(0, "The restore operation completed successfully.", "");
        var fixedFiles = new ProcessCaptureResult(0, "Windows Resource Protection found corrupt files and successfully repaired them.", "");
        Check(WindowsToolResults.Describe(repair, restored, fixedFiles) is { Success: true, Label: "Retest needed" },
            "Separate successful repair from symptom verification.");
        Check(!WindowsToolResults.Describe(WindowsToolResults.IRacingIntegrity, restored,
            new(0, "Windows Resource Protection found corrupt files but was unable to fix some of them.", "")).Success,
            "Unrepaired files must stay visible.");
        Check(WindowsToolResults.Describe(repair, restored with { ExitCode = 3010 }, files).Label == "Restart needed",
            "Surface restart requirements.");
        Check(WindowsToolResults.Describe(repair, new(unchecked((int)0x800F081F), "", ""), files).Summary.Contains("0x800F081F"),
            "Show the missing source code.");
        var audio = WindowsToolResults.Describe(WindowsRepairPolicy.AudioServiceId,
            new(0, "AudioEndpointBuilder before: Running\nAudiosrv before: Stopped\nAudioEndpointBuilder after: Running\nAudiosrv after: Running", ""));
        Check(audio.Success && audio.Summary.Contains("already running") && audio.Summary.Contains("Windows Audio started"),
            "Show which service changed.");
        var clock = WindowsToolResults.Describe(WindowsRepairPolicy.ClockSyncId, new(0, "OK", ""),
            new(0, "Source: test.clock\nLast Successful Sync Time: 10:20", ""));
        Check(clock.Success && clock.Summary.Contains("test.clock") && clock.Summary.Contains("10:20"), "Show clock details.");
        Check(!WindowsToolResults.Describe(WindowsRepairPolicy.DnsCacheId, new(1, "", "Access denied")).Success,
            "DNS errors need attention.");
        Check(UserRequestedRepairPolicy.IsSteamRequest("ams2-steam-verify", "")
            && !UserRequestedRepairPolicy.IsSteamRequest("lmu-targeted-content-reacquire", "Steam"),
            "Separate a Steam request from verified file recovery.");

        static string Legacy(string tool, string output) =>
            $"{tool} exit code: 0 (0x00000000)\r\n--- standard output ---\r\n{output}\r\n--- standard error ---\r\n(no error output)\r\n";
        var oldLog = Legacy("DISM /ScanHealth", store.StandardOutput)
            + Legacy("SFC /verifyonly", string.Join("\0", ("Verification 100% complete.\r" + files.StandardOutput).ToCharArray()));
        var old = WindowsToolResults.ParseLegacy(scan, oldLog);
        Check(old?.Success == true && old.Summary == clean.Summary && !old.Output.Contains('%'), "Read old NUL-padded SFC results.");
        Check(WindowsToolResults.ParseLegacy(repair, oldLog) == null, "Never mix verification and repair logs.");
        var folder = Path.Combine(Path.GetTempPath(), "PitMedicResults-" + Guid.NewGuid().ToString("N"));
        var valid = Path.Combine(folder, "20200101_000000_" + Guid.NewGuid().ToString("N") + "_" + scan);
        Check(WindowsToolResults.IsBackupPath(folder, valid, scan) && !WindowsToolResults.IsBackupPath(folder, valid, repair)
            && !WindowsToolResults.IsBackupPath(folder, Path.Combine(folder, "..", Path.GetFileName(valid)), scan),
            "Only accept expected backup names under the trusted root.");
        var missing = JsonSerializer.SerializeToElement(new { IsComplete = true, Success = true, BackupFolder = folder });
        Check(WindowsToolResults.Read(scan, missing) is { Success: false, Label: "Unavailable" },
            "Do not infer a pass when earlier results are unavailable.");
        Check(WindowsToolResults.Read(scan, JsonSerializer.SerializeToElement(new { IsComplete = false })) == null,
            "Leave active checks alone.");

        Directory.CreateDirectory(folder);
        try
        {
            var incident = new IncidentRecord
            {
                Game = WindowsRepairPolicy.Product, IncidentFolder = folder,
                Classification = new CrashClassification(ScopedConfigurationRepair.RequestCategory, 100, "See file.txt",
                    new[] { ScopedConfigurationRepair.RequestPrefix + scan })
            };
            foreach (var report in new[] { clean, damaged, unknown })
            {
                var record = new { plan = WindowsRepairPolicy.CreatePlan(scan),
                    state = new RepairStatus { IsComplete = true, Success = report.Success, WindowsResult = report } };
                File.WriteAllText(Path.Combine(folder, "repair.json"), JsonSerializer.Serialize(record));
                File.WriteAllText(Path.Combine(folder, "repair_history.jsonl"),
                    JsonSerializer.Serialize(new { IsComplete = true, Stage = "Done", Message = "See file.txt" }));
                var view = IncidentDetailsService.Build(incident);
                Check(view.WindowsResult == report && view.IsResolved == report.Success && view.ResolutionSummary == report.Summary
                    && view.NextStep == report.NextStep && !view.PlainLanguageExplanation.Contains(".txt")
                    && view.RepairActivity.Single().Detail == report.Summary, "Reopened Findings must retain the actual result.");
            }
        }
        finally { Directory.Delete(folder, true); }
    }
}
