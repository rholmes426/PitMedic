using PitMedic.Models;

namespace PitMedic.Services;

public static class RepairPlanner
{
    public static RepairPlan? Create(GameDefinition game, CrashClassification classification, CollectedEvidence collected,
        IReadOnlyList<LiveFaultEvidence>? liveFaults = null)
    {
        if (game.Kind == GameKind.LeMansUltimate)
        {
            if (collected.AffectedInstalledContent.Count > 0
                && (classification.Category.Contains("content", StringComparison.OrdinalIgnoreCase)
                    || collected.CrashHints.Any(h => h.Contains("decompress", StringComparison.OrdinalIgnoreCase))))
                return BuildLmuContentRepair(collected.AffectedInstalledContent);

            // Prefer official, symptom-specific LMU repairs before community-only conflict checks.
            // A memory-allocation signature is intentionally diagnostic-only because changing the
            // Windows page file is a global/reboot-sensitive operation.
            var signatures = collected.RepairSignatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (signatures.Contains("lmu-memory-allocation")) return null;
            foreach (var signature in new[]
            {
                "lmu-controller-config", "lmu-content-corruption", "lmu-shader-cache", "lmu-startup-config",
                "lmu-plugin-conflict", "lmu-eac", "lmu-reshade-runtime",
                "lmu-online-clock-eac", "lmu-overlay-conflict", "lmu-ghub-conflict"
            })
            {
                if (!signatures.Contains(signature)) continue;
                var plan = PlanForSignature(signature);
                if (plan is not null) return plan;
            }
            return null;
        }

        if (game.Kind == GameKind.IRacing)
        {
            // Use the same persisted evidence and precedence as history and the helper.
            var evidence = classification.Evidence.Concat(
                (liveFaults ?? Array.Empty<LiveFaultEvidence>()).Select(f => f.ToEvidenceText()));
            return CreateIRacingPlan(classification.Category, evidence);
        }

        if (game.Kind == GameKind.AssettoCorsa)
            return AssettoCorsaPolicy.PlanFromEvidence(classification.Evidence.Concat(
                (liveFaults ?? Array.Empty<LiveFaultEvidence>()).Select(f => f.ToEvidenceText())));

        if (game.Kind == GameKind.AssettoCorsaEvo)
        {
            var signatures = collected.RepairSignatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var signature in new[] { "ace-vr-video-settings", "ace-steam-content", "ace-video-settings", "ace-user-profile" })
            {
                if (!signatures.Contains(signature)) continue;
                var plan = PlanForSignature(signature);
                if (plan is not null) return plan;
            }
            return null;
        }

