# Pending update implementation — December 4, 2026

Target app version: 1.0.0.15. Baseline: 87befe28bc2e87d9c6adeffec12d4f92d29c2029.
Public release metadata remains 1.0.0.14 until the protected release workflow
publishes the installer and its generated website/update metadata PR.

## Implemented scope

| Work | Implementation and paired guide |
| --- | --- |
| Quiet Last Session reports and thermal statistics | Previously merged in #224; ships with this batch. Updated Windows thermal/network explanations. |
| LMU plugin isolation | Byte-preserving immediate numeric switch editor supports the intentional padded key and legacy spelling; rejects ambiguity, skips disabled switches, preserves nested options. Uses the scoped transaction, retained backup and Restore. Updates `lmu-plugin-conflict`. |
| Graphics-reset evidence | Removes generic-crash fallbacks in four sims and reconstructs saved recommendations. EVO/ACC generic fatal logs still produce findings. Updates the four matching display guides. |
| iRacing renderers | Resolves one failing named mode or requires an explicit Repair Tools choice. Uses a one-file transaction and Restore; preserves other modes, legacy source and wildcard copies. Updates `iracing-renderer-config`. |
| iRacing Steam Error 49 | Verified Steam identity is required; first action only starts validation. Legacy direct executor also verifies first without deleting track folders or metadata. Updates `iracing-track-loading-errors`. |
| RaceRoom HTTP 503 | Separate service-unavailable finding, with no cache plan unless an independent local cache failure is present. Applies to live matching, post-session signatures and saved recommendations. Updates `raceroom-browser-cache`. |
| iRacing SimHub | Explicit missing-data request changes only an existing `[Misc] irsdkEnableMem` 0 to 1. Encoding, comments, logging and UTF-8 choices are preserved. New `iracing-simhub-data-config` guide, gated to 1.0.0.15. |
| iRacing UI access | Separate UISafe and blank/frozen-UI requests. UISafe uses one-key transaction/Restore. Current-user cache reset is bounded, rejects links, preserves originals and provides Restore; the service restart and sign-out side effects are described. Updates both UI guides. |
| EVO desktop and VR | Separate one-file transactions for the active Windows Saved Games/ACE location, resolved with FOLDERID_SavedGames. No historical Documents mutation. File readback and Restore are available. Updates `ace-video-settings`. |
| Current vendor guidance | RaceRoom 0.9.9.38 and built-in shader recovery; SimPro 3.2.6; RaceHub 4.5.2; Fanatec App 1.7.2.3; original VRS utility tray visibility; precise LMU DX11 reset wording. Vendor/firmware updates remain manual. |
| Dependency maintenance | Consolidates #124, #197 and #225–#233 at their requested versions. Cloudflare plugin 1.9.2 explicitly supports Vitest 4/5. EventLog 11.0.0 contains a net10.0 assembly. |

## Validation and limitations

- Focused Scout fixtures cover padded/legacy/disabled/nested/duplicate/malformed plugin switches, BOM preservation, actual backup/Restore, selected renderer preservation, one-key INI preservation, UI-cache backup/Restore, VR-only preservation, generic/saved crash plans, service/local-cache routing and Error 49 channel qualification.
- Local .NET 10 Release builds cover the WPF app, elevated repair helper and read-only sensor helper. Required Windows CI still runs the full release, monitoring, installer and installed-prerequisite checks.
- The Linux host cannot validate Windows file-sharing semantics. The existing complete release suite stops at its original Windows locked-file assertion on this host; the focused Scout suite runs through `--scout-only`. That does not skip the complete suite in Windows CI.
- Both analytics components pass type checks, all 55 tests and deployment bundle dry runs with the upgraded dependencies. Neon type checking/bundling and repository/library/Scout regression checks also pass locally.
- Fixtures establish file changes and policy routing, not simulator/headset/wheel outcomes. Live practice, telemetry, reconnect and hardware checks are still necessary. New plugin activations and the Asetek profile mutation remain unexposed until their installation/firmware evidence is available.

## Retained blockers

The canonical list is the current section in `PENDING-UPDATES.md`. LMU/Racelab,
rFactor 2/Crew Chief, original AC/MOZA and Asetek Base Profiles still require
verified current installations or physical tests. Requested companion restart
access and remaining simulator Repair Tools require their recorded per-executor
validation. RaceRoom recovered-shader suppression requires a genuine current log;
iRacing controller-profile, Windows N media, LMU DirectInput and related hardware
investigations remain evidence tasks. This batch does not label those proposals
completed or convert vendor update guidance into automatic repairs.
