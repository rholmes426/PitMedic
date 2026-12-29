using PitMedic.Models;

namespace PitMedic.Services;

public static class RepairKnowledgeBase
{
    private static RepairReference Ref(string title, string source, string url, string note, bool official = true) => new()
    {
        Title = title,
        Source = source,
        Url = url,
        Note = note,
        IsOfficial = official
    };

    public static IReadOnlyList<KnowledgeEntry> Entries { get; } = new[]
    {
        new KnowledgeEntry
        {
            Id = "iracing-racelab-overlay",
            Game = "iRacing",
            Issue = "Racelab overlay disappears while driving on a single monitor",
            Detection = "Racelab is running and the selected overlay is enabled, but it disappears over the driving window in Monitor mode.",
            RepairStrategy = "After approval PitMedic sets fullScreen and border to 0 in the Display section of rendererDX11Monitor.ini. Both flags must already be present. It keeps the window position, size, refresh rate and VR profiles intact.",
            Safety = "Ask first / reversible setting change with Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Racelab overlay disappears while driving on a single monitor", "Racelab", "https://docs.racelab.app/docs/first-steps/iracing/", "Confirm the selected overlay is enabled and visible in Racelab. Exclude off-screen placement and missing data.")
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-ipv6-service-start",
            Game = "iRacing",
            Issue = "IPv6 turns off after boot until the Helper Service restarts",
            Detection = "Windows has working IPv6 and restarting the iRacing Helper Service reliably makes the IPv6 switch work again after a cold boot.",
            RepairStrategy = "On a verified direct installation, PitMedic sets dependOnLanManWorkstation=1 in the installation core.ini under iRacingService. It preserves the original or records that it created the file. Restore removes a new file only if it is unchanged.",
            Safety = "Ask first / reversible setting change with Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("IPv6 turns off after boot until the Helper Service restarts", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000151024-using-ipv6-or-a-mix-of-ipv4-and-ipv6-", "Confirm that IPv6 works outside iRacing and compare the switch before and after a service restart.")
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-ipv6-farm-routing",
            Game = "iRacing",
            Issue = "Test IPv4 on one race server farm",
            Detection = "Use this when repeated comparisons in iRacing Connections show worse ping or loss on IPv6 for the same farm.",
            RepairStrategy = "PitMedic adds your selected farm to excludeIPv6OnFarms in the Misc section of Documents/iRacing/app.ini. Other entries and Windows network settings stay in place. Restore preserves newer settings before putting the backup back.",
            Safety = "Ask first / reversible setting change with Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Test IPv4 on one race server farm", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000151024-using-ipv6-or-a-mix-of-ipv4-and-ipv6-", "Confirm IPv6 is enabled in iRacing. Compare both protocols at similar times and loads.")
            }
        },
        new KnowledgeEntry
        {
            Id = "companion-logitech-ghub-settings-save",
            Game = "Windows",
            Issue = "Logitech G HUB forgets settings after sleep or restart",
            Detection = "G HUB opens and accepts changes, but the next session starts with your old settings.",
            RepairStrategy = "With G HUB and its agent closed, PitMedic records the identity and flags of settings.db and settings.backup in the current user’s LGHUB folder. It clears only Read-only and checks that the bytes stayed the same. Restore reapplies that bit on the same files.",
            Safety = "Ask first / reversible setting change with Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Logitech G HUB forgets settings after sleep or restart", "Logitech Support", "https://support.logi.com/hc/en-gb/articles/1500005396981-How-can-I-make-sure-my-G-HUB-Settings-are-saved", "Look for a read-only settings.db or settings.backup in %LOCALAPPDATA%/LGHUB.")
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-simhub-data-config",
            Game = "iRacing",
            Issue = "SimHub receives no iRacing shared-memory data",
            Detection = "The user selects the missing SimHub data symptom after checking SimHub configuration. An unrelated crash does not select this action.",
            RepairStrategy = "If SimHub fails at startup or uses excessive CPU, check 9.13.13 first. It addresses an issue with Newtonsoft.Json 13.0.1 and lowers iRacing data-read CPU use. Retest the same workload before touching the feed. With approval and iRacing, UI and updates closed, change only the existing irsdkEnableMem value from 0 to 1 under [Misc] in app.ini. Preserve encoding, comments, logging rate and UTF-8 preferences. Verify the setting and provide Restore. Retest a practice session with SimHub; file readback alone does not establish live telemetry. If telemetry works but the wrong LED profile loads on startup, check SimHub 9.13.10 and its 9.13.11 hotfix before changing the iRacing feed.",
            Safety = "Ask first / one-key configuration test / retained backup and Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("LED profile hotfix", "SimHub", "https://www.simhubdash.com/download-2/", "Version 9.13.10 was withdrawn after its LED profile selection regression."),
                Ref("SimHub game configuration", "SimHub developer", "https://github.com/SHWotever/SimHub/wiki/SimHub-Basics----Games-config-and-troubleshooting", "The developer documents memory telemetry in [Misc]. PitMedic changes only irsdkEnableMem and does not bundle the separate logging-rate or encoding choices.")
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-moza-simhub-udp-conflict",
            Game = "Automobilista 2",
            IsGuidanceOnly = true,
            Issue = "MOZA or SimHub telemetry missing while force feedback works",
            Detection = "Choose the AMS2 telemetry check in Repair Tools while the game and telemetry apps are running. PitMedic reads the local IPv4 and IPv6 UDP 5606 listener tables and best-effort process labels; occupancy alone does not prove a conflict.",
            RepairStrategy = "Compare the game telemetry configuration and intended listener with the snapshot. MOZA documents Project CARS 2 shared memory and UDP protocol, with UDP frequency 1. If SimHub already receives data, use the documented forwarding procedure to a distinct local port; do not copy example ports blindly. Retest the dash or LEDs. PitMedic does not edit telemetry settings, send packets, stop apps or change the firewall.",
            Safety = "Local read-only, user-requested snapshot / no automatic repair",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("AMS2 telemetry setup", "MOZA Support", "https://support.mozaracing.com/en/support/solutions/articles/70000628772-automobilista-2-ams2-", "Force feedback and game telemetry have separate configuration requirements."),
                Ref("Telemetry port conflicts", "MOZA Support", "https://support.mozaracing.com/en/support/solutions/articles/70000628623-the-game-plug-in-s-port-conflicts-with-the-telemetry-data-s-port", "Documents forwarding telemetry through SimHub and lists port 5606 for AMS2."),
                Ref("AMS2 UDP port", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/what-is-or-where-can-i-find-the-udp-port-number-for-the-game.35001/", "A Reiza staff answer confirms port 5606; no successful user outcome is reported.")
            }
        },
        new KnowledgeEntry
        {
            Id = "companion-logitech-ghub-device-detection",
            Game = "Logitech G HUB",
            IsGuidanceOnly = true,
            Issue = "A supported device is detected by Windows but missing in G HUB",
            Detection = "Check that Windows recognizes the intended supported device, verify the connection and compatibility, and distinguish missing device recognition from a G HUB loading loop or settings persistence issue.",
            RepairStrategy = "Follow Logitech's device-discovery checks first. If the device remains missing, Logitech documents a backed-up default-settings database rebuild with a separate restoration procedure. This resets custom profiles and preferences; seek Logitech support if the backup cannot be verified, a firmware operation is active or the installed version is uncertain. PitMedic leaves the database untouched.",
            Safety = "Guidance only / no database reset, profile modification or firmware action",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Device does not appear in G HUB", "Logitech Support", "https://support.logi.com/hc/en-gb/articles/360036180213-Device-does-not-appear-in-G-HUB", "Documents connection and compatibility checks, a backed-up database rebuild at defaults, and restoration.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-integrity-check",
            Game = "Windows",
            IsGuidanceOnly = true,
            Issue = "Check Windows system file integrity",
            Detection = "Use Home, Windows repair tools to request system integrity verification when Windows components or multiple apps exhibit repeatable failures.",
            RepairStrategy = "With approval, run DISM ScanHealth to check the Windows component store and SFC verifyonly to check protected system files. Check both results before choosing a repair.",
            Safety = "Guidance only / administrator approval / verification",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Repair a Windows image", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/repair-a-windows-image", "Documents component store health checks."),
                Ref("System File Checker", "Microsoft Support", "https://support.microsoft.com/en-us/windows/experience/backup-recovery/using-system-file-checker-in-windows", "Documents Windows system file integrity checking.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-system-file-integrity",
            Game = "Windows",
            Issue = "Repair confirmed Windows component or system file corruption",
            Detection = "Request Windows system repair after reviewing a Windows integrity check or other corroborated evidence of component or protected-file corruption.",
            RepairStrategy = "After approval, execute DISM RestoreHealth followed by SFC scannow using the built-in Windows tools. Preserve their output and exit status, then restart if required and retest the original symptom.",
            Safety = "Ask first / system-wide Windows servicing / restart may be required",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("System File Checker", "Microsoft Support", "https://support.microsoft.com/en-us/windows/experience/backup-recovery/using-system-file-checker-in-windows", "Microsoft documents DISM followed by System File Checker for damaged Windows files.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-dns-cache-recovery",
            Game = "Windows",
            Issue = "Windows name resolution fails or uses a stale DNS cache",
            Detection = "Explicitly select DNS cache refresh in Windows repair tools if a service hostname fails to resolve and stale client-cache evidence is suspected.",
            RepairStrategy = "Request the built-in ipconfig DNS resolver-cache refresh with approval. Record result, then retry the same hostname or service. DNS servers, adapters and security configuration stay intact.",
            Safety = "Ask first / transient Windows resolver cache",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("ipconfig", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/ipconfig", "Documents flushing the Windows client resolver cache."),
                Ref("Troubleshooting DNS clients", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows-server/networking/dns/troubleshoot/troubleshoot-dns-client", "Distinguishes DNS cache from DNS server and network connectivity failures.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-audio-service-recovery",
            Game = "Windows",
            Issue = "Windows audio services are stopped",
            Detection = "Windows & Network Health can confirm that an automatic Windows Audio or Windows Audio Endpoint Builder service stays stopped across background checks. If audio is missing, review the recommended recovery.",
            RepairStrategy = "Check both service states and start only stopped, enabled services after approval. Verify both return to Running. If both were running, check the playback device and volume mixer.",
            Safety = "Ask first / fixed service names / startup configuration unchanged",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Resolved Bluetooth hands-free calling issue", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows/release-health/resolved-issues-windows-11-24h2", "The December 11 update or later resolves the documented HFP calling symptom; check exact build and update history."),
                Ref("Fix audio after a Windows update", "Microsoft Support", "https://support.microsoft.com/en-us/windows/hardware/audio/fix-audio-stops-working-after-a-windows-update-in-windows", "Documents the role of Windows audio services and other causes of missing sound."),
                Ref("Fix app audio", "Microsoft Support", "https://support.microsoft.com/en-us/windows/hardware/audio/fix-app-audio-not-working-while-system-sounds-work-in-windows", "Explains app mixer, output selection and service checks.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-time-sync",
            Game = "Windows",
            Issue = "Incorrect Windows clock or time synchronization",
            Detection = "Request clock synchronization if the displayed clock is inaccurate or an affected app reports a time-related error.",
            RepairStrategy = "With approval request Windows time synchronization using its configured source, query the time-service status and review the actual clock. No time zone or time-server changes.",
            Safety = "Ask first / Windows system clock",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Windows Time Service tools", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows-server/networking/windows-time-service/windows-time-service-tools-and-settings", "Documents w32tm synchronization and status queries.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-network-health",
            Game = "Windows",
            IsGuidanceOnly = true,
            Issue = "Local Windows connection drops or IP and DNS configuration problems",
            Detection = "Silently sample Windows adapter link state, address, gateway, DNS configuration and local packet counters. Distinguish repeated configuration gaps from isolated readings, and save aggregate evidence with the last simulator session.",
            RepairStrategy = "For P-HPR or P-HPR GT CPU spikes, check iRacing 2027 Season 1 Patch 1 (2026.12.16.02) and retry the same session before changing haptic ownership or network settings. A packet warning alone cannot identify the cause. Review the evidence in Home or Last Session. Verify the intended adapter, router or DHCP, and DNS or VPN configuration according to the specific finding. No automatic reset or active probe.",
            Safety = "Guidance only / local read-only Windows network evidence",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Version and symptom checks", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000180148-2027-season-1-patch-1-release-notes-2026-12-16-02-", "For P-HPR or P-HPR GT CPU spikes, check iRacing 2027 Season 1 Patch 1 (2026.12.16.02) and retry the same session before changing haptic ownership or network settings. A packet warning alone cannot identify the cause."),
                Ref("Troubleshoot wireless connectivity", "Microsoft Learn", "https://learn.microsoft.com/en-us/troubleshoot/windows-client/networking/wireless-network-connectivity-issues-troubleshooting", "Collect local baseline evidence before resetting adapters."),
                Ref("Troubleshooting DNS clients", "Microsoft Learn", "https://learn.microsoft.com/windows-server/networking/dns/troubleshoot/troubleshoot-dns-client", "Distinguishes IP configuration, gateway and resolver problems.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-background-health",
            Game = "Windows",
            IsGuidanceOnly = true,
            Issue = "Recent Windows system events or stopped audio services",
            Detection = "Review selected provider and event IDs for filesystem corruption, storage retries, Windows hardware errors, display resets, Windows Update failure and repeated DNS timeouts. Confirm stopped automatic audio services across idle observations.",
            RepairStrategy = "On Windows 11 24H2, 25H2 or 26H2, check Update History for KB5127936 followed by KB5135566 or later failing with 0x800f081f. Event 20 alone is insufficient. Check for a later success and allow Windows Update to retry. If it still fails, review Microsoft’s current-version repair and restart requirements. Compare detected evidence with the current symptom and use the specific next step. The existing stopped-audio recovery can be approved when applicable; background monitoring does not launch repairs. For the specific Windows 11 24H2, 25H2 or 26H2 Bluetooth hands-free calling failure following KB5135566, check Update History for the December 11 KB5143899 fix or a later applicable cumulative update. Do not treat unrelated missing game sound or Windows 10 as this regression. Use supported Windows Update manually; PitMedic does not install or remove Windows updates.",
            Safety = "Guidance only / Windows service state and event metadata read locally",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Resolved Bluetooth hands-free calling issue", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows/release-health/resolved-issues-windows-11-24h2", "The December 11 update or later resolves the documented HFP calling symptom; check exact build and update history."),
                Ref("Version and symptom checks", "Microsoft", "https://learn.microsoft.com/en-gb/windows/release-health/status-windows-11-25h2", "On Windows 11 24H2, 25H2 or 26H2, check Update History for KB5127936 followed by KB5135566 or later failing with 0x800f081f. Event 20 alone is insufficient. Check for a later success and allow Windows Update to retry. If it still fails, review Microsoft’s current-version repair and restart requirements."),
                Ref("Troubleshoot storage errors", "Microsoft Learn", "https://learn.microsoft.com/en-us/troubleshoot/windows-server/backup-and-storage/troubleshoot-data-corruption-and-disk-errors", "Describes NTFS and storage I/O event evidence."),
                Ref("Query WHEA hardware error events", "Microsoft Learn", "https://learn.microsoft.com/en-us/windows-hardware/drivers/whea/querying-the-system-event-log-for-hardware-error-events", "Identifies the Windows hardware error provider.")
            }
        },
        new KnowledgeEntry
        {
            Id = "windows-thermal-limiting",
            Game = "Windows",
            IsGuidanceOnly = true,
            Issue = "CPU thermal headroom exhausted or GPU thermal slowdown",
            Detection = "Review the Thermal Report in the last completed simulator session. Valid Intel CPU distance-to-TjMax readings at zero or supported NVIDIA driver thermal-slowdown reason flags are recorded with sampling intervals.",
            RepairStrategy = "Review the result after the session. A thermal indication can correspond to reduced performance. Check the cooling system and hardware-specific guidance before repeating the workload.",
            Safety = "Guidance only / local read-only hardware sampling",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Intel processor temperature information", "Intel", "https://www.intel.com/content/www/us/en/support/articles/000005597/processors.html", "Explains the model-specific thermal junction limit and thermal control."),
                Ref("NVIDIA clock event reasons", "NVIDIA", "https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlClocksEventReasons.html", "Documents hardware and software thermal slowdown flags.")
            }
        },
        new KnowledgeEntry
        {
            Id = "rfactor2-shader-cache",
            Game = "rFactor 2",
            Issue = "rFactor 2 black track surfaces or rendering glitches",
            Detection = "Choose Rebuild shader and track caches in Repair Tools for repeatable graphical artifacts, such as black track surfaces, that may be related to the generated cache.",
            RepairStrategy = "With rFactor 2 and its tools closed, preserve and clear only recognized .rrshd and .cbash files in the corresponding cache directories. Relaunch to rebuild and retest the same track. Restore last backup is available.",
            Safety = "Ask first / backed up / first track load may take longer",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("rFactor 2 rendering troubleshooting", "Studio 397", "https://www.studio-397.com/category/news/release/page/6/", "Studio 397 documented clearing the Shaders and CBash cache directories for specific graphical artifacts in its DX11 release notes."),
                Ref("rFactor 2 shader and track cache formats", "Studio 397", "https://www.studio-397.com/2021/12/rfactor-2-new-build-available-now/", "The build notes identify the RRSHD and CBASH cache formats and describe pre-built caches.")
            }
        },
        new KnowledgeEntry
        {
            Id = "rfactor2-steam-content",
            Game = "rFactor 2",
            Issue = "rFactor 2 missing or damaged Steam game files",
            Detection = "Use Repair Tools → Verify Steam files on the rFactor 2 page when the game reports missing or unreadable installed content, or to check the base installation after a failed update.",
            RepairStrategy = "After approval and with rFactor 2 closed, hand a verification request to Steam for the rFactor 2 client. Steam checks its managed files and may download replacements. Wait for Steam Downloads to settle and retest.",
            Safety = "Ask first / Steam may replace modified managed files",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Verify integrity of game files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents file verification for missing game content and crashes."),
                Ref("rFactor 2 on Steam", "Studio 397", "https://store.steampowered.com/app/365960/", "Identifies the Steam client targeted by the verification request.")
            }
        },
        new KnowledgeEntry
        {
            Id = "rfactor2-trace-log",
            Game = "rFactor 2",
            Issue = "rFactor 2 crashes or exits unexpectedly",
            IsGuidanceOnly = true,
            Detection = "Use this guide for an unexpected rFactor 2 exit, especially one that repeats while loading the same car or track.",
            RepairStrategy = "Use Studio 397's trace logging options when more evidence is needed. Compare the saved trace with the exit time, Windows events and any crash dump. Test with known-good content to help isolate the failure.",
            Safety = "Guidance only / logging options are user-controlled",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Diagnosing issues using logging", "Studio 397", "https://docs.studio-397.com/pages/viewpage.action?pageId=86638877", "Documents the trace launch arguments, log location and crash reporting.")
            }
        },
        new KnowledgeEntry
        {
            Id = "ac-crewchief-spotter",
            Game = "Assetto Corsa",
            Issue = "Crew Chief is running but the spotter is silent",
            IsGuidanceOnly = true,
            Detection = "Use these checks when the original Assetto Corsa runs and Crew Chief does not report nearby cars.",
            RepairStrategy = "Select the original Assetto Corsa game in Crew Chief and start it. Use its own installation prompt if the module is missing. Check that CrewChiefEx is enabled in AC or Content Manager and test a stock race with AI opponents.",
            Safety = "Guidance only / manual activation in the simulator",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Original Assetto Corsa setup", "Crew Chief", "https://mr_belowski.gitlab.io/CrewChiefV4/GettingStarted_GameSpecific_AssettoCorsa.html", "The maintainer identifies the Python module and the game's activation step.")
            }
        },
        new KnowledgeEntry
        {
            Id = "ac-video-config",
            Game = "Assetto Corsa",
            Issue = "Original Assetto Corsa display configuration recovery",
            Detection = "An exact current-session video.ini failure, or an explicit display-symptom selection in Repair Tools. Normal INI dumps and generic crashes do not select this repair.",
            RepairStrategy = "After consent and with the simulator, launcher and Content Manager closed, preserve only Documents/Assetto Corsa/cfg/video.ini and remove its active copy. Let AC rebuild display settings. Retest a stock car and track; Restore last backup preserves the new configuration before restoring the original.",
            Safety = "Ask first / display settings reset / retained backup and Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Assetto Corsa graphics settings recovery", "OverTake community", "https://www.overtake.gg/threads/assetto-corsa-gfx-pp-settings.121820/", "A first-hand outcome confirms regeneration of the user video.ini. Community evidence, not a vendor or local gameplay-success claim.", false),
                Ref("Original AC video settings location", "Assetto Corsa Steam Community", "https://steamcommunity.com/app/244210/discussions/0/4853280859653327951/", "Documents/Assetto Corsa/cfg/video.ini is the user display file, separate from installation defaults.", false)
            }
        },
        new KnowledgeEntry
        {
            Id = "ac-controls-config",
            Game = "Assetto Corsa",
            Issue = "Original Assetto Corsa wheel or pedals do not respond in a race",
            Detection = "An exact current-session controls.ini failure, or an explicit controls-symptom selection in Repair Tools. Missing inputs alone do not establish damaged settings.",
            RepairStrategy = "After consent and with the simulator, launcher and Content Manager closed, preserve only Documents/Assetto Corsa/cfg/controls.ini and remove its active copy. Remap and recalibrate in AC or Content Manager, retest, and use Restore last backup if ineffective. Saved controller presets, car setups, mods and other configuration files are preserved.",
            Safety = "Ask first / active bindings and calibration reset / retained backup and Restore",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Inputs work in settings but not in race", "Assetto Corsa Steam Community", "https://steamcommunity.com/app/244210/discussions/0/2263564102386178208/", "The original reporter confirms controls.ini regeneration followed by manual reassignment restored input. Community evidence; device-specific behavior still needs an in-game retest.", false),
                Ref("Wheel detected but not working while driving", "Assetto Corsa Steam Community", "https://steamcommunity.com/app/244210/discussions/0/523897277919045091/", "Independent users discuss controls.ini recovery and explicit manual reassignment, with broader mixed steps kept outside PitMedic's action.", false)
            }
        },
        new KnowledgeEntry
        {
            Id = "ac-steam-content",
            Game = "Assetto Corsa",
            Issue = "Original Assetto Corsa installed game-file verification",
            Detection = "The user selects original Assetto Corsa game-file verification in Repair Tools. A generic mod error or clean launcher exit does not automatically start it.",
            RepairStrategy = "With approval, start Steam validation for app 244210 after closing AC, its launcher and Content Manager. Steam checks packaged stock files. Wait for downloads and test a stock car and track. Steam may replace modified stock files; preserve those separately first. Third-party mods, CSP and Content Manager are not reinstalled or repaired.",
            Safety = "Ask first / Steam may replace modified stock files / wait for downloads and retest",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Verify integrity of game files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents checking installed game files; starting verification is not proof that the game is fixed.")
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-controller-config",
            Game = "Le Mans Ultimate",
            Issue = "Wheel, pedal or button configuration no longer works",
            Detection = "The user selects the matching controls symptom in Repair Tools. A crash or missing optional file alone does not trigger this reset.",
            RepairStrategy = "LMU 1.5.0.2 addresses repeated force feedback pauses during device reinitialization and specific replay and HUD crashes. Retest with unchanged bindings first. A persistent disconnect needs separate checks. With explicit consent, preserve and remove only direct input.json, current controls.json, keyboard.json and gamepad.json beneath UserData/player. Let LMU regenerate them, retest input, and use Restore last backup if needed. When input still works but force feedback drops out, first try the in-game Reset FFB command in practice.",
            Safety = "Ask first / bindings may need remapping / retained backup",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Version and symptom checks", "Studio 397", "https://guide.lemansultimate.com/hc/en-gb/articles/18781792530447-v1-5-0-2-Update-5-Hotfix-2", "LMU 1.5.0.2 addresses repeated force feedback pauses during device reinitialization and specific replay and HUD crashes. Retest with unchanged bindings first. A persistent disconnect needs separate checks."),
                Ref("Troubleshooting force feedback", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/15769340918927-Troubleshooting-Force-Feedback-FFB", "Describes the assignable Reset FFB command."),
                Ref("Controller recovery", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13260585473551-Common-Fixes", "Official guidance names the exact four controller files. PitMedic preserves them before resetting.")
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-socket-connection",
            Game = "iRacing",
            Issue = "Connection Error 10057, 10035 or 10054",
            Detection = "An exact supported socket error in current evidence, or the user selecting that symptom in Repair Tools.",
            RepairStrategy = "For trouble confined to one region, compare IPv4 and IPv6 in Connections on the same farm several times. A socket reset cannot diagnose route quality. With iRacing and updates closed, preserve core.ini and change only the existing connect_sockets value from 0 to 1 in [Communications]. Verify the edit, retry the same connection, and offer Restore last backup if ineffective.",
            Safety = "Ask first / one-key A/B test / retained backup",
            Signatures = new[] { "PitMedic diagnostic signature: socket-connection-error" },
            References = new[]
            {
                Ref("Version and symptom checks", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000151024-using-ipv6-or-a-mix-of-ipv4-and-ipv6-", "For trouble confined to one region, compare IPv4 and IPv6 in Connections on the same farm several times. A socket reset cannot diagnose route quality."),
                Ref("Error 10057, Error 10035 and Error 10054", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000156152-error-10057-error-10035-and-error-10054", "Official support documents connect_sockets=1 under [Communications] in core.ini.")
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-spotter-loading-error-63",
            Game = "iRacing",
            Issue = "Loading Error 63 while loading a spotter sound",
            Detection = "Exact Loading Error 63 in a current iRacing log or supported loading dialog, or the user selecting that error in Repair Tools.",
            RepairStrategy = "With explicit consent, preserve app.ini and remove only its active copy so iRacing can regenerate it. Application preferences may reset. Setups, paints, replays and spotter packages remain in place. Retest and use Restore last backup if ineffective.",
            Safety = "Ask first / application preferences may reset / retained backup",
            Signatures = new[] { "PitMedic diagnostic signature: loading-error-63" },
            References = new[]
            {
                Ref("Loading Error 63", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000156684-loading-error-63", "Official support associates Error 63 with spotter sounds and documents backed-up app.ini regeneration.")
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-content-corruption",
            Game = "Le Mans Ultimate",
            Issue = "Installed track or vehicle content cannot be read/decompressed",
            Detection = "MAS decompression, missing mesh/scene, or affected Installed\\Locations / Installed\\Vehicles package references near the failure.",
            RepairStrategy = "Back up only affected content, remove the installed copy, then use Steam validation to reacquire clean content.",
            Safety = "Reversible / approval required when expected over two minutes",
            Signatures = new[] { "Error decompressing file", "Error loading mesh file", "Error initializing scene file", "CUBE error loading scene file" },
            References = new[]
            {
                Ref("Common Fixes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13260585473551-Common-Fixes", "Official guidance starts with Steam file verification for game issues."),
                Ref("Game Launching Error - targeted track replacement", "Le Mans Ultimate Community", "https://community.lemansultimate.com/index.php?threads/crash-game-launching-error.3785/", "Studio 397 community moderator guidance recommends deleting affected track content then verifying files."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-shader-cache",
            Game = "Le Mans Ultimate",
            Issue = "Stale/corrupt shader cache or loading failure",
            Detection = "Loading failures around track/car initialization without package corruption; repeated shader/cache errors or known 48% load behavior.",
            RepairStrategy = "Back up then clear UserData\\Log\\Shaders\\dynamic.cache; optionally clear vendor DX shader cache only when the evidence supports it.",
            Safety = "Automatic/reversible for LMU dynamic.cache; vendor cache requires confirmation",
            Signatures = new[] { "shader", "dynamic.cache", "48%" },
            References = new[]
            {
                Ref("Common Fixes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13260585473551-Common-Fixes", "Official LMU guidance recommends clearing dynamic.cache for crashes."),
                Ref("48% loading fixes", "Le Mans Ultimate Community", "https://community.lemansultimate.com/index.php?threads/i-cant-connect-to-any-multiplayer-server.3023/", "Community moderator guidance also lists dynamic.cache and NVIDIA DX cache cleanup."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-startup-config",
            Game = "Le Mans Ultimate",
            Issue = "Startup / black-screen / early initialization failure",
            Detection = "LMU fails to read the active config_dx11.ini during graphics initialization.",
            RepairStrategy = "With approval PitMedic preserves only UserData/config_dx11.ini and lets LMU regenerate it. A competing name blocks the change. Restore preserves newer settings.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "CEF", "Config_DX11", "dx11_config", "black screen" },
            References = new[]
            {
                Ref("Common Fixes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13260585473551-Common-Fixes", "Official guidance recommends deleting the DX11 config on launch crashes."),
                Ref("Instant crash after start", "Le Mans Ultimate Community", "https://community.lemansultimate.com/index.php?threads/crash-the-game-instantly-crashes-after-start.8664/", "Moderator guidance includes DX11 config, CEF mode and sound config recovery."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-plugin-conflict",
            Game = "Le Mans Ultimate",
            Issue = "Third-party plugin conflict",
            Detection = "Current plugin-specific failure evidence, or an explicit plugin-isolation request. An ordinary plugin name alone is insufficient.",
            RepairStrategy = "In PitMedic 1.0.0.15, approval-gated isolation backs up CustomPluginVariables.JSON, changes only immediate numeric enabled switches on top-level DLL entries from 1 to 0, and verifies the result. The intentional leading space is preserved; nested options and already-disabled entries stay unchanged. Restore preserves newer settings before recovering the original. Current Simucube Tuner uses LMU shared memory without the old sc-le-mans-ultimate-plugin-x64.dll. Simucube describes removing that exact legacy DLL as optional; this does not establish a crash cause. Verify installed versions and other integrations before considering manual removal; PitMedic does not remove this DLL.",
            Safety = "Ask first / overlays and telemetry temporarily stop / verified backup and Restore",
            Signatures = new[] { "CustomPluginVariables", "plugin" },
            References = new[]
            {
                Ref("LMU support in Simucube Tuner", "Simucube Online Guide", "https://docs.simucube.com/TunerSoftware/games/LMU.html", "Current Tuner does not need the obsolete LMU DLL; removal is optional, not a demonstrated crash repair."),
                Ref("Common Fixes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13260585473551-Common-Fixes", "Official guidance says some plugins cause crashes and describes disabling them."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-overlay-conflict",
            Game = "Le Mans Ultimate",
            Issue = "Overlay / hook / tuning software conflict",
            Detection = "LMU loading crash while MSI Afterburner / RivaTuner or similar hook software is running, especially when no stronger content fault exists.",
            RepairStrategy = "Offer to close only the implicated background process for the next LMU launch; do not uninstall or modify overclock settings automatically.",
            Safety = "Reversible / one-click",
            Signatures = new[] { "MSIAfterburner", "RTSS", "RivaTuner" },
            References = new[]
            {
                Ref("Known Issues report", "LMU Reddit community", "https://www.reddit.com/r/LeMansUltimateWEC/comments/1avgqin/", "Early known-issues guidance reported MSI Afterburner/RivaTuner performance problems.", false),
                Ref("LMU crash after 100% loading", "LMU Reddit community", "https://www.reddit.com/r/LeMans_Ultimate/comments/1ryal47/lmu_crashing_after_100_loading/", "A 2026 user report identified Afterburner/RivaTuner as the cause of a loading crash.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-ghub-conflict",
            Game = "Le Mans Ultimate",
            Issue = "Logitech G Hub compatibility/version issue",
            Detection = "LMU launch failure with G Hub running and no stronger signature; only suggest when installed version/state is known.",
            RepairStrategy = "Offer to close G Hub for a controlled retest or direct the user to update it; never silently update third-party software.",
            Safety = "Ask first / community-derived",
            Signatures = new[] { "lghub", "Logitech G HUB" },
            References = new[]
            {
                Ref("Black-screen crash solved by G Hub update", "LMU Reddit community", "https://www.reddit.com/r/LeMansUltimateWEC/comments/1vdpwc2/cant_fix_crashing_issue/", "Recent community report says an outdated G Hub installation caused LMU startup crashes.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-memory-allocation",
            Game = "Le Mans Ultimate",
            Issue = "Virtual memory / page-file allocation failure",
            Detection = "Trace contains 'Failed to allocate a section of memory' or Windows commit pressure is exhausted near the failure.",
            RepairStrategy = "Measure installed RAM and current Windows page-file/commit configuration. Offer a page-file correction only with explicit approval because it changes a Windows system setting and may require restart.",
            Safety = "Significant / always ask",
            Signatures = new[] { "Failed to allocate a section of memory", "out of memory", "allocation" },
            References = new[]
            {
                Ref("Known Issues and Common Fixes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/", "Current official guidance says a too-small Windows page file can cause LMU memory allocation failures, particularly on systems with less RAM."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-eac",
            Game = "Le Mans Ultimate",
            Issue = "Easy Anti-Cheat installation/startup failure",
            Detection = "LMU trace or launch state reports Easy Anti-Cheat/EAC missing, failed, or not installed.",
            RepairStrategy = "Run LMU's included EasyAntiCheat install/reinstall batch file while the simulator is closed.",
            Safety = "Significant / ask first",
            Signatures = new[] { "Easy Anti-Cheat", "EasyAntiCheat", "EAC", "not installed" },
            References = new[]
            {
                Ref("How do I uninstall or reinstall Easy Anti-Cheat?", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/14524562770447-How-do-I-uninstall-or-reinstall-Easy-Anti-Cheat", "Official LMU support says EAC can be reinstalled using the batch files included in the game's EasyAntiCheat folder."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-reshade-runtime",
            Game = "Le Mans Ultimate",
            Issue = "Unsupported ReShade/custom runtime prevents launch",
            Detection = "Early launch failure or 0xc000007b plus ReShade/custom graphics runtime files in the LMU application directory.",
            RepairStrategy = "Create a recovery backup and temporarily disable only the detected ReShade/custom runtime files, then retest. Never delete them without a recovery copy.",
            Safety = "Reversible / ask first",
            Signatures = new[] { "0xc000007b", "ReShade", "dxgi.dll", "d3d11.dll" },
            References = new[]
            {
                Ref("Known Issues and Advice", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/", "Current official guidance states ReShade is unsupported and can prevent LMU from launching; 0xc000007b can be caused by incompatible local runtime files."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-online-clock-eac",
            Game = "Le Mans Ultimate",
            Issue = "Unable to join online sessions",
            Detection = "RaceControl connection/join failure without local loading crash; compare Windows time settings and EAC launch state.",
            RepairStrategy = "For online warping or phantom collisions, check Studio 397's network updates before changing local settings. Released 1.4.2 and 1.4.2.1 notes cover specific crashes and team-event synchronization; they do not establish a remedy for every warping or phantom-collision report. Validate automatic Windows time/time-zone and detect EAC launch path; targeted content verification is a later step.",
            Safety = "Diagnostic first; changes require confirmation",
            Signatures = new[] { "join", "RaceControl", "Easy Anti-Cheat", "EAC" },
            References = new[]
            {
                Ref("Connection Issues", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/13192678574095-Connection-Issues", "Official guidance identifies incorrect Windows date/time as a common connection cause and describes file/EAC checks."),
                Ref("September 2026 network update", "Studio 397", "https://lemansultimate.com/community-update-september-2026/", "Vendor acknowledges online collision issues and describes planned network work. Check subsequent release notes for availability."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-helper-service",
            Game = "iRacing",
            Issue = "iRacing Helper Service stopped / UI cannot launch",
            Detection = "The iRacing UI cannot reach the registered Helper Service after updates have finished.",
            RepairStrategy = "PitMedic checks the machine service and verifies the stop and start states. An explicit restart can start a stopped service. If cleanup fails, check Windows Services before continuing.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "Not In Service", "iRacing.com Helper Service", "iRacingService" },
            References = new[]
            {
                Ref("System Not in Service", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000133527-what-does-system-not-in-service-indicate-", "Official support says the helper service should run automatically and can be started manually."),
                Ref("Quick Troubleshooting Launching the iRacing UI", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000162469", "Official first step is restarting the iRacing service."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-ui-cache",
            Game = "iRacing",
            Issue = "iRacing UI black/white screen, frozen UI, or stale Electron cache",
            Detection = "The iRacing UI shows a persistent blank page or stale content after a restart.",
            RepairStrategy = "After approval PitMedic backs up the selected UI cache and verifies service recovery. A service that was stopped stays stopped. Restore is separate from a service restart.",
            Safety = "Ask first / verify scope and retest",
            // The logger/process name alone is not evidence of a UI failure.
            Signatures = new[] { "white screen", "black screen", "UI cache" },
            References = new[]
            {
                Ref("Quick Troubleshooting Launching the iRacing UI", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000162469", "Official support recommends deleting the local iracing-electron cache after restarting the service."),
                Ref("UI freeze after update", "iRacing Reddit community", "https://www.reddit.com/r/iRacing/comments/1u22vpd/game_crashing_on_settings_or_quitting/", "Users reported UI-cache cleanup and graphics settings as workarounds during a 2026 regression.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-ui-safe",
            Game = "iRacing",
            Issue = "iRacing UI stuck on Welcome to iRacing",
            Detection = "The exact Welcome-screen symptom with an existing unambiguous UISafe setting, or the corresponding Repair Tools request.",
            RepairStrategy = "In PitMedic 1.0.0.15, with the UI, simulator and updater closed and approval granted, change only the existing UISafe value from 1 to 0 under [Graphics DX11] in app.ini. Preserve encoding, comments and other sections, verify the edit and offer Restore.",
            Safety = "Ask first / one existing setting / retained backup and Restore",
            Signatures = new[] { "Welcome to iRacing", "UISafe" },
            References = new[]
            {
                Ref("iRacing UI crashing or stuck on Welcome to iRacing", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000178873-iracing-ui-crashing-or-stuck-on-welcome-to-iracing-", "Official 2026 support guidance specifies UISafe=0 in Documents\\iRacing\\app.ini."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-eac-error73",
            Game = "iRacing",
            Issue = "Easy Anti-Cheat Error 73 / anti-cheat installation failure",
            Detection = "Error 73 or explicit EAC/EOS anti-cheat failure near simulator startup.",
            RepairStrategy = "Run the supported EOS Easy Anti-Cheat uninstall/reinstall/repair workflow, then verify the sim installation path is unique.",
            Safety = "Significant / always ask",
            Signatures = new[] { "Error 73", "Easy Anti-Cheat", "EOS" },
            References = new[]
            {
                Ref("Error 73 Fatal Error Detected", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000173542-error-73-fatal-error-detected", "Official guidance says to reinstall the EOS version of EAC and check for multiple iRacing installs."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-update-verification",
            Game = "iRacing",
            Issue = "Update verification failure",
            Detection = "A fresh verification failure is reported after the iRacing updater has closed and its 30-second settling period has ended. Transient verification checks during an active update are not repair findings.",
            RepairStrategy = "Let any running update finish first. If verification still fails, back up and reset version_system.txt and the downloads cache, then restart the updater. PitMedic blocks iRacing repairs while an update is active; CDN/network changes remain advisory.",
            Safety = "Reversible / one-click for local files",
            Signatures = new[] { "Verification Failure", "version_system.txt", "downloads" },
            References = new[]
            {
                Ref("Verification Failure Error while Updating", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000155062-verification-failure-error-while-updating", "Official support documents renaming version_system.txt and clearing downloads."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-content-corruption",
            Game = "iRacing",
            Issue = "Corrupt/missing vehicle content",
            Detection = "Specific car data fails in the UI/3D viewer while other content works.",
            RepairStrategy = "Back up then remove only the affected car content and let iRacing redownload it; broader cars.dat reset only when multiple vehicles are affected.",
            Safety = "Reversible / one-click",
            Signatures = new[] { "car data", "3D model", "cars.dat" },
            References = new[]
            {
                Ref("Quick Troubleshooting Guide Customizing Vehicles", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000162487-quick-troubleshooting-guide-customizing-vehicles", "Official support recommends redownloading a specific car folder when its data is corrupt."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-could-not-find-sim",
            Game = "iRacing",
            Issue = "Could not find sim",
            Detection = "UI reports Could not find sim; correlate VR/OpenXR Toolkit, duplicate installations, OneDrive Documents path, and Windows UTF-8 beta setting.",
            RepairStrategy = "Detect the conflicting condition first; offer only targeted corrective actions. Do not broadly move Documents or uninstall software without approval.",
            Safety = "Diagnostic / ask first",
            Signatures = new[] { "Could not find sim", "OpenXR Toolkit", "OneDrive" },
            References = new[]
            {
                Ref("Could not find sim error message", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000168994--could-not-find-sim-error-message", "Official support lists OpenXR Toolkit, duplicate installs, OneDrive Documents and Windows UTF-8 beta mode as known causes."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-content-file-locked",
            Game = "iRacing",
            Issue = "Steam Content File Locked during iRacing update",
            Detection = "Steam reports Content File Locked during an iRacing update. Wait until the updater is idle.",
            RepairStrategy = "For a verified Steam installation PitMedic checks the registered service, requests verification with approval and restores the prior running state even if the request is cancelled. A failed restart needs immediate attention.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "Content File Locked", "Helper Service" },
            References = new[]
            {
                Ref("Steam accounts getting Content File Locked error", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000167301-steam-accounts-getting-content-file-locked-error", "Official support's first action is stopping the iRacing Helper Service before retrying the Steam update."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-missing-file-privileges",
            Game = "iRacing",
            Issue = "Steam Missing File Privileges during an iRacing update",
            Detection = "Steam shows Missing File Privileges while updating iRacing.",
            RepairStrategy = "Check Steam library access, free space and security software history. PitMedic leaves the service alone for a permissions message.",
            Safety = "Guidance only / manual checks",
            IsGuidanceOnly = true,
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Steam accounts getting Content File Locked error", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000167301-steam-accounts-getting-content-file-locked-error", "iRacing officially documents stopping its Helper Service when that process prevents Steam from updating installed files."),
                Ref("Steam Missing file privileges", "iRacing Reddit community", "https://www.reddit.com/r/iRacing/comments/12domdi/steam_missing_file_privileges/", "Multiple iRacing users confirmed across later updates that closing the iRacing Helper process resolved this specific Steam error.", false),
            }
        },

        new KnowledgeEntry
        {
            Id = "iracing-track-loading-errors",
            Game = "iRacing",
            Issue = "Loading Error 49 / 61 / 62 / 72 and damaged track content",
            Detection = "Start with the exact error number, track and installation type. Keep the message that names the track.",
            RepairStrategy = "On a verified direct install, Errors 61, 62 or 72 can isolate one track named by the failure after approval. Restore keeps any replacement. Error 49 can request Steam verification on a verified Steam installation. Shared indexes stay in place.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "Loading Error 49", "Loading Error 61", "Loading Error 62", "Loading Error 72", "tracks.dat", "version.txt" },
            References = new[]
            {
                Ref("Loading Error 77", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000147702-loading-error-77", "Official guidance recommends reacquiring the affected track or car. PitMedic 1.0.0.12 uses only a uniquely identified target; ambiguous evidence never selects a folder."),
                Ref("Loading Error 61", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000133597-loading-error-61", "Official guidance identifies damaged track files and recommends redownloading the affected track, then resetting tracks.dat/version.txt if needed."),
                Ref("Loading Error 62", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000159866-loading-error-62", "Official guidance uses the same targeted track redownload and metadata reset workflow."),
                Ref("Loading Error 49 for Steam accounts", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000173881-loading-error-49-for-steam-accounts", "Official Steam guidance recommends file validation and deleting tracks.dat."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-car-loading-errors",
            Game = "iRacing",
            Issue = "Loading Error 22 / 71 and damaged car content",
            Detection = "Check whether the failure names one car or occurs only when joining a particular field.",
            RepairStrategy = "A direct-install Error 22 can isolate one specific car with approval and Restore. Error 71 needs independent evidence of session cars and pace-car requirements. PitMedic leaves those files and the shared indexes in place.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "Loading Error 22", "Loading Error 71", "cars.dat", "car data" },
            References = new[]
            {
                Ref("Loading Error 77", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000147702-loading-error-77", "Official guidance recommends reacquiring the affected track or car. PitMedic 1.0.0.12 uses only a uniquely identified target; ambiguous evidence never selects a folder."),
                Ref("Loading Error 22", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000133596-loading-error-22", "Official guidance says the error usually indicates a bad car file and recommends redownloading the affected car, then resetting cars.dat/version.txt if necessary."),
                Ref("Loading Error 71", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000133592-loading-error-71", "Official guidance identifies out-of-date/corrupt car content and describes removing affected car data and car metadata."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-loading-error-3",
            Game = "iRacing",
            Issue = "Loading Error 3 / damaged user configuration",
            Detection = "Loading Error 3 can involve an incompatible car and track, incomplete content or profile settings.",
            RepairStrategy = "Only a complete Loading Error 3 can offer the last-resort profile move. Confirm the simpler checks failed before continuing. Restore keeps any regenerated folder separately.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "Loading Error 3", "Documents\\iRacing", "iRacing.old" },
            References = new[]
            {
                Ref("Loading Error 3", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000154681-loading-error-3", "Official support lists damaged car/track data and a damaged Documents\\iRacing profile as possible causes; its final configuration-reset step is to rename the current Documents\\iRacing folder so a clean one is generated."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-trueforce-stale-state",
            Game = "iRacing",
            Issue = "iRacing is already running / simulator failed to close",
            Detection = "iRacing reports the simulator is already running or a stale simulator process remains after exit.",
            RepairStrategy = "Back up app.ini and disable both TrueForce and Logitech hardware-lighting integrations, matching iRacing's documented workarounds for simulator shutdown/stale-process conflicts.",
            Safety = "Reversible / ask first because a stale simulator process may be closed",
            Signatures = new[] { "iRacing is already running", "sim is already running", "trueForceEnabled", "enableLogitechLED", "Please close the simulator" },
            References = new[]
            {
                Ref("iRacing is already running message", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000163228--iracing-is-already-running-message", "Official support documents a Logitech G HUB TrueForce conflict and the trueForceEnabled=0 workaround."),
                Ref("Please close the simulator if you wish to launch a new session", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000149330-please-close-the-simulator-if-you-wish-to-launch-a-new-session", "Official support also documents Logitech hardware lighting as a shutdown conflict and recommends enableLogitechLED=0."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-compatibility-flags",
            Game = "iRacing",
            Issue = "Failed CreateProcessAsUser / incompatible Windows compatibility override",
            Detection = "Launch log reports CreateProcessAsUser failure or Windows compatibility mode/admin override is applied to iRacing executables.",
            RepairStrategy = "Back up AppCompat registry values and remove only Run-as-administrator/legacy Windows compatibility tokens for iRacing executables.",
            Safety = "Reversible / one-click",
            Signatures = new[] { "CreateProcessAsUser", "compatibility mode", "RUNASADMIN" },
            References = new[]
            {
                Ref("Failed CreateProcessAsUser error", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000162005-failed-createprocessasuser-error", "Official guidance recommends removing the Run as administrator compatibility setting from iRacingSim64DX11.exe."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-updater-autoinstall",
            Game = "iRacing",
            Issue = "Updater stuck waiting for iRacingService",
            Detection = "Updater log/UI reports Waiting for iRacingService while downloaded update files are ready to install.",
            RepairStrategy = "Launch iRacingUpdater with the supported -autoinstall parameter; if that fails, clear the downloads cache through the separate update-reset playbook.",
            Safety = "Automatic / short",
            Signatures = new[] { "Waiting for iRacingService", "-autoinstall" },
            References = new[]
            {
                Ref("Waiting for iRacingService when Downloading Updates", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000176612-waiting-for-iracingservice-when-downloading-updates", "Official support documents running iRacingUpdater -autoinstall or clearing the downloads folder."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-digital-signature",
            Game = "iRacing",
            Issue = "Digital Signature Failed during update/startup",
            Detection = "iRacing reports Digital Signature Failed while the UI/updater is involved.",
            RepairStrategy = "Close the affected UI/updater state if necessary and launch iRacingUpdater.exe directly.",
            Safety = "Automatic / short",
            Signatures = new[] { "Digital Signature Failed", "iRacingUpdater.exe" },
            References = new[]
            {
                Ref("Digital Signature Check", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000141082-digital-signature-check", "Official support says to close the UI/updater and launch iRacingUpdater.exe directly for Digital Signature Failed."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-windows-integrity",
            Game = "iRacing",
            Issue = "Repeated 0xc0000005 / Windows application access-violation failure",
            Detection = "Windows/iRacing records a repeatable application fault or 0xc0000005 without a more specific content, driver, thermal, or service signature.",
            RepairStrategy = "With explicit approval, run DISM /RestoreHealth followed by sfc /scannow. Driver reinstall, RAM testing, and full iRacing reinstall remain separate/manual because they are broader actions.",
            Safety = "Significant / always ask / often over two minutes",
            Signatures = new[] { "0xc0000005", "Access Violation", "Application fault" },
            References = new[]
            {
                Ref("iRacingSim64DX11.exe Application Error 0xc0000005", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000178953-iracingsim64dx11-exe-application-error-0xc0000005-", "Current official guidance starts with Windows updates, DISM /RestoreHealth and sfc /scannow, then recommends RAM/graphics-driver checks and reinstall if needed."),
            }
        },

        new KnowledgeEntry
        {
            Id = "iracing-renderer-config",
            Game = "iRacing",
            Issue = "Graphics configuration / renderer settings corruption",
            Detection = "A current failing line names exactly one Monitor, OpenXR, OpenVR or Oculus renderer INI, or the user explicitly chooses that mode in Repair Tools.",
            RepairStrategy = "If only a Racelab overlay disappears, check that it is enabled, visible and running. On a single monitor try borderless windowed mode and relaunch before resetting the renderer. In PitMedic 1.0.0.15, preserve and regenerate only the selected rendererDX11Monitor.ini, rendererDX11OpenXR.ini, rendererDX11OpenVR.ini or rendererDX11Oculus.ini. Unknown or ambiguous modes do not select a reset. Other modes, the legacy rendererDX11.ini and wildcard-matching user copies are preserved; Restore is available.",
            Safety = "Ask first / selected mode preferences may reset / verified backup and Restore",
            Signatures = new[] { "rendererDX11", "Graphics Config" },
            References = new[]
            {
                Ref("Version and symptom checks", "Racelab", "https://docs.racelab.app/docs/first-steps/iracing/", "If only a Racelab overlay disappears, check that it is enabled, visible and running. On a single monitor try borderless windowed mode and relaunch before resetting the renderer."),
                Ref("Graphics Config crash discussion", "iRacing Reddit community", "https://www.reddit.com/r/iRacing/comments/1lb3obu/", "Community troubleshooting commonly regenerates rendererDX11 files; treat as corroboration until a matching official article is available.", false),
                Ref("Crash report collection", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000133598-how-to-get-a-crash-report-to-submit-to-iracing", "Official support confirms Documents\\iRacing crash logs and Windows Application events are key evidence for simulator crashes."),
                Ref("2026 Season 4 Hotfix 1", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000179637-2026-season-4-hotfix-1-release-notes-2026-09-11-01-", "Official fixes for minimize and replay-control crashes; check version and symptoms before resetting graphics."),
                Ref("2026 Season 4 initial release", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000179517-2026-season-4-initial-release-notes-2026-09-09-01-", "Official fixes include AI server-transition and Porsche Mission R crashes."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ace-video-settings",
            Game = "Assetto Corsa EVO",
            Issue = "Broken video settings / graphics startup state",
            Detection = "A current video-settings or graphics initialization failure names desktop or VR settings, or the user selects the matching display symptom. Generic crashes do not select a settings reset.",
            RepairStrategy = "In PitMedic 1.0.0.15, with EVO closed and approval granted, back up and regenerate only the selected video.videosettings or vr.videosettings in the active Windows Saved Games ACE folder for EVO 0.5.2 and later. Preserve the other mode, controls, setups and historical Documents files. Verify the file operation and provide Restore; retest in the same mode/headset.",
            Safety = "Ask first / selected display preferences may reset / retained backup and Restore",
            Signatures = new[] { "Video.videosettings", "video settings", "graphics startup" },
            References = new[]
            {
                Ref("TrueForce / video settings workaround", "Assetto Corsa EVO Steam Community", "https://steamcommunity.com/app/3058630/discussions/0/695372460980302280/", "Community reports repeatedly identify Video.videosettings as a recoverable source of startup, graphics and TrueForce state problems. PitMedic backs the file up before resetting it.", false),
                Ref("0.7 update issues - video.videosettings reset", "Assetto Corsa EVO Steam Community", "https://steamcommunity.com/app/3058630/discussions/0/756142145462660478/", "Users report that deleting the video settings file restores resolution/performance after updates.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ace-user-profile",
            Game = "Assetto Corsa EVO",
            Issue = "Corrupt ACE user profile / launch state",
            Detection = "Repeated early launch crash or black/white startup failure without a stronger hardware/driver signature after a targeted video reset is not enough.",
            RepairStrategy = "Preserve the ACE user-data folder, move the active copy aside, and allow Assetto Corsa EVO to build a clean profile on the next launch.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "ACE folder", "Saved Games\\ACE", "Documents\\ACE", "profile corruption" },
            References = new[]
            {
                Ref("0.8 crash at launch - Kunos support response", "Assetto Corsa EVO Steam Community", "https://steamcommunity.com/app/3058630/discussions/0/576046907555585146/", "The accepted post reports Kunos support instructed the user to remove Saved Games\\ACE and Documents\\ACE so the game could regenerate its user data.", false),
                Ref("Game does not start", "Assetto Corsa EVO Steam Community", "https://steamcommunity.com/app/3058630/discussions/0/756142145462660478/", "A large launch-troubleshooting thread contains repeated successful ACE-folder resets; PitMedic uses a reversible move instead of permanent deletion.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ace-steam-content",
            Game = "Assetto Corsa EVO",
            Issue = "Missing or damaged Steam game files",
            Detection = "Assetto Corsa EVO logs or Windows evidence indicate missing/corrupt local game files or a failed asset load without a more specific repair signature.",
            RepairStrategy = "Ask Steam to verify Assetto Corsa EVO and reacquire missing or damaged files.",
            Safety = "Reversible / approval required when expected over two minutes",
            Signatures = new[] { "missing file", "corrupt file", "failed to load" },
            References = new[]
            {
                Ref("Verify Integrity of Game Files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents file verification for missing content and crashing games."),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-browser-cache",
            Game = "RaceRoom Racing Experience",
            Issue = "Browser cache / Error 503 / UI loading problem",
            Detection = "Identify the RaceRoom Racing Experience folder the game actually used before changing BrowserData.",
            RepairStrategy = "With the game closed, PitMedic offers one selected location in Repair Tools. It moves only BrowserData aside in that profile and offers Restore. You may need to sign in again. A remote HTTP 503 alone cannot establish local cache damage.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "503", "BrowserData", "CEF", "browser cache" },
            References = new[]
            {
                Ref("ERROR 503. How to fix?", "RaceRoom Steam Community", "https://steamcommunity.com/app/211500/discussions/1/587308261888346216/", "Recent RaceRoom discussion identifies Documents\\My Games\\SimBin\\RaceRoom Racing Experience\\BrowserData as the browser cache location and reports cache clearing or file verification as successful fixes.", false),
                Ref("dash.exe overlay / BrowserData", "KW Studios Forum", "https://forum.kw-studios.com/index.php?threads%2Fdash-exe-overlay.20491%2F=", "KW Studios community support also points to the RaceRoom BrowserData folder when troubleshooting browser/HUD state.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-graphics-config",
            Game = "RaceRoom Racing Experience",
            Issue = "Broken graphics / resolution configuration",
            Detection = "Identify the RaceRoom Racing Experience folder the game actually used before changing UserData/graphics_options.xml.",
            RepairStrategy = "With the game closed, PitMedic offers one selected location in Repair Tools. It moves only UserData/graphics_options.xml aside in that profile and offers Restore. You may need to set resolution and display mode again. For an unsupported refresh rate, check the monitor’s supported modes first.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "graphics_options.xml", "resolution", "refresh rate", "black screen" },
            References = new[]
            {
                Ref("Black screen with AMD GPU", "RaceRoom Steam Community", "https://steamcommunity.com/app/211500/discussions/1/601901942630817124/", "A RaceRoom moderator recommends deleting graphics_options.xml after a GPU change when entering a race produces a black screen.", false),
                Ref("Graphic Resolution - settings off screen", "KW Studios Forum", "https://forum.kw-studios.com/index.php?threads%2Fgraphic-resolution-cannot-change-settings-off-the-screen.19714%2F=", "Community support recommends renaming graphics_options.xml to reset graphics settings.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-shader-cache",
            Game = "RaceRoom Racing Experience",
            Issue = "Shader cache corruption",
            Detection = "Identify the RaceRoom Racing Experience folder the game actually used before changing UserData/ShaderCache.bin.",
            RepairStrategy = "With the game closed, PitMedic offers one selected location in Repair Tools. It moves only UserData/ShaderCache.bin aside in that profile and offers Restore. The first load can take longer while shaders rebuild.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "ShaderCache.bin", "shader cache", "shader" },
            References = new[]
            {
                Ref("Resolved - Shader caching problems?!", "KW Studios Forum", "https://forum.kw-studios.com/index.php?threads%2Fshader-caching-problems.20904%2F=", "Current community support discusses removing ShaderCache.bin from RaceRoom UserData when troubleshooting shader caching problems.", false),
                Ref("Video driver crashes during gameplay", "RaceRoom Steam Community", "https://steamcommunity.com/app/211500/discussions/1/864977564134310697/", "RaceRoom users report rebuilding ShaderCache.bin as a successful graphics-crash recovery step.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-user-config",
            Game = "RaceRoom Racing Experience",
            Issue = "Damaged RaceRoom user configuration",
            Detection = "Identify the RaceRoom Racing Experience folder the game actually used before changing the entire RaceRoom profile.",
            RepairStrategy = "With the game closed, PitMedic offers one selected location in Repair Tools. It moves only the entire RaceRoom profile aside in that profile and offers Restore. All settings and controls in that folder will be unavailable until restored or reconfigured.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "UserData", "configuration corruption", "RaceRoom Racing Experience.old" },
            References = new[]
            {
                Ref("game crashes, can someone help me?", "RaceRoom Steam Community", "https://forum.kw-studios.com/index.php?threads%2Fcontrol-settings-are-missing-and-game-keeps-going-to-black-screen.19776%2F=", "A RaceRoom moderator recommends renaming the RaceRoom user folder to reset all settings; the reporter later confirmed the game worked. PitMedic preserves the folder as a recovery backup.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-steam-content",
            Game = "RaceRoom Racing Experience",
            Issue = "Missing or damaged Steam game files",
            Detection = "RaceRoom logs or Windows evidence indicate missing/corrupt local content or verification-related failures.",
            RepairStrategy = "Ask Steam to verify RaceRoom Racing Experience and reacquire missing or damaged files.",
            Safety = "Reversible / approval required when expected over two minutes",
            Signatures = new[] { "missing file", "corrupt file", "verify file integrity" },
            References = new[]
            {
                Ref("Verify Integrity of Game Files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents file verification for missing content and crashing games."),
                Ref("ERROR 503. How to fix?", "RaceRoom Steam Community", "https://steamcommunity.com/app/211500/discussions/1/587308261888346216/", "Recent RaceRoom users also report Steam file verification resolving the issue.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-game-user-settings",
            Game = "Assetto Corsa Competizione",
            Issue = "Broken display or startup settings",
            Detection = "Current graphics/display-specific failure evidence is required. PitMedic 1.0.0.15 preserves generic application-crash findings without guessing a display-settings reset, including when old recommendations are reopened.",
            RepairStrategy = "Back up and remove only GameUserSettings.ini so ACC can regenerate clean display and startup settings. In the next 1.1.0.3 or later build, a separate symptom-selected Repair Tools action can move only the current-user AC2 Saved Config WindowsNoEditor GameUserSettings.ini to a fixed sibling backup and restore it while preserving a newly generated copy. No automatic selector was broadened.",
            Safety = "Automatic / reversible / one-click",
            Signatures = new[] { "GameUserSettings.ini", "resolution", "fullscreen" },
            References = new[]
            {
                Ref("Assetto Corsa Competizione support forum", "Kunos Simulazioni", "https://www.assettocorsa.net/forum/index.php?forums/acc-troubleshooting.79/", "Kunos directs ACC troubleshooting through simulator logs and configuration evidence before broader recovery actions."),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-engine-config",
            Game = "Assetto Corsa Competizione",
            Issue = "Unreal Engine or graphics configuration failure",
            Detection = "ACC logs identify Engine.ini, DXGI device loss, a rendering-thread exception, or a GPU crash without a stronger content signature.",
            RepairStrategy = "Back up and remove Engine.ini so ACC can regenerate a clean Unreal Engine configuration. PitMedic does not change graphics drivers automatically.",
            Safety = "Automatic / reversible / one-click",
            Signatures = new[] { "Engine.ini", "DXGI_ERROR", "D3D device lost", "rendering thread exception" },
            References = new[]
            {
                Ref("Assetto Corsa Competizione support forum", "Kunos Simulazioni", "https://www.assettocorsa.net/forum/index.php?forums/acc-troubleshooting.79/", "Kunos troubleshooting requests the ACC logs and crash evidence needed to distinguish configuration failures from driver or hardware faults."),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-controls",
            Game = "Assetto Corsa Competizione",
            Issue = "Damaged controller or wheel configuration",
            Detection = "From 1.0.0.16 the bindings reset requires evidence that controls.json itself is invalid or unreadable. A wheel disconnect alone does not qualify.",
            RepairStrategy = "Preserve controls.json, remove the active copy, and allow ACC to create a clean controller configuration. The user must remap controls afterward.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "controls.json", "DirectInput", "controller", "wheel" },
            References = new[]
            {
                Ref("Key bindings reset to default", "ACC Steam Community", "https://steamcommunity.com/app/805550/discussions/0/562535555862292385/", "ACC users document moving controls.json aside as a targeted way to regenerate controller bindings.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-ffb",
            Game = "Assetto Corsa Competizione",
            Issue = "Invalid or damaged force-feedback settings",
            Detection = "ACC log evidence identifies FFB or ffbUserSettings.json as failed, invalid, or unreadable.",
            RepairStrategy = "Preserve ffbUserSettings.json and remove only the active copy so ACC can regenerate force-feedback settings.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "ffbUserSettings.json", "FFB", "force feedback" },
            References = new[]
            {
                Ref("ACC v1.6 update notes", "Kunos Simulazioni", "https://store.steampowered.com/news/posts/?appids=805550&enddate=1607333042&feed=steam_community_announcements", "Kunos documents that per-car force-feedback values are stored in ffbUserSettings.json."),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-trueforce",
            Game = "Assetto Corsa Competizione",
            Issue = "Logitech TrueForce or manufacturer-library conflict",
            Detection = "ACC reports TrueForce, manufacturer extras, or wheel-library failure near a controller-related crash.",
            RepairStrategy = "In 1.0.0.15 a wheel error may offer a full binding reset. From 1.0.0.16 a manufacturer-library failure offers a test of the existing enableManufacturerExtras switch. Other bytes in controls.json are preserved. After retesting, use Repair Tools to restore the original.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "TrueForce", "enableManufacturerExtras", "manufacturer extras" },
            References = new[]
            {
                Ref("ACC v1.5.7 and v1.6.1 update notes", "Kunos Simulazioni", "https://store.steampowered.com/news/posts/?appids=805550&enddate=1607333042&feed=steam_community_announcements", "Kunos explicitly documents enableManufacturerExtras=false as a troubleshooting control for Logitech, Thrustmaster, and Fanatec libraries."),
                Ref("UE4 AC2 fatal error and TrueForce workaround", "ACC Steam Community", "https://steamcommunity.com/app/805550/discussions/0/2967271684630200427/", "A Kunos developer response supplied the same controls.json change while a TrueForce crash was under investigation.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-control-presets",
            Game = "Assetto Corsa Competizione",
            Issue = "Saved control preset crashes the Controls menu",
            Detection = "ACC identifies a saved Customs\\Controls preset as invalid or failed immediately before a Controls-menu crash.",
            RepairStrategy = "Preserve the complete saved control-preset folder and move the active copy aside for a clean Controls-menu retest.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "Customs\\Controls", "control preset", "Controls menu" },
            References = new[]
            {
                Ref("Assetto Corsa Competizione support forum", "Kunos Simulazioni", "https://www.assettocorsa.net/forum/index.php?forums/acc-troubleshooting.79/", "ACC troubleshooting reports identify Customs\\Controls as the saved preset location; PitMedic acts only when the implicated preset is named and moves it intact rather than deleting it.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-user-profile",
            Game = "Assetto Corsa Competizione",
            Issue = "Damaged ACC user configuration",
            Detection = "Repeated startup failure remains after targeted repairs and ACC reports corrupt or unparseable configuration state.",
            RepairStrategy = "Preserve the ACC Documents configuration and LocalAppData Saved\\Config folders, then move the active copies aside so ACC can generate clean settings.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "configuration corruption", "parse error", "Saved\\Config" },
            References = new[]
            {
                Ref("Assetto Corsa Competizione support forum", "Kunos Simulazioni", "https://www.assettocorsa.net/forum/index.php?forums/acc-troubleshooting.79/", "Kunos support uses ACC configuration and crash evidence to isolate persistent user-state failures; PitMedic preserves all moved data for rollback."),
            }
        },
        new KnowledgeEntry
        {
            Id = "acc-steam-content",
            Game = "Assetto Corsa Competizione",
            Issue = "Missing or damaged ACC game files",
            Detection = "ACC explicitly reports a missing, corrupt, or unreadable game package or asset rather than a driver, Windows, or optional plugin file.",
            RepairStrategy = "Ask Steam to verify Assetto Corsa Competizione and reacquire missing or damaged game files.",
            Safety = "Reversible / approval required when expected over two minutes",
            Signatures = new[] { ".pak", "pak file", "asset registry", "failed to load package" },
            References = new[]
            {
                Ref("Verify Integrity of Game Files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents file verification for missing or damaged game content."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-graphics-config",
            Game = "Automobilista 2",
            Issue = "Broken graphics or display configuration",
            Detection = "Current graphics/display-specific failure evidence is required. PitMedic 1.0.0.15 preserves generic application-crash findings without guessing a display-settings reset, including when old recommendations are reopened.",
            RepairStrategy = "For weather-transition hitches, check the installed version first: Reiza shipped weather-slot CPU improvements in 1.6.9.95 on September 12, 2026. If running an older build, review the supported update before resetting settings. A hitch alone does not prove configuration damage. For an evidenced configuration failure, preserve graphicsconfigdx11.xml and remove the active copy so AMS2 can regenerate clean display settings. In the next 1.1.0.3 or later build, a separate symptom-selected Repair Tools action can move only the current-user desktop graphicsconfigdx11.xml to a fixed sibling backup and restore it while preserving a newly generated copy. No automatic selector was broadened.",
            Safety = "Automatic / reversible / one-click",
            Signatures = new[] { "graphicsconfigdx11.xml", "graphics configuration", "display settings" },
            References = new[]
            {
                Ref("Graphics settings reset on launch", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/graphics-setting-are-not-saved-reset-on-game-launch.35342/", "Reiza staff and users document regenerating AMS2 Documents configuration while investigating graphics-state failures.", false),
                Ref("Can't access Options", "AMS2 Steam Community", "https://steamcommunity.com/app/1066890/discussions/0/586181727714649000/", "A resolved report confirms that removing only graphicsconfigdx11.xml allowed AMS2 to regenerate the correct display state.", false),
                Ref("AMS2 1.6.9.95 release notes", "Reiza Studios", "https://forum.reizastudios.com/threads/automobilista-2-v1-6-9-95-released-updated-to-v1-6-9-96.36667/", "September 12, 2026 shipped notes confirm weather-slot CPU improvements; the exact oldest affected build is not specified."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-vr-config",
            Game = "Automobilista 2",
            Issue = "Broken OpenVR or Oculus configuration",
            Detection = "Look for a current failed read or parse that identifies the named OpenVR or Oculus XML.",
            RepairStrategy = "After approval PitMedic isolates only the named OpenVR or Oculus XML in the chosen location. With several accounts or uncertain evidence, use Repair Tools to choose the exact target. Restore keeps a replacement separately.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "graphicsconfigopenvrdx11.xml", "openvrsettings.xml", "graphicsconfigoculusdx11.xml", "oculussettings.xml" },
            References = new[]
            {
                Ref("Automobilista 2 troubleshooting", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/troubleshooting-automobilista-2.9860/", "The Reiza troubleshooting forum documents simulator-specific configuration isolation and retesting for VR and startup problems.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-controller-config",
            Game = "Automobilista 2",
            Issue = "Controller input or calibration is lost",
            Detection = "Look for a current failed read or parse that identifies default.controllersettings.v1.03.sav.",
            RepairStrategy = "After approval PitMedic isolates only default.controllersettings.v1.03.sav in the chosen location. With several accounts or uncertain evidence, use Repair Tools to choose the exact target. Restore keeps a replacement separately.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "default.controllersettings.v1.03.sav", "controller config", "calibration" },
            References = new[]
            {
                Ref("Automobilista 2 v1.5.5.0 development update", "Reiza Studios", "https://store.steampowered.com/news/posts/?appgroupname=Automobilista+2&appids=1066890&enddate=1707913912&feed=steam_community_announcements", "Reiza explicitly recommends deleting only default.controllersettings.v1.03.sav when controller input or calibration is lost after updates or hardware changes."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-ffb-custom",
            Game = "Automobilista 2",
            Issue = "Damaged custom force-feedback configuration",
            Detection = "AMS2 evidence names ffb_custom_settings.txt near a force-feedback initialization or parsing problem.",
            RepairStrategy = "Preserve ffb_custom_settings.txt and remove only the active copy so AMS2 can return to a clean/default force-feedback state.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "ffb_custom_settings.txt", "custom FFB", "force feedback" },
            References = new[]
            {
                Ref("Automobilista 2 FFB discussion", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/automobilista-2-custom-force-feedback-overview-recommendations.11135/", "The Reiza community documents ffb_custom_settings.txt as AMS2's custom force-feedback configuration file.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-tuning-setups",
            Game = "Automobilista 2",
            Issue = "Car setups are incompatible after a physics update",
            Detection = "A setup may need a manual load after a physics update. Changed handling by itself is weak evidence of a bad file.",
            RepairStrategy = "PitMedic leaves setup directories intact. Current versioned folders need a verified layout and a repeatable load failure before a single-file repair can be offered.",
            Safety = "Guidance only / manual checks",
            IsGuidanceOnly = true,
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("AMS2 file backup locations", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/file-backup.32850/", "The Reiza community identifies vehiclesetups folders as the location of saved car setup data; PitMedic preserves the folders intact.", false),
                Ref("AMS2 1.6.8 setup-autoload change", "Reiza Studios", "https://forum.reizastudios.com/threads/automobilista-2-v1-6-8-lamborghini-dream-pack-pt2-released-now-updated-to-v1-6-8-1.35636/", "October 2, 2025 release notes explain default-disabled autoload, manual setup loading and the Gameplay preference."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-championship-state",
            Game = "Automobilista 2",
            Issue = "Corrupted custom championship state",
            Detection = "1.0.0.15 can recommend a repair after a recent save write. From 1.0.0.16 a named slot needs a championship-file failure. A blank Championship menu can be selected in Repair Tools.",
            RepairStrategy = "In 1.0.0.15 the championship operation can move healthy slots from multiple profiles. If About shows 1.0.0.16 or later, PitMedic isolates one positively identified save and preserves every other slot. A blank-menu request accepts only a unique blank-named save in a single identifiable profile. Restore keeps any replacement separately.",
            Safety = "Significant / reversible / ask first",
            Signatures = new[] { "championship", "singlechamps", "championship save" },
            References = new[]
            {
                Ref("Championship mode bug", "Reiza community", "https://forum.reizastudios.com/threads/championship-mode-bug.32498/", "Includes a recovered blank-menu case and a report with no qualifying save.", false),
                Ref("Automobilista 2 troubleshooting", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/troubleshooting-automobilista-2.9860/", "Reiza's troubleshooting forum establishes the user save hierarchy used to isolate mode-specific state; PitMedic acts only when recent championship evidence exists.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-default-profile",
            Game = "Automobilista 2",
            Issue = "Damaged default profile settings",
            Detection = "Look for a current failed read or parse that identifies default.sav.",
            RepairStrategy = "After approval PitMedic isolates only default.sav in the chosen location. With several accounts or uncertain evidence, use Repair Tools to choose the exact target. Restore keeps a replacement separately.",
            Safety = "Ask first / verify scope and retest",
            Signatures = new[] { "default.sav", "profile corruption", "invalid profile" },
            References = new[]
            {
                Ref("Steering linearity and profile recovery", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/steering-linearity.9686/", "AMS2 community troubleshooting documents resetting profile save files when in-game reset and recalibration do not correct damaged state.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-user-profile",
            Game = "Automobilista 2",
            Issue = "Damaged Automobilista 2 user profile",
            Detection = "A profile message may point to one account, controller file or championship slot.",
            RepairStrategy = "PitMedic keeps the full user folder in place. Use the specific profile, controller or championship check once you identify the failing item.",
            Safety = "Guidance only / manual checks",
            IsGuidanceOnly = true,
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Crashing on game startup", "Reiza Studios Forum", "https://forum.reizastudios.com/tags/crash-to-desktop/", "A resolved Reiza forum report confirms that regenerating the Documents\\Automobilista 2 folder restored startup. PitMedic preserves the original folder instead of deleting it.", false),
                Ref("Graphics settings reset on launch", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/graphics-setting-are-not-saved-reset-on-game-launch.35342/", "Reiza staff list regenerating the AMS2 Documents folder as a broader recovery after targeted steps fail.", false),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-steam-content",
            Game = "Automobilista 2",
            Issue = "Missing or damaged Automobilista 2 game files",
            Detection = "AMS2 evidence explicitly reports a missing, corrupt, or unreadable game file or package.",
            RepairStrategy = "For multiplayer crashes or LMP1 2005 wet-tyre crashes, check the installed version: Reiza shipped fixes for some multiplayer crash sources and that wet-tyre crash in 1.6.9.95 on September 12, 2026. Review the supported update for older builds; unknown versions and generic crashes do not establish a match. With separate missing or damaged game-file evidence, ask Steam to verify Automobilista 2 and reacquire those files.",
            Safety = "Reversible / approval required when expected over two minutes",
            Signatures = new[] { "missing file", "corrupt package", "failed to load" },
            References = new[]
            {
                Ref("Verify Integrity of Game Files", "Steam Support", "https://help.steampowered.com/en/faqs/view/0C48-FCBD-DA71-93EB", "Valve documents file verification for missing or damaged game content."),
                Ref("Graphics settings reset on launch", "Reiza Studios Forum", "https://forum.reizastudios.com/threads/graphics-setting-are-not-saved-reset-on-game-launch.35342/", "Reiza staff include Steam file verification among the supported AMS2 troubleshooting steps.", false),
                Ref("AMS2 1.6.9.95 release notes", "Reiza Studios", "https://forum.reizastudios.com/threads/automobilista-2-v1-6-9-95-released-updated-to-v1-6-9-96.36667/", "Shipped fixes cover some multiplayer CTDs and LMP1 2005 wet-tyre CTDs, not every crash."),
            }
        },
        new KnowledgeEntry
        {
            Id = "lmu-vendor-update-guidance",
            Game = "Le Mans Ultimate",
            IsGuidanceOnly = true,
            Issue = "Released crash, team-sync and RaceHub data fixes",
            Detection = "Compare the installed LMU build and session context; a generic crash or long join does not establish a vendor-known cause.",
            RepairStrategy = "LMU 1.5.0.2 addresses repeated force feedback pauses during device reinitialization and specific replay and HUD crashes. Retest with unchanged bindings first. A persistent disconnect needs separate checks. LMU 1.4.2 fixes shared-memory threading and specific temporary-car, car-position and session-join crashes. 1.4.2.1 fixes long synchronization into team events. For matching symptoms on older builds, review the supported update before resetting configuration. Missing TC/ABS data in RaceHub is separately addressed by RaceHub 4.5.1. Preserve evidence and retest the same session.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Version and symptom checks", "Studio 397", "https://guide.lemansultimate.com/hc/en-gb/articles/18781792530447-v1-5-0-2-Update-5-Hotfix-2", "LMU 1.5.0.2 addresses repeated force feedback pauses during device reinitialization and specific replay and HUD crashes. Retest with unchanged bindings first. A persistent disconnect needs separate checks."),
                Ref("LMU 1.4.2 release notes", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/17713037697807-V1-4-2-Update-1-4-Patch-2", "Released fixes for specific crash contexts; not every crash."),
                Ref("LMU 1.4.2.1 hotfix", "Le Mans Ultimate Support", "https://guide.lemansultimate.com/hc/en-gb/articles/17739847034383-v1-4-2-1-Update-4-Patch-2-Hotfix-1", "Released team-event synchronization fix."),
                Ref("RaceHub 4.5.1 release notes", "Asetek Racing", "https://www.asetek.com/simsports/wp-content/uploads/2026/09/Release-Note-for-RaceHub-version-4.5.1.pdf", "September 24, 2026: missing LMU TC/ABS data fix."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ace-companion-update-guidance",
            Game = "Assetto Corsa EVO",
            IsGuidanceOnly = true,
            Issue = "SimPro startup conflicts and RaceHub display data",
            Detection = "Check which companion app is running and distinguish an EVO startup failure from incorrect peripheral display data.",
            RepairStrategy = "In EVO 0.10.2, force feedback switches off in menus, on the map and while paused. Compare parked, paused and on-track behavior. Test paddles and the H-shifter while driving before resetting wheel settings. SIMAGIC documented an EVO startup/crash conflict with SimPro 3 in the older 3.0.3 release (May 7, 2026). Check the installed generation and current supported update. RaceHub 4.5.1 fixes EVO DRS data and uses core tyre temperature to match the simulator. Update the relevant vendor app manually and retest; these symptoms alone do not justify deleting EVO profiles.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Version and symptom checks", "Kunos", "https://steamcommunity.com/app/3058630/announcements/", "In EVO 0.10.2, force feedback switches off in menus, on the map and while paused. Compare parked, paused and on-track behavior. Test paddles and the H-shifter while driving before resetting wheel settings."),
                Ref("SIMAGIC SimPro release notes", "SIMAGIC", "https://simagic.com/pages/download-center", "Historical 3.0.3 EVO startup fix; match generation and symptom."),
                Ref("RaceHub 4.5.1 release notes", "Asetek Racing", "https://www.asetek.com/simsports/wp-content/uploads/2026/09/Release-Note-for-RaceHub-version-4.5.1.pdf", "EVO DRS and tyre-temperature display corrections."),
            }
        },
        new KnowledgeEntry
        {
            Id = "ams2-steam-input-guidance",
            Game = "Automobilista 2",
            IsGuidanceOnly = true,
            Issue = "Wheel or paddles stop responding: Steam Input check",
            Detection = "Manual check for a wheel/paddle input problem; not a generic crash diagnosis or an automatic setting change.",
            RepairStrategy = "A Reiza staff response on September 20, 2026 recommends disabling Steam Input for AMS2 when a wheel or paddles stop working. Record the prior per-game setting, close AMS2, test the AMS2-only override, then retest steering and paddles. Restore the prior setting if ineffective. Do not change the global Steam setting or apply this automatically to gamepads. The thread does not confirm success on the original poster's PC.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Wheel and paddles not working", "Reiza Studios staff", "https://forum.reizastudios.com/threads/my-wheel-and-paddles-simply-wont-work.36701/", "Staff-recommended A/B check; no confirmed outcome from the original poster."),
            }
        },
        new KnowledgeEntry
        {
            Id = "simucube-tuner-update-guidance",
            Game = "Simucube Tuner",
            IsGuidanceOnly = true,
            Issue = "Tuner crashes, pedal mapping, force feedback and dash output",
            Detection = "Identify Simucube Tuner and its installed version manually. PitMedic's monitored True Drive process set is separate and does not detect or restart Tuner.",
            RepairStrategy = "Tuner 3.2.0 (October 7, 2026) adds notifications when another app controls wheel LEDs or the dash, profile file export, and Simucube 3 fixes for certain oscillations, weakened direction-change effects and excess force on some DirectInput effects. For missing LEDs or dash data, check whether SimHub or PitStopApp owns the device output before resetting profiles. Use file export to preserve profiles on 3.2.0; older versions need their documented backup method. Hardware/firmware changes remain manual and must not be interrupted. Tuner 3.1.4 (August 20, 2026) fixes high GPU use at Windows autostart and a saving crash after a wireless wheel disconnects. 3.1.5 (September 9) fixes swapped-pedal roles lost across restarts and some input-curve mapping failures. Compare the exact symptom and supported hardware, follow Simucube's manual update instructions, and retest. Do not use True Drive recovery for Tuner. Current Simucube Tuner uses LMU shared memory without the old sc-le-mans-ultimate-plugin-x64.dll. Simucube describes removing that exact legacy DLL as optional; this does not establish a crash cause. Verify installed versions and other integrations before considering manual removal; PitMedic does not remove this DLL.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("LMU support in Simucube Tuner", "Simucube Online Guide", "https://docs.simucube.com/TunerSoftware/games/LMU.html", "Current Tuner does not need the obsolete LMU DLL; removal is optional, not a demonstrated crash repair."),
                Ref("Simucube Tuner changelog", "Simucube", "https://docs.simucube.com/TunerSoftware/changelog.html", "Version-specific fixes; Tuner guidance does not extend True Drive recovery."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-season4-update-guidance",
            Game = "iRacing",
            IsGuidanceOnly = true,
            Issue = "Reference Car Input display and spotter audio fixes",
            Detection = "Compare the iRacing build and exact display/audio symptom. These patch notes do not provide a crash signature.",
            RepairStrategy = "2026 Season 4 Patch 1 (build 2026.10.01.01) fixes Reference Car Input display problems with foveated quad views or triple screens and spotter audio stopping. For these symptoms on older builds, use the supported updater and retest before resetting renderer or audio settings. Let updates finish; preserve unrelated crash evidence.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("2026 Season 4 Patch 1", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000179767-2026-season-4-patch-1-release-notes-2026-10-01-01-", "Specific reference-input display and spotter fixes in build 2026.10.01.01."),
            }
        },
        new KnowledgeEntry
        {
            Id = "iracing-simucube-link-port-ffb-guidance",
            Game = "iRacing",
            IsGuidanceOnly = true,
            Issue = "Force feedback drops with Simucube ActivePedals and another wheelbase",
            Detection = "Check for force feedback cutting out on a rig with Simucube ActivePedals and no Simucube wheel. Confirm build 2026.11.02.01 or later and look for the existing simucubeTreatLinkPortAsWheel setting in app.ini.",
            RepairStrategy = "For this hardware combination, iRacing documents setting simucubeTreatLinkPortAsWheel to 0 under [Force Feedback]. Close iRacing, let any update finish, and back up app.ini in Documents\\iRacing. Change only the existing setting, then retest force feedback and pedal inputs in a practice session. Restore the original value with iRacing closed if it does not help.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("2026 Season 4 Patch 2", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000179983-2026-season-4-patch-2-release-notes-2026-11-02-01-", "Introduces the link-port setting for ActivePedals with no Simucube wheel."),
                Ref("Find the iRacing Force Feedback settings", "Logitech Support", "https://support.logi.com/hc/en-150/articles/43724930421655-How-to-set-up-iRacing-TRUEFORCE-effects", "Shows where iRacing stores app.ini and its Force Feedback section."),
            }
        },
        new KnowledgeEntry
        {
            Id = "raceroom-loading-ffb-update-guidance",
            Game = "RaceRoom Racing Experience",
            IsGuidanceOnly = true,
            Issue = "Loading-screen crashes and force feedback loss after the Historic Update",
            Detection = "Check the installed RaceRoom client version and whether the issue occurs at the end of loading, while joining multiplayer, or when using a wheel with a gamepad profile.",
            RepairStrategy = "RaceRoom 0.9.9.42 changed manual with auto-blip to manual with auto-clutch and blip once. Check the selected assist and try a standing start. Reselect your previous mode if you prefer it. RaceRoom 0.9.9.14 fixed a crash near the end of loading. Version 0.9.9.15 fixed another end-of-loading crash when joining multiplayer, along with specific wheel force feedback loss and stutter. For matching symptoms on older builds, let Steam apply the current supported update, then retry the same session and controls before resetting graphics or user profiles.",
            Safety = "Guidance only / manual vendor update or reversible check",
            Signatures = Array.Empty<string>(),
            References = new[]
            {
                Ref("Version and symptom checks", "RaceRoom", "https://steamcommunity.com/app/211500/allnews/", "RaceRoom 0.9.9.42 changed manual with auto-blip to manual with auto-clutch and blip once. Check the selected assist and try a standing start. Reselect your previous mode if you prefer it."),
                Ref("RaceRoom October 24 and 25 patch notes", "RaceRoom on Steam", "https://steamcommunity.com/app/211500/allnews", "Client versions 0.9.9.14 and 0.9.9.15 document the loading fixes and the later force feedback changes."),
            }
        },
    };

    public static IReadOnlyList<KnowledgeEntry> GuidanceForProduct(string product) =>
        Entries.Where(entry => entry.IsGuidanceOnly && entry.Game.Equals(product, StringComparison.OrdinalIgnoreCase)).ToArray();

    public static KnowledgeEntry? Find(string id) => Entries.FirstOrDefault(x => x.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static string? PublicIdForPlan(string planId)
    {
        planId = planId.Split('@')[0];
        if (planId == GHubSettings.RestoreId) planId = GHubSettings.Id;
        if (planId.StartsWith(ScoutSettings.Farm + "-", StringComparison.Ordinal) && ScopedConfigurationRepair.IsSupported(planId)) planId = ScoutSettings.Farm;
        planId = ScopedConfigurationRepair.IsSupported(planId) ? ScopedConfigurationRepair.BaseId(planId) : planId;
        var id = planId switch
        {
            "ac-steam-verify" => "ac-steam-content",
            "lmu-targeted-content-reacquire" => "lmu-content-corruption",
            "lmu-steam-verify" => "lmu-content-corruption",
            "lmu-reset-dx11-config" => "lmu-startup-config",
            "lmu-disable-plugins" => "lmu-plugin-conflict",
            "lmu-reinstall-eac" => "lmu-eac",
            "lmu-quarantine-reshade" => "lmu-reshade-runtime",
            "lmu-sync-windows-time" => "lmu-online-clock-eac",
            "lmu-close-overlay-tools" => "lmu-overlay-conflict",
            "lmu-close-ghub" => "lmu-ghub-conflict",
            "iracing-renderer-reset" or "iracing-renderer-monitor" or "iracing-renderer-openxr" or "iracing-renderer-openvr" or "iracing-renderer-oculus" => "iracing-renderer-config",
            "iracing-eac-reinstall" => "iracing-eac-error73",
            "iracing-update-reset" => "iracing-update-verification",
            "iracing-single-car-reacquire" => "iracing-car-loading-errors",
            "iracing-single-track-reacquire" => "iracing-track-loading-errors",
            "iracing-error77-verify" => "iracing-track-loading-errors",
            "iracing-error77-content-reacquire" => "iracing-track-loading-errors",
            "iracing-track-index-reset" => "iracing-track-loading-errors",
            "iracing-car-index-reset" => "iracing-car-loading-errors",
            "iracing-steam-track-repair" or "iracing-error49-verify" => "iracing-track-loading-errors",
            "iracing-release-content-lock" => "iracing-content-file-locked",
            "iracing-release-file-privileges" => "iracing-missing-file-privileges",
            "iracing-trueforce-disable" => "iracing-trueforce-stale-state",
            "iracing-logitech-led-disable" => "iracing-trueforce-stale-state",
            "iracing-logitech-shutdown-workaround" => "iracing-trueforce-stale-state",
            "iracing-reset-user-config" => "iracing-loading-error-3",
            "iracing-clear-compatibility" => "iracing-compatibility-flags",
            "iracing-updater-autoinstall" => "iracing-updater-autoinstall",
            "iracing-run-updater" => "iracing-digital-signature",
            "iracing-windows-integrity" => "iracing-windows-integrity",
            "ace-video-settings-reset" or "ace-vr-video-settings" => "ace-video-settings",
            "ace-profile-reset" => "ace-user-profile",
            "ace-steam-verify" => "ace-steam-content",
            "raceroom-browser-reset" => "raceroom-browser-cache",
            "raceroom-graphics-reset" => "raceroom-graphics-config",
            "raceroom-shader-reset" => "raceroom-shader-cache",
            "raceroom-profile-reset" => "raceroom-user-config",
            "raceroom-steam-verify" => "raceroom-steam-content",
            "acc-game-user-settings-reset" => "acc-game-user-settings",
            "acc-engine-config-reset" => "acc-engine-config",
            "acc-controls-reset" => "acc-controls",
            "acc-ffb-reset" => "acc-ffb",
            "acc-trueforce-disable" => "acc-trueforce",
            "acc-control-presets-reset" => "acc-control-presets",
            "acc-profile-reset" => "acc-user-profile",
            "acc-steam-verify" => "acc-steam-content",
            "ams2-graphics-reset" => "ams2-graphics-config",
            "ams2-vr-reset" => "ams2-vr-config",
            "ams2-controller-reset" => "ams2-controller-config",
            "ams2-ffb-reset" => "ams2-ffb-custom",
            "ams2-tuning-reset" => "ams2-tuning-setups",
            "ams2-championship-reset" => "ams2-championship-state",
            "ams2-default-profile-reset" => "ams2-default-profile",
            "ams2-profile-reset" => "ams2-user-profile",
            "ams2-steam-verify" => "ams2-steam-content",
            _ => planId
        };
        return Find(id) is not null || CompanionRecoveryPolicy.IsSupportedRepairId(id) ? id : null;
    }

    public static string? DiagnosticLibraryUrlForPlan(string planId)
    {
        var id = PublicIdForPlan(planId);
        return id is null ? null : $"https://pitmedic.com/diagnostic-library/{id}/";
    }

    public static IReadOnlyList<RepairReference> ReferencesForPlan(string planId)
    {
        var id = PublicIdForPlan(planId);
        return id is null ? Array.Empty<RepairReference>() : Find(id)?.References ?? Array.Empty<RepairReference>();
    }
}