        if (game.Kind == GameKind.RaceRoom)
        {
            var signatures = collected.RepairSignatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var signature in new[] { "raceroom-browser-cache", "raceroom-shader-cache", "raceroom-graphics-config", "raceroom-steam-content", "raceroom-user-config" })
            {
                if (!signatures.Contains(signature)) continue;
                if (signature == "raceroom-browser-cache" && !collected.CrashHints.Concat(classification.Evidence).Any(RepairEvidencePolicy.RaceRoomLocalCacheFailure)) continue;
                return PlanForSignature(signature);
            }
            return null;
        }

        if (game.Kind == GameKind.AssettoCorsaCompetizione)
        {
            var control = AccControlPlan((liveFaults ?? Array.Empty<LiveFaultEvidence>()).Select(f => f.Message)
                .Concat(collected.CrashHints).Concat(classification.Evidence));
            if (control is not null) return control;
            foreach (var fault in liveFaults ?? Array.Empty<LiveFaultEvidence>())
            {
                if (fault.SignatureId is "acc-controls" or "acc-trueforce") continue;
                var livePlan = PlanForSignature(fault.SignatureId);
                if (livePlan is not null) return livePlan;
            }
            var signatures = collected.RepairSignatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var signature in new[] { "acc-control-presets", "acc-ffb", "acc-engine-config", "acc-game-user-settings", "acc-steam-content", "acc-user-profile" })
            {
                if (!signatures.Contains(signature)) continue;
                var plan = PlanForSignature(signature);
                if (plan is not null) return plan;
            }
            return null;
        }

        if (game.Kind == GameKind.Automobilista2)
        {
            var signatures = collected.RepairSignatureIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var saveEvidence = collected.CrashHints.Concat(classification.Evidence).ToArray();
            if (signatures.Contains("ams2-championship-state") || saveEvidence.Any(ChampionshipSavePolicy.IsFailure))
                return ChampionshipSavePolicy.FromEvidence(saveEvidence);
            if (saveEvidence.Any(ProfileRecovery.ProfileLine) || signatures.Overlaps(["ams2-controller-config","ams2-tuning-setups","ams2-vr-config","ams2-default-profile","ams2-user-profile"]))
                return ProfileRecovery.Ams(saveEvidence);
            foreach (var signature in new[] { "ams2-ffb-custom", "ams2-graphics-config", "ams2-steam-content" })
            {
                if (!signatures.Contains(signature)) continue;
                var plan = PlanForSignature(signature);
                if (plan is not null) return plan;
            }
            return null;
        }

        return null;
    }

    public static RepairPlan? TryCreateFromIncident(IncidentRecord record)
    {
        if (record.Game.Equals(WindowsRepairPolicy.Product, StringComparison.OrdinalIgnoreCase))
            return WindowsRepairPolicy.FromRequest(record);
        if (record.Classification.Category == ScopedConfigurationRepair.RequestCategory)
            return UserRequestedRepairPolicy.FromRequest(record);
        // Reassess old findings before accepting even a serialized repair plan.
        if (IRacingDiagnosticPolicy.IsStatusOnlyFinding(record)
            || LegacyProcessExitPolicy.IsUnverifiedRunningStatus(record)) return null;
        // Reconstruct iRacing plans even when an older app saved a different recommendation.
        RepairPlan? SameProfile(RepairPlan? selection)
        {
            var previous = record.RecommendedRepair?.Id;
            return previous?.Contains('@') == true && previous != selection?.Id ? null : selection;
        }
        if (record.Game.Equals("iRacing", StringComparison.OrdinalIgnoreCase))
            return SameProfile(CreateIRacingPlan(record.Classification.Category, record.Classification.Evidence));
        if (record.Game.Equals("Assetto Corsa", StringComparison.OrdinalIgnoreCase))
            return AssettoCorsaPolicy.PlanFromEvidence(record.Classification.Evidence);
        // rFactor 2 repairs are available only as explicit Repair Tools requests.
        if (record.Game.Equals("rFactor 2", StringComparison.OrdinalIgnoreCase)) return null;
        if (record.RecommendedRepair is not null && !record.RecommendedRepair.Id.Contains('@')
            && record.RecommendedRepair.Id != ScoutSettings.Dx11
            && !new[] { "Assetto Corsa EVO", "RaceRoom Racing Experience", "Assetto Corsa Competizione", "Automobilista 2" }.Contains(record.Game, StringComparer.OrdinalIgnoreCase)
            && !record.RecommendedRepair.Id.Equals("companion-app-restart", StringComparison.OrdinalIgnoreCase))
            return record.RecommendedRepair;

        if (record.Game.Equals("Le Mans Ultimate", StringComparison.OrdinalIgnoreCase))
        {
            var affected = LogCollector.FindAffectedContentInIncidentFolder(record.IncidentFolder);
            if (affected.Count > 0) return BuildLmuContentRepair(affected);
            return PlanFromEvidence("Le Mans Ultimate", record.Classification.Evidence);
        }

        if (record.Game.Equals("Assetto Corsa EVO", StringComparison.OrdinalIgnoreCase))
            return PlanFromEvidence("Assetto Corsa EVO", record.Classification.Evidence);

        if (record.Game.Equals("RaceRoom Racing Experience", StringComparison.OrdinalIgnoreCase))
            return SameProfile(PlanFromEvidence("RaceRoom Racing Experience", record.Classification.Evidence));

        if (record.Game.Equals("Assetto Corsa Competizione", StringComparison.OrdinalIgnoreCase))
            return PlanFromEvidence("Assetto Corsa Competizione", record.Classification.Evidence);

        if (record.Game.Equals("Automobilista 2", StringComparison.OrdinalIgnoreCase))
            return SameProfile(PlanFromEvidence("Automobilista 2", record.Classification.Evidence));

        var companion = CompanionSoftwareDefinition.Supported.FirstOrDefault(software =>
            record.Game.Equals(software.DisplayName, StringComparison.OrdinalIgnoreCase));
        if (companion is not null)
            return CreateCompanion(companion, record.ProcessPath);

        return null;
    }

    public static RepairPlan? CreateCompanion(CompanionSoftwareDefinition software, string processPath)
    {
        var executable = ValidCompanionExecutable(software, processPath)
            ?? software.DefaultExecutablePaths.FirstOrDefault(ValidCompanionPath);
        if (string.IsNullOrWhiteSpace(executable)) return null;

        var recovery = CompanionRecoveryPolicy.For(software.Kind);

        return new RepairPlan
        {
            Id = recovery.RepairId,
            Title = recovery.Title,
            Summary = recovery.Summary,
            Game = software.DisplayName,
            Safety = RepairSafety.Reversible,
            EstimatedMinutes = 1,
            RequiresApproval = true,
            Steps = recovery.Steps,
            References = CompanionSoftwareKnowledgeBase.ReferencesFor(software.Kind)
        };
    }

    private static string? ValidCompanionExecutable(CompanionSoftwareDefinition software, string path)
    {
        if (!ValidCompanionPath(path)) return null;
        var fileName = Path.GetFileName(path);
        var processName = Path.GetFileNameWithoutExtension(path);
        return fileName.Equals(software.ExecutableName, StringComparison.OrdinalIgnoreCase)
            || software.ProcessNames.Any(name => processName.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? Path.GetFullPath(path)
            : null;
    }

    private static bool ValidCompanionPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try { return Path.IsPathFullyQualified(path) && File.Exists(Path.GetFullPath(path)); }
        catch { return false; }
    }

    private static RepairPlan? CreateIRacingPlan(string category, IEnumerable<string> evidence)
    {
        var lines = evidence.ToArray();
        var code = IRacingSingleContentPolicy.Code(lines);
        if (code is "" or "71") return null;
        if (code is "22" or "61" or "62" or "72")
            return IRacingSingleContentPolicy.Create(lines, IRacingLocator.VerifiedDirectRoot() is not null);
        if (code == "49") return LoadingError49Plan(IRacingLocator.VerifiedSteamRoot() is not null);
        if (code == "3") return ProfileRecovery.Error3Plan();
        if (code is not (null or "63" or "73" or "77")) return null;
        if (code == "63")
            return ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, "iracing-spotter-loading-error-63");

        // The detail can arrive in a later poll than Error 73. Apply this precedence to
        // live incidents, history, and helper revalidation, including older saved evidence.
        if (category.Contains("version rejected", StringComparison.OrdinalIgnoreCase)
            || lines.Any(line => line.Contains("unknown file version", StringComparison.OrdinalIgnoreCase)))
        {
            var root = IRacingLocator.FindRoot();
            if (root is not null && IRacingLocator.IsSteamInstall(root))
                return Simple("iracing-steam-verify", "Validate iRacing content in Steam",
                    "Anti-cheat rejected an installed file version. Steam will validate iRacing and reacquire damaged or outdated files. Wait for validation and downloads to finish, then retry the affected session.",
                    "iRacing", RepairSafety.Reversible, 10, true,
                    new[] { "Ensure the simulator is closed", "Start Steam validation", "Wait for validation and downloads", "Retry the affected session" }, "266410");
            // EOS logs are cumulative. Do not pass historical paths to folder-removal
            // repairs. Direct/unknown installs retain the diagnosis for manual reacquisition.
            return null;
        }
        if (lines.Any(line => System.Text.RegularExpressions.Regex.IsMatch(line,
                @"\b(?:error|socket error)\s*[:#-]?\s*(10057|10035|10054)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            return ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, "iracing-socket-connection");
        if (code is null && lines.Any(line => System.Text.RegularExpressions.Regex.IsMatch(line,
            @"\[PitMedic diagnostic signature: (?:car-loading-error|track-loading-error|single-content-error|loading-error-(?:3|49))\]", System.Text.RegularExpressions.RegexOptions.IgnoreCase))) return null;
        if (lines.Any(IRacingLoadingError77Policy.IsError))
        {
            var root = IRacingLocator.FindRoot();
            return IRacingLoadingError77Policy.Create(lines, root is not null && IRacingLocator.IsSteamInstall(root));
        }
        var renderer = RepairEvidencePolicy.RendererRepair(lines);
        if (renderer is not null) return ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, renderer);
        var messages = lines.Select(RepairEvidencePolicy.OriginalMessage).ToArray();
        if (messages.Any(m => m.Contains("missing file privileges", StringComparison.OrdinalIgnoreCase))
            || lines.Any(m => m.Contains("diagnostic signature: missing-file-privileges", StringComparison.OrdinalIgnoreCase))) return null;
        if (messages.Any(IsSteamLock))
            return IRacingLocator.VerifiedSteamRoot() is null ? null : PlanForSignature("iracing-content-file-locked");
        var plan = PlanFromEvidence("iRacing", lines) ?? PlanForCategory(category);
        if (plan?.Id is "iracing-renderer-reset" or "iracing-release-content-lock") return null;
        if (plan?.Id == "iracing-helper-service"
            && lines.Any(line => line.Contains(IRacingDiagnosticPolicy.HelperProcessAbsent, StringComparison.OrdinalIgnoreCase)))
            return plan with { RequiresApproval = true, Safety = RepairSafety.Reversible };
        return plan;
    }

    internal static bool IsSteamLock(string line) => line.Length <= 512
        && line.Contains("content file locked", StringComparison.OrdinalIgnoreCase)
        && !System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(no|not|without|fixed|resolved|old|previous|cleared|ignore|example)\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    internal static RepairPlan? LoadingError49Plan(bool verifiedSteam) => verifiedSteam
        ? Simple("iracing-error49-verify", "Verify iRacing files for Loading Error 49",
            "Start Steam verification while preserving every track folder and metadata file. Wait for downloads to finish, then retry the same track. A persistent error needs a separate, track-specific diagnosis.",
            "iRacing", RepairSafety.Reversible, 10, true,
            new[] { "Confirm simulator and updates are closed", "Start Steam verification", "Wait for downloads and retry the same track" }, "266410") : null;

    private static RepairPlan? AccControlPlan(IEnumerable<string> evidence)
    {
        var ids = evidence.Select(RepairEvidencePolicy.AccControlFailure).ToHashSet();
        if (ids.Contains("acc-trueforce")) return PlanForSignature("acc-trueforce");
        return ids.Contains("acc-controls") ? PlanForSignature("acc-controls") : null;
    }

    private static RepairPlan? PlanFromEvidence(string game, IEnumerable<string> evidence)
    {
        if (game.Equals("iRacing", StringComparison.OrdinalIgnoreCase))
        {
            var preservedSignature = IRacingRepairSignaturePolicy.FindKnowledgeSignature(evidence);
            var preservedPlan = PlanForSignature(preservedSignature ?? string.Empty);
            if (preservedPlan is not null) return preservedPlan;
        }

        if (game == "Assetto Corsa Competizione" && AccControlPlan(evidence) is { } accControl)
            return accControl;
        if (game == "Automobilista 2" && evidence.Any(ChampionshipSavePolicy.IsFailure))
            return ChampionshipSavePolicy.FromEvidence(evidence);
        if (game == "Automobilista 2" && evidence.Any(ProfileRecovery.ProfileLine)) return ProfileRecovery.Ams(evidence);
        var text = string.Join("\n", evidence);
        if (game.Equals("Assetto Corsa EVO", StringComparison.OrdinalIgnoreCase)
            && evidence.Any(line => line.Contains("vr.videosettings", StringComparison.OrdinalIgnoreCase)
                && System.Text.RegularExpressions.Regex.IsMatch(line, @"\b(failed|error|invalid|corrupt|cannot|unable)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            return ScopedConfigurationRepair.CreatePlan(GameKind.AssettoCorsaEvo, "ace-vr-video-settings");
        foreach (var entry in RepairKnowledgeBase.Entries.Where(x => !x.IsGuidanceOnly && x.Game.Equals(game, StringComparison.OrdinalIgnoreCase)))
        {
            if (entry.Id is "iracing-track-loading-errors" or "iracing-car-loading-errors"
                && System.Text.RegularExpressions.Regex.IsMatch(text, @"\bloading error\s+" , System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                && !System.Text.RegularExpressions.Regex.IsMatch(text, @"\bloading error\s+(49|62|71)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) continue;
            if (entry.Id is "ams2-championship-state" or "acc-controls" or "acc-trueforce") continue;
            if (entry.Id == "lmu-startup-config")
            {
                if (evidence.Any(ProfileRecovery.Dx11Failure)) return PlanForSignature(entry.Id);
                continue;
            }
            if (entry.Id == "raceroom-shader-cache" && !evidence.Any(line => ProfileRecovery.Failure(line)
                && (line.Contains("ShaderCache.bin", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("shader cache", StringComparison.OrdinalIgnoreCase)))) continue;
            if (entry.Id == "raceroom-browser-cache" && !evidence.Any(RepairEvidencePolicy.RaceRoomLocalCacheFailure)) continue;
            if (entry.Id == "ace-video-settings" && text.Contains("vr.videosettings", StringComparison.OrdinalIgnoreCase)) continue;
            if (entry.Id is "ace-video-settings" or "raceroom-graphics-config" or "acc-game-user-settings" or "ams2-graphics-config")
            {
                if (!evidence.Any(line => System.Text.RegularExpressions.Regex.IsMatch(line,
                    @"\b(error|failed|failure|corrupt|invalid|cannot|unable|exception)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
                    && entry.Signatures.Any(sig => line.Contains(sig, StringComparison.OrdinalIgnoreCase)))) continue;
            }
            if (entry.Signatures.Any(sig => text.Contains(sig, StringComparison.OrdinalIgnoreCase)))
            {
                var plan = PlanForSignature(entry.Id);
                if (plan is not null) return plan;
            }
        }
        return null;
    }

    private static RepairPlan? PlanForCategory(string category)
    {
        var c = category.ToLowerInvariant();
        if (c.Contains("helper service")) return PlanForSignature("iracing-helper-service");
        if (c.Contains("ui startup")) return PlanForSignature("iracing-ui-cache");
        if (c.Contains("anti-cheat")) return PlanForSignature("iracing-eac-error73");
        if (c.Contains("update verification")) return PlanForSignature("iracing-update-verification");
        if (c.Contains("track content")) return PlanForSignature("iracing-track-corruption");
        if (c.Contains("car content")) return PlanForSignature("iracing-car-corruption");
        if (c.Contains("already-running")) return PlanForSignature("iracing-trueforce-stale-state");
        if (c.Contains("permission/compatibility") || c.Contains("compatibility-mode")) return PlanForSignature("iracing-compatibility-flags");
        if (c.Contains("digital signature")) return PlanForSignature("iracing-run-updater");
        if (c.Contains("updater waiting")) return PlanForSignature("iracing-updater-autoinstall");
        if (c.Contains("renderer configuration")) return PlanForSignature("iracing-renderer-config");
        if (c.Contains("application fault") || c.Contains("abnormal process termination")) return PlanForSignature("iracing-windows-integrity");
        return null;
    }

    private static RepairPlan? PlanForSignature(string signature) => signature switch
    {
        "iracing-socket-connection" => ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, signature),
        "iracing-spotter-loading-error-63" => ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, signature),
        "lmu-controller-config" => ScopedConfigurationRepair.CreatePlan(GameKind.LeMansUltimate, signature),
        "lmu-content-corruption" => Simple("lmu-steam-verify", "Validate LMU game content",
            "PitMedic could not safely isolate a specific damaged package, so it will ask Steam to validate LMU and reacquire any missing/corrupt files.",
            "Le Mans Ultimate", RepairSafety.Reversible, 8, true,
            new[] { "Confirm LMU is closed", "Start Steam validation", "Keep Steam in the background", "Record validation launch" }, "2399420"),

        "lmu-shader-cache" => Simple("lmu-shader-cache", "Rebuild LMU shader cache",
            "PitMedic will back up and clear LMU's generated shader/cache files so the simulator can rebuild them cleanly on the next launch.",
            "Le Mans Ultimate", RepairSafety.Automatic, 1, false,
            new[] { "Confirm LMU is closed", "Back up generated shader/cache files", "Clear Shaders, CBash and dynamic.cache", "Verify the cache paths are clean" }),

        "lmu-startup-config" => ScopedConfigurationRepair.CreatePlan(GameKind.LeMansUltimate, ScoutSettings.Dx11),

        "lmu-plugin-conflict" => ScopedConfigurationRepair.CreatePlan(GameKind.LeMansUltimate, "lmu-disable-plugins"),

        "lmu-eac" => Simple("lmu-reinstall-eac", "Repair LMU Easy Anti-Cheat",
            "PitMedic will run LMU's supported Easy Anti-Cheat reinstall workflow and record the result.",
            "Le Mans Ultimate", RepairSafety.Significant, 2, true,
            new[] { "Confirm LMU is closed", "Locate LMU EasyAntiCheat support files", "Run the supported reinstall/install batch", "Verify the installer completed" }),

        "lmu-reshade-runtime" => Simple("lmu-quarantine-reshade", "Disable unsupported LMU graphics hooks",
            "PitMedic will back up and temporarily move detected ReShade/custom DirectX hook files out of the LMU root for a clean launch test.",
            "Le Mans Ultimate", RepairSafety.Significant, 1, true,
            new[] { "Confirm LMU is closed", "Identify known ReShade/custom hook files", "Back them up", "Move them to PitMedic quarantine", "Retest LMU" }),

        "lmu-overlay-conflict" => Simple("lmu-close-overlay-tools", "Close conflicting overlay/tuning tools",
            "PitMedic will close detected MSI Afterburner/RivaTuner processes for a controlled LMU retest. It will not uninstall them or change overclock settings.",
            "Le Mans Ultimate", RepairSafety.Significant, 1, true,
            new[] { "Confirm LMU is closed", "Close implicated overlay/tuning processes", "Retest LMU" }),

        "lmu-ghub-conflict" => Simple("lmu-close-ghub", "Close Logitech G HUB for retest",
            "PitMedic will close Logitech G HUB processes for a controlled LMU launch test without uninstalling or changing device settings.",
            "Le Mans Ultimate", RepairSafety.Significant, 1, true,
            new[] { "Confirm LMU is closed", "Close G HUB processes", "Retest LMU" }),

        "lmu-online-clock-eac" => Simple("lmu-sync-windows-time", "Synchronize Windows time",
            "PitMedic will request an immediate Windows time synchronization, a supported LMU online-connection fix. It will not change your time zone.",
            "Le Mans Ultimate", RepairSafety.Automatic, 1, false,
            new[] { "Synchronize Windows time", "Confirm the time service accepted the request" }),

        "iracing-helper-service" => Simple("iracing-helper-service", "Restart iRacing Helper Service",
            "PitMedic will restart the iRacing background service and verify that it is running again.",
            "iRacing", RepairSafety.Automatic, 1, false,
            new[] { "Locate iRacing", "Restart iRacing Helper Service", "Verify service/process state" }),

        "iracing-ui-cache" => ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, "iracing-ui-cache"),

        "iracing-ui-safe" => ScopedConfigurationRepair.CreatePlan(GameKind.IRacing, "iracing-ui-safe"),

        "iracing-eac-error73" => Simple("iracing-eac-reinstall", "Repair iRacing Easy Anti-Cheat",
            "PitMedic will run iRacing's supported InstallEOSAntiCheat.bat repair workflow and verify the command completes.",
            "iRacing", RepairSafety.Significant, 2, true,
            new[] { "Confirm simulator is closed", "Locate EasyAntiCheat\\InstallEOSAntiCheat.bat", "Run EOS anti-cheat installer", "Record completion" }),

        "iracing-update-verification" => Simple("iracing-update-reset", "Reset iRacing update cache",
            "PitMedic will back up version_system.txt, clear the downloads cache, then launch the iRacing updater so required files can be reacquired.",
            "iRacing", RepairSafety.Reversible, 4, true,
            new[] { "Back up version_system.txt", "Clear downloads cache", "Launch iRacing updater", "Wait for update activity" }),

        "iracing-updater-autoinstall" => Simple("iracing-updater-autoinstall", "Resume iRacing updater installation",
            "PitMedic will launch iRacingUpdater with the supported -autoinstall option to install already-downloaded update files.",
            "iRacing", RepairSafety.Reversible, 2, false,
            new[] { "Locate iRacingUpdater", "Run -autoinstall", "Wait for updater to initialize" }),

        "iracing-content-file-locked" => Simple("iracing-release-content-lock", "Release iRacing update file lock",
            "PitMedic will stop the iRacing Helper Service, wait for file handles to release, and start Steam validation. A previously running service is restored even if you cancel. Wait for Steam to finish before retrying.",
            "iRacing", RepairSafety.Reversible, 4, true, new[] { "Stop iRacing Helper Service", "Wait for locks to release", "Start Steam validation", "Restart Helper Service" }, "266410"),

        "iracing-renderer-config" => Simple("iracing-renderer-reset", "Reset iRacing renderer configuration",
            "PitMedic will back up rendererDX11*.ini files and remove the active copies so iRacing regenerates graphics configuration.",
            "iRacing", RepairSafety.Reversible, 1, false,
            new[] { "Back up renderer configuration", "Remove rendererDX11*.ini", "Allow iRacing to regenerate graphics settings" }),

        "iracing-trueforce-stale-state" => Simple("iracing-logitech-shutdown-workaround", "Repair iRacing Logitech shutdown conflict",
            "PitMedic will back up app.ini and disable the two iRacing Logitech features that official support has documented as causes of stale/already-running simulator states: TrueForce and Logitech hardware lighting.",
            "iRacing", RepairSafety.Significant, 1, true,
            new[] { "Close a stale iRacing simulator process if present", "Back up app.ini", "Set trueForceEnabled to 0", "Set enableLogitechLED to 0", "Verify both settings" }),

        "iracing-compatibility-flags" => Simple("iracing-clear-compatibility", "Reset iRacing compatibility flags",
            "PitMedic will back up Windows compatibility-layer values for iRacing executables and remove Run-as-admin/compatibility overrides that can prevent launch.",
            "iRacing", RepairSafety.Reversible, 1, false,
            new[] { "Locate iRacing executables", "Back up compatibility values", "Remove incompatible overrides", "Verify the registry values" }),

        "iracing-run-updater" or "iracing-digital-signature" => Simple("iracing-run-updater", "Run iRacing updater repair",
            "PitMedic will launch iRacingUpdater directly, matching iRacing's supported recovery step for updater/digital-signature failures.",
            "iRacing", RepairSafety.Automatic, 1, false,
            new[] { "Locate iRacingUpdater.exe", "Launch updater", "Verify updater starts" }),

        "iracing-windows-integrity" => Simple("iracing-windows-integrity", "Check and repair Windows system files",
            "For repeated iRacing access-violation/application faults, PitMedic can run Microsoft's DISM image repair followed by System File Checker. This is system-wide and can take a while, so approval is always required.",
            "iRacing", RepairSafety.Significant, 20, true,
            new[] { "Run DISM /RestoreHealth", "Run sfc /scannow", "Record the results", "Recommend a reboot if Windows repairs files" }),

        "ace-video-settings" => ScopedConfigurationRepair.CreatePlan(GameKind.AssettoCorsaEvo, "ace-video-settings-reset"),
        "ace-vr-video-settings" => ScopedConfigurationRepair.CreatePlan(GameKind.AssettoCorsaEvo, "ace-vr-video-settings"),

        "ace-user-profile" => Simple("ace-profile-reset", "Reset Assetto Corsa EVO user profile",
            "PitMedic will preserve the ACE user-data folder and move the active profile aside so Assetto Corsa EVO can create a clean profile on the next launch.",
            "Assetto Corsa EVO", RepairSafety.Significant, 3, true,
            new[] { "Confirm Assetto Corsa EVO is closed", "Preserve ACE user data", "Move the active profile aside", "Allow Assetto Corsa EVO to create a clean profile" }),

        "ace-steam-content" => Simple("ace-steam-verify", "Validate Assetto Corsa EVO game files",
            "PitMedic will ask Steam to verify Assetto Corsa EVO and reacquire files that are missing or damaged.",
            "Assetto Corsa EVO", RepairSafety.Reversible, 8, true,
            new[] { "Confirm Assetto Corsa EVO is closed", "Start Steam validation", "Keep Steam in the background", "Record validation launch" }, "3058630"),

        "raceroom-browser-cache" => ProfileRecovery.RaceRoom("raceroom-browser-reset"),
        "raceroom-graphics-config" => ProfileRecovery.RaceRoom("raceroom-graphics-reset"),
        "raceroom-shader-cache" => ProfileRecovery.RaceRoom("raceroom-shader-reset"),

        "raceroom-steam-content" => Simple("raceroom-steam-verify", "Validate RaceRoom game files",
            "PitMedic will ask Steam to verify RaceRoom Racing Experience and reacquire files that are missing or damaged.",
            "RaceRoom Racing Experience", RepairSafety.Reversible, 8, true,
            new[] { "Confirm RaceRoom is closed", "Start Steam validation", "Keep Steam in the background", "Record validation launch" }, "211500"),

        "acc-game-user-settings" => Simple("acc-game-user-settings-reset", "Reset ACC display/startup settings",
            "PitMedic will back up and remove GameUserSettings.ini so ACC can regenerate a clean display/startup configuration.",
            "Assetto Corsa Competizione", RepairSafety.Reversible, 1, false, new[] { "Confirm ACC is closed", "Back up GameUserSettings.ini", "Remove active settings", "Allow ACC to regenerate settings" }),
        "acc-engine-config" => Simple("acc-engine-config-reset", "Reset ACC engine configuration",
            "PitMedic will back up and remove Engine.ini so ACC can regenerate a clean Unreal Engine configuration.",
            "Assetto Corsa Competizione", RepairSafety.Reversible, 1, false, new[] { "Confirm ACC is closed", "Back up Engine.ini", "Remove active engine configuration", "Retest ACC" }),
        "acc-controls" => Simple("acc-controls-reset", "Reset ACC controller configuration",
            "PitMedic will preserve controls.json and remove the active copy so wheel/controller bindings can be rebuilt cleanly.",
            "Assetto Corsa Competizione", RepairSafety.Significant, 1, true, new[] { "Confirm ACC is closed", "Back up controls.json", "Remove active controller config", "Remap controls after launch" }),
        "acc-ffb" => Simple("acc-ffb-reset", "Reset ACC force-feedback settings",
            "PitMedic will preserve ffbUserSettings.json and remove the active copy so ACC can regenerate force-feedback settings.",
            "Assetto Corsa Competizione", RepairSafety.Significant, 1, true, new[] { "Confirm ACC is closed", "Back up FFB settings", "Remove active FFB config", "Retest force feedback" }),
        "acc-trueforce" => ScopedConfigurationRepair.CreatePlan(GameKind.AssettoCorsaCompetizione, "acc-trueforce-disable"),

        "acc-control-presets" => Simple("acc-control-presets-reset", "Quarantine ACC control presets",
            "PitMedic will preserve the saved Customs\\Controls presets and move the active folder aside when an old preset is crashing the Controls menu.",
            "Assetto Corsa Competizione", RepairSafety.Significant, 1, true, new[] { "Confirm ACC is closed", "Back up saved control presets", "Move active preset folder aside", "Retest Controls menu" }),
        "acc-user-profile" => Simple("acc-profile-reset", "Reset ACC user configuration",
            "PitMedic will preserve ACC's Documents configuration and LocalAppData Saved\\Config, then move the active copies aside so clean settings are generated.",
            "Assetto Corsa Competizione", RepairSafety.Significant, 3, true, new[] { "Confirm ACC is closed", "Preserve user configuration", "Move active config aside", "Allow ACC to generate clean settings" }),
        "acc-steam-content" => Simple("acc-steam-verify", "Validate ACC game files",
            "PitMedic will ask Steam to verify Assetto Corsa Competizione and reacquire missing or damaged files.",
            "Assetto Corsa Competizione", RepairSafety.Reversible, 8, true, new[] { "Confirm ACC is closed", "Start Steam validation", "Keep Steam in the background", "Record validation launch" }, "805550"),

        "ams2-graphics-config" => Simple("ams2-graphics-reset", "Reset AMS2 graphics configuration",
            "PitMedic will preserve graphicsconfigdx11.xml and remove the active copy so Automobilista 2 can regenerate display settings.",
            "Automobilista 2", RepairSafety.Reversible, 1, false, new[] { "Confirm AMS2 is closed", "Back up graphics configuration", "Remove active graphicsconfigdx11.xml", "Allow AMS2 to regenerate it" }),
        "ams2-ffb-custom" => Simple("ams2-ffb-reset", "Reset AMS2 custom FFB file",
            "PitMedic will preserve ffb_custom_settings.txt and remove the active copy so a clean/default custom FFB state can be recreated.",
            "Automobilista 2", RepairSafety.Significant, 1, true, new[] { "Confirm AMS2 is closed", "Back up custom FFB file", "Remove active custom FFB file", "Retest FFB" }),
        "ams2-steam-content" => Simple("ams2-steam-verify", "Validate AMS2 game files",
            "PitMedic will ask Steam to verify Automobilista 2 and reacquire missing or damaged files.",
            "Automobilista 2", RepairSafety.Reversible, 8, true, new[] { "Confirm AMS2 is closed", "Start Steam validation", "Keep Steam in the background", "Record validation launch" }, "1066890"),

        _ => null
    };

    private static RepairPlan Simple(string id, string title, string summary, string game, RepairSafety safety,
        int minutes, bool approval, IReadOnlyList<string> steps, string steamAppId = "") => new()
    {
        Id = id,
        Title = title,
        Summary = summary,
        Game = game,
        Safety = safety,
        EstimatedMinutes = minutes,
        RequiresApproval = approval || minutes > 2,
        Steps = steps,
        SteamAppId = steamAppId,
        References = RepairKnowledgeBase.ReferencesForPlan(id)
    };

    private static RepairPlan? BuildLmuContentRepair(IReadOnlyList<string> affected)
    {
        var normalized = affected
            .Select(x => x.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar))
            .Where(IsSafeRelativeContentPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (normalized.Length == 0) return null;

        var estimate = Math.Clamp(6 + Math.Max(0, normalized.Length - 1) * 2, 6, 12);
        return new RepairPlan
        {
            Id = "lmu-targeted-content-reacquire",
            Title = "Replace damaged LMU content",
            Summary = "PitMedic will back up only the affected track/car packages, remove the damaged installed copies, then start Steam validation so clean copies are reacquired.",
            Game = "Le Mans Ultimate",
            Safety = RepairSafety.Reversible,
            EstimatedMinutes = estimate,
            RequiresApproval = true,
            SteamAppId = "2399420",
            AffectedContentRelativePaths = normalized,
            Steps = new[]
            {
                "Confirm Le Mans Ultimate is closed",
                "Copy affected content into a PitMedic recovery backup",
                "Remove the damaged installed content using a lock-tolerant cleanup",
                "Start Steam validation for Le Mans Ultimate",
                "Monitor until the affected content has been restored",
                "Keep the backup available for rollback"
            },
            References = RepairKnowledgeBase.ReferencesForPlan("lmu-targeted-content-reacquire")
        };
    }

    private static bool IsSafeRelativeContentPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains("..", StringComparison.Ordinal)) return false;
        var parts = path.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2
            && (parts[0].Equals("Locations", StringComparison.OrdinalIgnoreCase)
                || parts[0].Equals("Vehicles", StringComparison.OrdinalIgnoreCase))
            && parts[1].IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }
}
