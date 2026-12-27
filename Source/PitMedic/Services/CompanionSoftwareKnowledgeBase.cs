using PitMedic.Models;

namespace PitMedic.Services;

public static class CompanionSoftwareKnowledgeBase
{
    public static IReadOnlyList<RepairReference> ReferencesFor(CompanionSoftwareKind kind) => kind switch
    {
        CompanionSoftwareKind.MozaPitHouse => new[]
        {
            Official("Telemetry port conflicts", "MOZA Support", "https://support.mozaracing.com/en/support/solutions/articles/70000628623-the-game-plug-in-s-port-conflicts-with-the-telemetry-data-s-port", "AMS2 uses UDP 5606; compare actual listener and forwarding configuration rather than treating a bound port as a proven fault."),
            Official("MOZA Pit House user manual", "MOZA Support", "https://support.mozaracing.com/en/support/solutions/articles/70000625635-moza-pit-house-user-manual",
                "MOZA documents the required Visual C++ runtime, updater components, and supported software installation flow."),
            Official("MOZA Pit House FAQs", "MOZA Support", "https://support.mozaracing.com/en/support/solutions/articles/70000627928-moza-pit-house-faqs",
                "MOZA documents its crash/error-report workflow and device-driver checks.")
        },
        CompanionSoftwareKind.SimucubeTrueDrive => new[]
        {
            Official("Simucube 2 True Drive releases", "Granite Devices", "https://granitedevices.com/wiki/Simucube_2_True_Drive_releases",
                "Granite Devices documents True Drive startup/runtime prerequisites and fixes included in current releases."),
            Community("True Drive update not starting", "Granite Devices Community", "https://community.granitedevices.com/t/true-drive-update-not-starting/10772",
                "A confirmed Windows blocked-file case was repaired by unblocking the downloaded executable.")
        },
        CompanionSoftwareKind.FanatecSoftware => new[]
        {
            Official("Fanatec App 1.7.3.3 preview notes", "Fanatec Support", "https://help.fanatec.com/hc/en-us/articles/54313467337105-Fanatec-App-v1-7-3-3-Release-Notes", "December 21 preview describes wheel recognition and specific base/wheel startup fixes. Review hardware and stable-release compatibility; no firmware update is applied by PitMedic."),
            Official("Fanatec app telemetry no longer working", "Fanatec Support", "https://help.fanatec.com/hc/en-us/articles/47862678424593-The-game-telemetry-function-of-the-Fanatec-app-is-no-longer-working",
                "Fanatec documents restarting the app as the first recovery when its telemetry feed stops or the app crashes."),
            Official("Fanatec App and legacy downloads", "Fanatec Support", "https://www.fanatec.com/ca/en/s/download-apps-driver", "Official compatibility guidance distinguishes the Fanatec App from legacy Driver/Control Panel and FanaLab."),
            Official("Fanatec App 1.7.2.3 release notes", "Fanatec Support", "https://help.fanatec.com/hc/en-us/articles/53158250413841-Fanatec-App-v-1-7-2-3-Release-Notes", "November 18 vendor update includes GT DD Extreme QR loss in the Tuning Menu and specific base/wheel fixes. Match hardware and compatibility; firmware remains manual."),
            Official("Fanatec App 1.7.1.4 release notes", "Fanatec Support", "https://help.fanatec.com/hc/en-us/articles/52640801907473-Fanatec-App-v1-7-1-4-Release-Notes", "App-only update for lost force feedback in some games, missing game profiles and certain settings reverting after an update."),
            Official("Fanatec App 1.5.4.2 release notes", "Fanatec Support", "https://help.fanatec.com/hc/en-us/articles/50512683066513-Fanatec-App-v1-5-4-2-Release-Notes", "Current official record includes the 1.5.4.1 CSL DD / GT DD Pro oscillation fix. Driver and firmware changes remain manual."),
            Official("Fanatec App 1.5.4.1 hotfix", "Fanatec Team", "https://forum.fanatec.com/topic/20482-fanatec-app-v1541-hotfix/", "Official CSL DD and GT DD Pro fix for oscillation after returning from menus in RaceRoom and other named titles. Hardware updates remain manual.")
        },
        CompanionSoftwareKind.LogitechGHub => new[]
        {
            Official("Device does not appear in G HUB", "Logitech Support", "https://support.logi.com/hc/en-gb/articles/360036180213-Device-does-not-appear-in-G-HUB", "Separate missing-device discovery from loading or settings persistence; a database rebuild resets custom settings and remains manual."),
            Official("Check the symptom before a restart", "Logitech Support", "https://support.logi.com/hc/en-gb/articles/1500005396981-How-can-I-make-sure-my-G-HUB-Settings-are-saved", "If G HUB opens but forgets changes after sleep, inspect the read-only flags on settings.db and settings.backup before restarting services."),
            Official("G HUB release notes", "Logitech Support", "https://support.logi.com/hc/en-gb/articles/360048967733-G-HUB-Update-Release-Notes",
                "2026.7 documents app-to-service connectivity, updater, and tray-exit fixes. 2026.6 documents G29/G920 input, Windows-theme tray crashes and updater memory fixes; 2026.4 documents memory fixes; 2026.5 adds a manual Windows reinstall option. Match the installed version and symptom before escalating."),
            Official("G HUB freezes while loading", "Logitech Support", "https://support.logi.com/hc/en-ca/articles/360036179173-G-HUB-freezes-while-loading-and-logo-animation-loops",
                "Logitech documents closing the G HUB agent/UI processes before restarting the software."),
            Official("G HUB install/uninstall/update troubleshooting", "Logitech Support", "https://support.logi.com/hc/en-150/articles/360023192454-G-HUB-Install-Uninstall-Update-Troubleshooting",
                "Logitech documents reinstallation when process restart is not enough; PitMedic does not remove settings automatically.")
        },
        CompanionSoftwareKind.SimagicSimProManager => new[]
        {
            Official("Check the symptom before a restart", "iRacing Support", "https://support.iracing.com/support/solutions/articles/31000180148-2027-season-1-patch-1-release-notes-2026-12-16-02-", "For P-HPR or P-HPR GT CPU spikes, check iRacing 2027 Season 1 Patch 1 (2026.12.16.02) and retry the same session before changing haptic ownership or network settings. A packet warning alone cannot identify the cause."),
            Official("SIMAGIC software download center", "SIMAGIC", "https://simagic.com/pages/download-center",
                "3.2.6 documents GT Neo reconnection after a PC restart, telemetry compatibility and an EVO Pro torque correction. Match hardware and firmware; PitMedic process recovery does not apply vendor updates. 3.2.3 addresses launch failures and broken reinstall shortcuts; 3.2.2 addresses repeated Windows app-failure reports and shutdown prompts; historical 3.0.3 addresses EVO startup conflicts. Check generation and hardware; all vendor updates remain manual."),
            Community("SimPro Manager suddenly turning off", "SIMAGIC Community", "https://www.reddit.com/r/Simagic/comments/1qgzd6o/simpro_manager_suddenly_turning_off_and_not/",
                "Users repeatedly report a hidden/stale SimPro process preventing relaunch; closing the stale process restores the app.")
        },
        CompanionSoftwareKind.AsetekRaceHub => new[]
        {
            Official("RaceHub 4.5.2 release notes", "Asetek Racing", "https://www.asetek.com/simsports/racehub/", "Initium maximum brake-input and sequential-mode mis-shift fixes. Match the installed hardware and update manually; this is distinct from process recovery."),
            Official("RaceHub 4.5.1 release notes", "Asetek Racing", "https://www.asetek.com/simsports/wp-content/uploads/2026/09/Release-Note-for-RaceHub-version-4.5.1.pdf", "Version-specific rotary-input, LMU TC/ABS and EVO display fixes; update and retest manually."),
            Official("RaceHub troubleshooting", "Asetek Racing", "https://www.asetek.com/simsports/knowledge-base/troubleshooting/",
                "Asetek lists restarting RaceHub and updating it as the first software-side recovery steps."),
            Official("RaceHub log files", "Asetek Racing", "https://www.asetek.com/simsports/knowledge-base/how-to-find-serial-number-and-racehub-log-files/",
                "Asetek recommends collecting RaceHub logs from the affected session for unresolved issues.")
        },
        CompanionSoftwareKind.VrsDirectForce => new[]
        {
            Official("VRS utility visibility troubleshooting", "Virtual Racing School", "https://storage.googleapis.com/vrs-media/assets/files/VRS-DirectForce-Config-Tool-Troubleshooting.pdf", "The original utility may remain in the tray after its splash when start-minimized and minimize-to-tray are enabled. Check and double-click the tray icon before diagnosing a crash."),
            Official("VRS DirectForce Pro", "Virtual Racing School", "https://vrs.racing/hardware",
                "VRS provides the supported DirectForce configuration software and current hardware guidance.")
        },
        _ => Array.Empty<RepairReference>()
    };

    private static RepairReference Official(string title, string source, string url, string note) => new()
    {
        Title = title,
        Source = source,
        Url = url,
        Note = note,
        IsOfficial = true
    };

    private static RepairReference Community(string title, string source, string url, string note) => new()
    {
        Title = title,
        Source = source,
        Url = url,
        Note = note,
        IsOfficial = false
    };
}
