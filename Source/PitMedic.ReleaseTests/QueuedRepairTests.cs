using System.Text;
using System.Text.Json;
using PitMedic.Models;
using PitMedic.Services;

internal static class QueuedRepairTests
{
    private static int checks;
    private static void Require(bool condition, string description)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(description);
    }

    private static void Reject(Action work)
    {
        checks++;
        try { work(); }
        catch (Exception e) when (e is InvalidDataException or IOException or InvalidOperationException or JsonException or OperationCanceledException or UnauthorizedAccessException) { return; }
        throw new Exception("Expected this operation to stop.");
    }

    internal static void Run()
    {
        var root = Path.Combine(Path.GetTempPath(), "PitMedic-Queued-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Championship(root);
            Acc(root);
            IRacing(root);
            Console.WriteLine($"Queued repair regression checks passed ({checks} checks).");
        }
        finally { Directory.Delete(root, true); }
    }

    private static void Championship(string root)
    {
        var saves = Path.Combine(root, "savegame");
        var slot = "100/automobilista 2/singlechamps/round1.sav";
        var healthy = "200/automobilista 2/singlechamps/season.sav";
        var blank = "100/automobilista 2/singlechamps/.sav";
        foreach (var name in new[] { slot, healthy, blank })
        {
            var path = Path.Combine(saves, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, name);
        }
        var id = ChampionshipSavePolicy.RepairId;
        var evidence = "Failed to parse savegame/" + slot;
        var classified = new CrashClassification("AMS2 failure", 90, "Championship load", new[] { evidence });
        var saved = new IncidentRecord { Game = "Automobilista 2", Classification = classified };
        var selected = RepairPlanner.TryCreateFromIncident(saved);
        Require(selected?.AffectedContentRelativePaths.Single() == slot, "Saved evidence identifies one exact slot.");
        var ambiguous = new[] { evidence, "Invalid savegame/" + healthy };
        Require(ChampionshipSavePolicy.FromEvidence(ambiguous) is null, "Two implicated profiles are ambiguous.");
        Require(RepairPlanner.TryCreateFromIncident(saved with { Classification = classified with { Evidence = new[] { "singlechamps was saved" } }, RecommendedRepair = selected }) is null,
            "Old plans cannot quarantine a fresh but healthy save.");
        var game = GameDefinition.Supported.Single(g => g.Kind == GameKind.Automobilista2);
        var collected = new CollectedEvidence(0, 0, ambiguous, false, Array.Empty<string>(), Array.Empty<string>(), new[] { "ams2-user-profile", "ams2-championship-state" });
        Require(RepairPlanner.Create(game, classified, collected) is null, "Ambiguous championship evidence cannot fall back to a whole-profile reset.");
        var hints = new List<string>();
        var ids = new HashSet<string>();
        LogCollector.DetectRepairSignatures(game, evidence, ids, hints, false);
        Require(!ids.Contains("ams2-championship-state") && hints.Count == 0, "Older log content does not implicate a save.");
        LogCollector.DetectRepairSignatures(game, evidence, ids, hints);
        Require(hints.Contains(evidence), "Fresh failure retained for history.");
        Reject(() => ChampionshipSavePolicy.BlankSave(saves));
        var backups = Path.Combine(root, "save-backups");
        void Run(string action, string target, string? name = null) =>
            ScopedConfigurationRepair.Execute(action, saves, Path.Combine(backups, target), backups, CancellationToken.None, name);
        Run(id, "one", slot);
        Require(!File.Exists(Path.Combine(saves, slot)) && File.Exists(Path.Combine(saves, blank)) && File.Exists(Path.Combine(saves, healthy)), "Other profiles and the blank save remain active.");
        Reject(() => Run(id, "repeat", slot));
        Reject(() => Run(id, "outside", "../other.sav"));
        File.WriteAllText(Path.Combine(saves, slot), "new season");
        Run(id + "-restore", "restore");
        Require(File.ReadAllText(Path.Combine(saves, slot)) == slot, "Restore recovers the original slot.");
        Require(File.ReadAllText(Path.Combine(backups, "restore", "Files", slot)) == "new season", "Restore preserves a replacement save.");
        Directory.Move(Path.Combine(saves, "200"), Path.Combine(root, "inactive-profile"));
        Run(id, "blank");
        Require(!File.Exists(Path.Combine(saves, blank)) && File.Exists(Path.Combine(saves, slot)), "Explicit symptom can isolate only the blank-named file.");
        var journal = Path.Combine(backups, "blank", "configuration-backup.json");
        File.WriteAllText(journal, File.ReadAllText(journal).Replace("\"Completed\": true", "\"Completed\": false"));
        Run(id + "-restore", "interrupt-restore");
        Require(File.ReadAllText(Path.Combine(saves, blank)) == blank, "An interrupted removal with a durable journal can be restored.");
    }

    private static void Acc(string root)
    {
        var lines = new[] { "Failed to initialize TrueForce wheel library", "manufacturerExtras error in controls.json" };
        var game = GameDefinition.Supported.Single(g => g.Kind == GameKind.AssettoCorsaCompetizione);
        var classification = new CrashClassification("Wheel failure", 90, "test", Array.Empty<string>());
        var evidence = new CollectedEvidence(0, 0, Array.Empty<string>(), false, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
        var staleHints = new List<string>();
        var staleIds = new HashSet<string>();
        LogCollector.DetectRepairSignatures(game, lines[0], staleIds, staleHints, false);
        Require(staleHints.Count == 0 && staleIds.Count == 0, "An old ACC log cannot trigger a wheel setting change.");
        foreach (var line in lines)
        {
            Require(SimulatorLiveLogMonitor.MatchLine(game.Kind, line)?.Id == "acc-trueforce", "Specific live evidence wins.");
            var fault = new LiveFaultEvidence(DateTimeOffset.Now, "acc-controls", "Old broad classification", line, "AC2.log", game.Kind);
            var broad = new LiveFaultEvidence(DateTimeOffset.Now, "acc-controls", "Bad settings", "Failed to parse controls.json", "AC2.log", game.Kind);
            foreach (var ordered in new[] { new[] { broad, fault }, new[] { fault, broad } })
                Require(RepairPlanner.Create(game, classification, evidence, ordered)?.Id == "acc-trueforce-disable", "Order does not change the live action.");
            Require(RepairPlanner.TryCreateFromIncident(new IncidentRecord { Game = game.DisplayName, Classification = classification with { Evidence = new[] { fault.ToEvidenceText() } } })?.Id == "acc-trueforce-disable", "Saved mixed evidence selects targeted repair.");
        }
        Require(RepairEvidencePolicy.AccControlFailure("settings loaded; no errors for trueforce") is null, "Benign mention.");
        Require(RepairEvidencePolicy.AccControlFailure("DirectInput wheel disconnected") is null, "Device loss alone is not file corruption.");
        Require(RepairEvidencePolicy.AccControlFailure("Failed to read controls.json") == "acc-controls", "Independent file failure still selects bindings.");
        var cfg = Path.Combine(root, "ACC", "Config"); Directory.CreateDirectory(cfg);
        var text = "{\r\n \"bindings\": [\"🔥\"], \"nested\":{\"enableManufacturerExtras\":true}, \"enableManufacturerExtras\" : true\r\n}";
        var expected = text.Replace(" : true", " : false");
        foreach (var encoding in new Encoding[] { new UTF8Encoding(false), new UTF8Encoding(true), Encoding.Unicode, Encoding.BigEndianUnicode })
        {
            var data = encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
            Require(ScopedConfigurationRepair.DisableManufacturerExtras(data).SequenceEqual(encoding.GetPreamble().Concat(encoding.GetBytes(expected))), "Only the top-level token changes, preserving encoding.");
        }
        foreach (var invalid in new[] { "{}", "{", "{\"enableManufacturerExtras\":1}", "{\"enableManufacturerExtras\":false,\"enableManufacturerExtras\":true}" })
            Reject(() => ScopedConfigurationRepair.DisableManufacturerExtras(Encoding.UTF8.GetBytes(invalid)));
        var file = Path.Combine(cfg, "controls.json"); File.WriteAllText(file, text);
        var backups = Path.Combine(root, "ACC-backups");
        void Apply(string id, string stage) => ScopedConfigurationRepair.Execute(id, cfg, Path.Combine(backups, stage), backups, CancellationToken.None);
        Apply("acc-trueforce-disable", "original"); Apply("acc-trueforce-disable", "noop");
        Require(!File.Exists(Path.Combine(backups, "noop", "configuration-backup.json")) && File.ReadAllText(file) == expected, "An already-disabled flag keeps the original backup.");
        Apply("acc-trueforce-disable-restore", "restored");
        Require(File.ReadAllText(file) == text, "Restore recovers exact ACC bindings.");
        var other = Path.Combine(root, "ACC", "cfg"); Directory.CreateDirectory(other); File.WriteAllText(Path.Combine(other, "controls.json"), text);
        Reject(() => RepairEvidencePolicy.AccConfigRoot(Path.Combine(root, "ACC")));
    }

    private static void IRacing(string root)
    {
        var log = Path.Combine(root, "iracing-live.log");
        File.WriteAllText(log, "");
        var now = DateTimeOffset.Now;
        var monitor = new IRacingLiveLogMonitor(() => false, () => new[] { log }, () => now);
        monitor.StartSession(now);
        File.AppendAllText(log, "Loading Error 22\nLoading Error 22 cars/ford/model\nLoading Error 22 cars/ford/model\n");
        var faults = monitor.Poll();
        Require(faults.Count == 2 && IRacingSingleContentPolicy.Create(faults.Select(f => f.Message), true)?.Id == IRacingSingleContentPolicy.CarId,
            "A generic header cannot suppress the identified item, and repeated lines stay quiet.");
        var longLine = "Loading Error 22 cars/ford/model " + new string('x', 240) + " Loading Error 71";
        Require(IRacingSingleContentPolicy.Create(new[] { IRacingSingleContentPolicy.BoundedEvidence(longLine), faults.Last().Message }, true) is null,
            "A long line retains the conflicting error codes without selecting a truncated path.");
        var lines = new[] { "Loading Error 22: cars/ford/file.dat", "earlier successful cars/other/a.dat" };
        Require(IRacingSingleContentPolicy.Create(lines, true)?.AffectedContentRelativePaths.Single() == "cars/ford", "Only the folder on the exact failure line is eligible.");
        foreach (var code in new[] { "61", "72" })
            Require(IRacingSingleContentPolicy.Create(new[] { "Loading Error " + code + " tracks/monza/data" }, true)?.Id == IRacingSingleContentPolicy.TrackId, "Track repair selected.");
        foreach (var line in new[] { "Loading Error 22", "Loading Error 220 cars/ford/file", "Loading Error 22 tracks/ford/file", "Loading Error 22 cars/../ford", "Loading Error 22 cars/a/file and cars/b/file" })
            Require(IRacingSingleContentPolicy.Create(new[] { line }, true) is null, "Ambiguous or unrelated content is preserved.");
        Require(IRacingSingleContentPolicy.Create(lines, false) is null, "Steam and unknown channels do not use direct recovery.");
        Require(IRacingSingleContentPolicy.Create(lines.Append("Loading Error 71 cars/ford/file"), true) is null, "Mixed error numbers require separate diagnosis.");
        var install = Path.Combine(root, "iRacing"); var cars = Path.Combine(install, "cars"); var target = Path.Combine(cars, "ford");
        Directory.CreateDirectory(target); File.WriteAllText(Path.Combine(target, "model"), "original");
        Directory.CreateDirectory(Path.Combine(cars, "other")); File.WriteAllText(Path.Combine(cars, "other", "model"), "other");
        File.WriteAllText(Path.Combine(cars, "cars.dat"), "index"); File.WriteAllText(Path.Combine(cars, "version.txt"), "version");
        Reject(() => IRacingSingleContentPolicy.Reacquire(install, "cars/ford", () => throw new IOException("failed to start"), CancellationToken.None));
        Require(File.ReadAllText(Path.Combine(target, "model")) == "original", "Failed handoff restores the original.");
        IRacingSingleContentPolicy.Reacquire(install, "cars/ford", () => { }, CancellationToken.None);
        Require(!Directory.Exists(target) && File.ReadAllText(Path.Combine(cars, "cars.dat")) == "index" && File.ReadAllText(Path.Combine(cars, "version.txt")) == "version" && File.ReadAllText(Path.Combine(cars, "other", "model")) == "other", "One folder isolated; shared metadata and other cars survive.");
        Directory.CreateDirectory(target); File.WriteAllText(Path.Combine(target, "model"), "download");
        Reject(() => IRacingSingleContentPolicy.Reacquire(install, "cars/ford", () => { }, CancellationToken.None));
        IRacingSingleContentPolicy.Restore(install, CancellationToken.None);
        Require(File.ReadAllText(Path.Combine(target, "model")) == "original" && Directory.EnumerateFiles(Path.Combine(install, "PitMedic Content Backups"), "model", SearchOption.AllDirectories).Any(f => File.ReadAllText(f) == "download"), "Restore retains the replacement separately.");
        Reject(() => IRacingSingleContentPolicy.Restore(install, CancellationToken.None));
    }
}
