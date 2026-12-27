using PitMedic.Models;

namespace PitMedic.Services;

public sealed record CompanionRecoveryDefinition(
    CompanionSoftwareKind Kind,
    string RepairId,
    string Title,
    string AutomaticCoverage,
    string Summary,
    IReadOnlyList<string> Steps,
    bool RequiresElevation = false,
    string WindowsServiceName = "");

public static class CompanionRecoveryPolicy
{
    public static IReadOnlyList<CompanionRecoveryDefinition> Supported { get; } = new[]
    {
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.MozaPitHouse,
            "companion-moza-clean-recovery",
            "Recover MOZA Pit House",
            "Confirmed crash or stale-process clean recovery",
            "PitMedic closes only remaining Pit House processes, relaunches the validated installed app, and verifies that it stays running.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close remaining MOZA Pit House processes",
                "Relaunch the validated Pit House executable",
                "Verify that Pit House remains running"
            }),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.SimucubeTrueDrive,
            "companion-simucube-clean-recovery",
            "Recover Simucube True Drive",
            "Confirmed crash or stale-process clean recovery",
            "PitMedic closes only remaining True Drive processes, relaunches the validated installed app, and verifies that it stays running.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close remaining True Drive processes",
                "Relaunch the validated True Drive executable",
                "Verify that True Drive remains running"
            }),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.FanatecSoftware,
            "companion-fanatec-process-recovery",
            "Recover Fanatec software",
            "Confirmed app fault and process-set recovery",
            "Fanatec instructs removing the Fanatec App before choosing legacy Driver/Control Panel and FanaLab; follow vendor instructions manually. For CSL DD or GT DD Pro oscillation after leaving RaceRoom menus, consult the official 1.5.4.2 release notes (including the 1.5.4.1 hotfix) and current supported update. Fanatec App 1.7.1.4 addresses force feedback loss in some games, missing game profiles, and certain controls resetting after an update. Compare the installed app version and retest the matching symptom after a supported manual app update. This release contains no firmware changes. The December 21 Fanatec App 1.7.3.3 preview describes wheel detection improvements on Podium DD and ClubSport DD/DD+, and a specific CSL DD/GT DD Pro with ClubSport F1 Esports V2 boot-loop correction. Match the hardware, and check the current stable release and known issues before a manual vendor update. PitMedic does not uninstall software or change drivers, firmware, or profiles. PitMedic closes the Fanatec app, Control Panel, and FanaLab process set, relaunches the validated installed app, and verifies that it stays running.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close the Fanatec app, Control Panel, and FanaLab process set",
                "Relaunch the validated Fanatec executable",
                "Verify that the Fanatec software remains running"
            }),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.LogitechGHub,
            "companion-logitech-ghub-service-recovery",
            "Recover Logitech G HUB",
            "Loading-loop, agent-fault, and updater-service recovery",
            "PitMedic follows Logitech's loading-loop recovery order: close the G HUB UI and agent, restart the G HUB updater service, relaunch G HUB, and verify that it stays running. For recurring faults, compare the installed version with Logitech's notes: 2026.4.4919028 (July 13, 2026) fixed a registry memory leak and one agent memory-corruption source; 2026.5.939708 (August 11) added a Windows troubleshooting-page reinstall option. 2026.6.974819 (September 21, 2026) fixes G29/G920 input not registering inside G HUB, tray-process crashes when Windows switches light/dark mode, and updater memory leaks causing excess memory/disk use during downloads. G HUB 2026.7.1011216 addresses a blocked app-to-service connection, process update issues, and cases where quitting from the tray left the agent running. Compare the installed version before repeating recovery for those symptoms. Match the exact symptom and retest after a supported manual update; missing input inside G HUB does not prove a simulator binding fault. These do not explain every fault. A Windows-recognized device missing from G HUB needs the separate vendor discovery checks, not repeated restarts or deletion of profiles. Vendor update or reinstall is a manual escalation; PitMedic preserves settings.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close the G HUB UI and agent without deleting settings",
                "Restart the Logitech G HUB updater service",
                "Relaunch the validated G HUB executable",
                "Verify that G HUB remains running"
            },
            RequiresElevation: true,
            WindowsServiceName: "LGHUBUpdaterService"),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.SimagicSimProManager,
            "companion-simagic-clean-recovery",
            "Recover SIMAGIC SimPro Manager",
            "SimPro 2/3 conflict, daemon, crash, and stale-process recovery",
            "SimPro 3.2.3 (October 14, 2026) fixes some failures to launch and shortcuts that stopped working after reinstalling. If affected on 3.2.2, follow SIMAGIC's supported manual update to 3.2.3 or a later compatible release, with the game and Steam closed. Preserve profiles and verify the installed executable path. GT Neo / Neo X push-pull and three-way paddle fixes involve device firmware and remain a separate manual vendor procedure. SimPro 3.2.2 (September 22, 2026) fixes repeated Windows Reliability Monitor app-failure reports and shutdown error prompts. For matching symptoms, compare your installed version and review the supported manual update; preserve genuine fault evidence. For display or game-data problems, check the installed generation and supported hardware: SimPro 3.2.0 (August 19, 2026) improved DPI scaling, stability and EVO data; 3.2.1 (August 25) corrected scaling, iRacing left-rear tyre temperature/left-front wear, and Alpha angle-display stutter. Follow SIMAGIC's update instructions manually. Never run recovery during a firmware update or when its completion is uncertain. PitMedic closes the known SimPro 2, SimPro 3, and SimPro daemon process set, relaunches the validated installed generation, and verifies that it stays running. PitMedic does not flash firmware, downgrade, recalibrate or change profiles.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close the known SimPro 2, SimPro 3, and daemon processes",
                "Relaunch the validated SimPro executable",
                "Verify that SimPro Manager remains running"
            }),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.AsetekRaceHub,
            "companion-asetek-clean-recovery",
            "Recover Asetek RaceHub",
            "RaceHub app and elevated-helper clean recovery",
            "RaceHub 4.5.1 (September 24, 2026) fixes steering-wheel input stopping after a rotary is turned, missing LMU TC/ABS data and EVO DRS data. Compare your version and exact symptom, follow Asetek's supported update manually, then retest the control or display. PitMedic closes the RaceHub app and its known elevated helper, relaunches the validated installed app, and verifies that it stays running.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close RaceHub and its known elevated helper",
                "Relaunch the validated RaceHub executable",
                "Verify that RaceHub remains running"
            }),
        new CompanionRecoveryDefinition(
            CompanionSoftwareKind.VrsDirectForce,
            "companion-vrs-clean-recovery",
            "Recover VRS DirectForce",
            "Confirmed configuration-app crash or stale-process recovery",
            "PitMedic closes only the VRS configuration-app process, relaunches the validated installed app, and verifies that it stays running.",
            new[]
            {
                "Confirm every supported simulator is closed",
                "Close the remaining VRS configuration-app process",
                "Relaunch the validated VRS executable",
                "Verify that the VRS app remains running"
            })
    };

    internal static bool IsMoza(string game) =>
        CompanionSoftwareDefinition.Supported.Any(software =>
            software.Kind == CompanionSoftwareKind.MozaPitHouse
            && software.DisplayName.Equals(game, StringComparison.OrdinalIgnoreCase));

    internal static bool IsReplacement(IncidentRecord incident, DateTimeOffset processStarted) =>
        processStarted > (incident.SessionStarted == default ? incident.IncidentTime : incident.SessionStarted);

    public static CompanionRecoveryDefinition For(CompanionSoftwareKind kind) =>
        Supported.First(item => item.Kind == kind);

    public static bool IsSupportedRepairId(string repairId) =>
        !string.IsNullOrWhiteSpace(repairId)
        && Supported.Any(item => item.RepairId.Equals(repairId, StringComparison.OrdinalIgnoreCase));
}
