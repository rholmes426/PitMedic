# PitMedic pending updates

## Next app release · Queued

- Show separate DISM and SFC results in Findings, including earlier scans with available output. Distinguish reported damage, restart requests, incomplete results and clean scans. Keep the Windows response expandable and keep repairs subject to approval.
- Show audio service states, DNS and clock results in the app. Display sensor reports in Settings and label Steam verification requests as pending work in Steam.
- Before release, check a clean scan and a previous finding on Windows. Review the progress banner and the expanded Windows output at compact window sizes.

## 1.1.0.3 · Approved release candidate, December 26, 2026

Combined Windows [Build Validation](https://github.com/rholmes426/PitMedic/actions/runs/52028483104) passed. Version bump and signed publication remain subject to the protected workflow. The signed installation on a user's existing PC and physical wheel/headset checks remain unverified.

- Shorter prompts show the proposed repair and time estimate even without a file list. Expand sources, activity or installer checks for details. Verification failures stay visible. Windows WPF render and installer checks passed; field checks remain outstanding.
- Refresh website repair examples from the signed build when this version ships.
- Gaming hardware: consistent CPU/GPU utilization and temperatures, physical RAM and VRAM usage/capacity cards on Home, System and simulator pages; secondary clocks, power, fan and GPU temperature sensors are clearly labelled on System. No new polling or FPS claims. Correct the LHM 0.9.6 VRAM unit conversion and keep unavailable readings distinct from zero; Wide/compact Windows WPF captures and presentation tests passed; physical sensor variation remains a field check.

- First run and Settings use one checkbox for automatic downloads and a short note about anonymous usage counts. Select the linked counts to preview the data. The box starts unchecked. Continuing without checking it, pressing Escape or closing setup keeps both features off.
- Keep existing startup-check and usage preferences on upgrade. Require a new opt-in for automatic downloads. Manual checks remain available to everyone.
- Check at startup and every six hours when notifications are enabled; show an in-app banner or clickable notification-area alert. Add notification-only choice in Settings without changing anonymous usage consent or existing opt-outs. Download & install (or Install update for an already downloaded package) verifies the exact release URL, SHA-256 and trusted publisher, then launches the installer after the user's explicit action and Windows administrator approval. No installation during an active simulator session or repair; never install automatically.
- Test scope includes first-run decisions, old settings, manual checks, dismissals, failed verification, cancellation and cache changes. Real signed upgrade on an existing user's PC remains a field check.

## 1.1.0.2 · December 22, 2026

Both Scout reviews below are included in [1.1.0.2](Build/release-notes.md). The [Windows validation run](https://github.com/rholmes426/PitMedic/actions/runs/51098679627) passed 93 new repair checks, the existing regression suite and installer checks. Publication of the signed installer enables four additional Repair Tools guides and the revised repair descriptions.

- Eight corrections have regression coverage. AMS2 setup isolation stays off pending a verified 1.7 layout. Error 71 remains diagnostic pending independent session-car evidence. Permission failures no longer stop a service. Profile moves use a fixed sibling backup and preserve replacements during Restore.
- Four optional actions require approval. Test G HUB persistence after sleep, the selected iRacing farm against a control, the IPv6 switch after a manual reboot and Racelab on a single monitor. Confirm the flags on a current client. Simulators, peripherals and live service outcomes still require field checks.
- Six guidance updates are included. The RaceRoom refresh-rate edit and LMU OpenXR mask change remain validation-only. Reproduce each on current hardware before adding a repair or advertising one.
- Dependency maintenance was merged separately in #275. Repair and guidance changes were merged in #276.

## Manual Scout review, December 21, 2026

[Evidence, selection tests and acceptance criteria](Research/KnowledgeScoutReview-2026-12-21.md). See December 22 for implementation status and field checks.

| Priority | Item | Scope | Diagnostic Library |
| --- | --- | --- | --- |
| First | KS-MAN-IR-INDEX-TARGET | Stop choosing cars and tracks from unrelated log lines. Reuse single-track recovery for confirmed Error 62. Require separate session evidence for 71 and preserve shared files by default. | Update `iracing-track-loading-errors`, Update `iracing-car-loading-errors` |
| First | KS-MAN-IR-SERVICE-RESTORE | Restore a running Helper Service if a repair is interrupted. Separate Steam lock recovery from missing privileges and verify the outcome of both service commands. | Update `iracing-content-file-locked`, Update `iracing-missing-file-privileges`, Update `iracing-helper-service`, Update `iracing-ui-cache` |
| Fix | KS-MAN-IR-EXACT-LOAD | Require exact loading codes for 3 and 49, including saved findings. Stop offering a whole-profile move from a path or numeric prefix. Reserve a profile reset for confirmed last-resort use. | Update `iracing-loading-error-3`, Update `iracing-track-loading-errors` |
| Fix | KS-MAN-RR-ACTIVE-ROOT | Identify one RaceRoom profile before clearing graphics, shader or browser data. Block a whole-profile move if the active root is ambiguous. | Update `raceroom-graphics-config`, Update `raceroom-shader-cache`, Update `raceroom-browser-cache`, Update `raceroom-user-config` |
| New | KS-MAN-IR-RACELAB-DISPLAY | For an invisible Racelab overlay on a single monitor, offer a reversible change to only the fullscreen and border flags. Keep VR, window geometry and other settings intact. | New `iracing-racelab-overlay`, Update `iracing-renderer-config` |
| Validate | KS-MAN-RR-REFRESH | Reproduce the unsupported refresh-rate symptom and verify the current XML format and supported monitor mode before testing a one-setting edit. | Update `raceroom-graphics-config` |
| Guidance | KS-MAN-EVO-0102-FFB | Explain expected menu, map and pause behavior in 0.10.2 and retest shifting and force feedback on track before changing wheel settings. | Update `ace-companion-update-guidance` |

## Manual Scout review, December 18, 2026

[Evidence, code paths, rollback and acceptance tests](Research/KnowledgeScoutReview-2026-12-18.md). See December 22 for implementation status and field checks.

| Priority | Item | Scope | Diagnostic Library |
| --- | --- | --- | --- |
| Fix first | KS-MAN-AMS2-PROFILE-TARGET | Repair the missing default.sav route and limit it and controller recovery to one verified account. Suppress Steam and whole-profile fallbacks for these faults. | Update `ams2-default-profile`, Update `ams2-controller-config`, Update `ams2-user-profile` |
| Fix | KS-MAN-AMS2-SETUP-TARGET | Distinguish expected setup behavior from a failed load. Stop selecting all legacy setup folders and verify the active format before isolating one file. | Update `ams2-tuning-setups` |
| Fix | KS-MAN-AMS2-VR-TARGET | Require one implicated VR XML file. Preserve the other runtime and settings. | Update `ams2-vr-config` |
| Fix | KS-MAN-LMU-DX11-TARGET | Limit graphics recovery to one verified active INI. Exclude archived and unrelated files in both app and helper. | Update `lmu-startup-config` |
| New | KS-MAN-GHUB-SAVE-ATTR | For settings lost after sleep or restart, offer to clear only a verified read-only flag on the affected G HUB settings files. | New `companion-logitech-ghub-settings-save`, Update `companion-logitech-ghub-service-recovery` |
| New | KS-MAN-IR-FARM-ROUTE | After paired route comparisons, test IPv4 on one selected iRacing farm. Keep global networking and other exclusions intact. | New `iracing-ipv6-farm-routing`, Update `iracing-socket-connection` |
| New | KS-MAN-IR-IPV6-START | For a verified boot timing problem, offer the installation core.ini service-start setting with approval, manual reboot and Restore. | New `iracing-ipv6-service-start`, Update `iracing-helper-service` |
| Validate | KS-MAN-LMU-XR-MASK | Reproduce the cropped OpenXR black border on a current build before testing the single hidden-area mask switch. | New `lmu-openxr-hidden-area-mask` |
| Guidance | KS-MAN-IR-HPR-PATCH1 | Check 2027 Season 1 Patch 1 before changing P-HPR settings or diagnosing network loss. Retain the separate 360 Hz and legacy ownership tests. | Update `companion-simagic-clean-recovery`, Update `windows-network-health` |
| Guidance | KS-MAN-LMU-1502 | Check the 1.5.0.2 fixes for recurring FFB pauses, replay loading and HUD crashes before a reset. | Update `lmu-controller-config`, Update `lmu-vendor-update-guidance` |
| Guidance | KS-MAN-RR-09942 | Explain the standing-start fix and one-time manual clutch-assist change in 0.9.9.42. | Update `raceroom-loading-ffb-update-guidance` |
| Guidance | KS-MAN-SIMHUB-91313 | Separate SimHub startup and CPU problems fixed in 9.13.13 from a disabled iRacing data feed. | Update `iracing-simhub-data-config` |
| Guidance | KS-MAN-WIN-DEC26-081F | Explain the Windows 11 December update mitigation only after checking the KB, code and history. Event 20 alone is insufficient. | Update `windows-background-health` |

## Signed 1.1.0.1 — December 11, 2026

### MOZA Pit House recovery

- PitMedic skips a recovery prompt and restart when a newer Pit House process is already running. The original finding stays available for review.
- When PitMedic closes a companion process during recovery, the monitor ignores that specific exit once. A different process or a new session with a reused process ID is still monitored.
- Release policy tests cover process identity, failed close attempts, expired markers and replacement detection. A read-only Windows check verified detection against a running copy of Pit House with simulated incident times. A full crash and restart with connected wheel hardware remains untested. No known compatibility blocker.

The [signed release workflow](https://github.com/rholmes426/PitMedic/actions/runs/48928610901) verified the Windows app, both helpers and installer. See [PitMedic 1.1.0.1](https://github.com/rholmes426/PitMedic/releases/tag/v1.1.0.1) for the downloads and checksums.

## Signed 1.1.0.0 — December 11, 2026

- Home opens the outstanding finding that needs review and summarizes the last session and live hardware. System contains Windows health, repair tools, PC details and detected companion software.
- Findings brings review and history into the app with software and status filters. Existing records still open through the repair review flow.
- Simulator pages show the last session first, with separate temperature and GPU power traces. Dialogs and navigation share a graphite palette, restrained blue accents and sentence-case labels.
- The [signed release workflow](https://github.com/rholmes426/PitMedic/actions/runs/48818888330) verified the app, both helpers, and the Windows installer. See [PitMedic 1.1.0.0](https://github.com/rholmes426/PitMedic/releases/tag/v1.1.0.0) for the downloads and checksums.

## Signed 1.0.0.16 — December 7, 2026

[Scout evidence and acceptance criteria](Research/KnowledgeScoutReview-2026-12-06.md). The three repair changes from the December 6 review shipped in [PitMedic 1.0.0.16](https://github.com/rholmes426/PitMedic/releases/tag/v1.0.0.16). The [protected release workflow](https://github.com/rholmes426/PitMedic/actions/runs/47856770942) verified the signed Windows app, helpers and installer. Regression tests use simulated incidents and real temporary files. Installed-game and wheel retests are still outstanding.

| Queue item | Implementation and coverage | Diagnostic Library |
| --- | --- | --- |
| KS-MAN-AMS2-CHAMP-SCOPE | Isolate the single save named by a championship failure. A requested blank-menu check requires one profile and one literal `.sav`. Restore preserves replacement progress. | Updated `ams2-championship-state` |
| KS-MAN-IR-SINGLE-CONTENT-FIRST | For exact Error 22, 61 or 72 and one named car or track, preserve that folder and launch the updater on a verified direct Program Files install. Restore, retry protection and failed updater handoff are covered. Further index recovery requires a separate diagnosis. | Updated `iracing-car-loading-errors` and `iracing-track-loading-errors` |
| KS-MAN-ACC-TRUEFORCE-ROUTING | Prefer the manufacturer-specific test when current or saved evidence identifies it. Preserve binding contents and encoding when editing the one existing switch, with Restore in Repair Tools. | Updated `acc-trueforce` and `acc-controls` |
| KS-MAN-AC-CREWCHIEF-ENABLE | Manual setup and a stock-race spotter check are documented. Automatic activation remains open pending verification of the installed module, active INI, spotter calls and Restore on a current installation. | Added `ac-crewchief-spotter` |
| KS-MAN-SIMHUB-LED-91310 | Documented the 9.13.11 hotfix for the wrong startup LED profile in 9.13.10 and how to retest it. | Updated `iracing-simhub-data-config` |
| KS-MAN-LMU-FFB-BIND | Documented the in-game Reset FFB command for missing force feedback when the wheel and pedals still respond. | Updated `lmu-controller-config` |

## Signed 1.0.0.15 — December 4, 2026

[Signed release](https://github.com/rholmes426/PitMedic/releases/tag/v1.0.0.15)
and [protected signing run](https://github.com/rholmes426/PitMedic/actions/runs/47394607988).
Publication synchronizes the GitHub README, website download, updater and
Diagnostic Library. Windows release, monitoring and installer checks passed.
[Live publication verification](https://github.com/rholmes426/PitMedic/actions/runs/47396556382)
confirmed the README, latest release, homepage, updater, download and SHA-256 agree.
See [implementation and validation record](Research/PendingUpdateImplementation-2026-12-04.md).

- Includes the previously merged quieter Last Session reports, visible-range temperature statistics and conservative packet-counter guidance.
- Implements the five December 3 corrections: LMU immediate plugin switches; evidence-qualified four-sim graphics plans; one-mode iRacing renderer recovery; Steam Error 49 verification before any content mutation; and RaceRoom service/local-cache separation. Old recommendations are reconstructed where required.
- Adds explicit, restorable iRacing SimHub, UISafe, UI-cache and renderer actions, plus separate EVO desktop/VR file recovery in the Windows Saved Games location.
- Publishes the paired app knowledge, guide explanations and generated Diagnostic Library, including the new iRacing/SimHub guide. Existing updated guides label their version-specific behavior.
- Merges all 11 dependency proposals in one tested batch and closes the superseded PRs. The Cloudflare plugin now supports Vitest 5; no forced peer overrides are used. EventLog 11 includes a .NET 10 assembly.
- Publishes the queued RaceRoom, SIMAGIC, Fanatec, Asetek, VRS and LMU startup guidance.
- Deploys the analytics maintenance batch and Neon function deployment 9. Database-backed health passes; summary, details and dashboard endpoints remain authenticated.

### Still awaiting real installation or hardware evidence

These proposals are not shipped executable repairs. The historical review tables
below retain their original proposal text; this section is the current status.

| Queue item | Remaining requirement |
| --- | --- |
| LMU Racelab plugin enablement | Verified current Racelab install/DLL and configuration fixtures; live missing-data and Restore retest |
| rFactor 2 / Crew Chief plugin enablement | Trusted installed plugin identity and current client fixture; stock-session telemetry and Restore retest |
| Original AC / MOZA module activation | Verified vendor-shipped module-to-INI mapping, global Python state, installed-module identity and live output |
| Asetek exact Base Profiles recovery | Verified current layout, wheelbase power-off and observable updater/firmware exclusion; physical reconnect and Restore retest |
| Requested Fanatec/G HUB restarts and remaining ACC/AMS2/RaceRoom Repair Tools access | Installed executable/updater validation and per-executor transaction/Restore validation before exposing new request paths |
| RaceRoom built-in shader recovery suppression | A current log proving same-launch failure, built-in recovery and successful continuation |
| Other retained Windows, controller/profile, Simagic and Simucube investigations | The evidence and hardware requirements in the corresponding research records remain open |

## Manual Scout review, December 3, 2026, second pass

[Evidence, reproduced cases, implementation scope and acceptance tests](Research/KnowledgeScoutReview-2026-12-03-2.md). Three new repair proposals, five corrections, two validation leads and one guidance update. All guide changes are proposed for the corresponding implementation or guidance review.

| Priority / ID | Work to queue | Diagnostic Library deliverable |
| --- | --- | --- |
| First · KS-MAN-LMU-PLUGIN-SWITCH | Fix plugin isolation skipping the documented leading-space key, counting zero as changed and touching nested settings. Test actual plugin entries and Restore. | Update `lmu-plugin-conflict` |
| First · KS-MAN-SIM-GRAPHICS-EVIDENCE | Require graphics-specific evidence or an explicit display symptom before a reset in EVO, RaceRoom, ACC and AMS2. Preserve crash alerts and re-evaluate saved plans. | Update `ace-video-settings`, `raceroom-graphics-config`, `acc-game-user-settings`, `ams2-graphics-config` |
| First · KS-MAN-RR-503-ROUTING | Keep a plain HTTP 503 as a service finding. Require separate local cache evidence for BrowserData reset in live logs, post-session detection and saved incidents. | Update `raceroom-browser-cache` |
| Correction · KS-MAN-IR-RENDERER-MODE | Scope renderer recovery to the affected Monitor, OpenXR, OpenVR or Oculus profile. Preserve other modes and wildcard-matching backups. | Update `iracing-renderer-config` |
| Correction · KS-MAN-IR-49-FIRST-VERIFY | Verify Steam files first for confirmed Steam Error 49. Keep track folders and metadata intact on that first attempt, then recheck the same track. | Update `iracing-track-loading-errors` |
| New repair · KS-MAN-EVO-VR-VIDEO | Back up and regenerate only the active `vr.videosettings`. Test a real headset, a positive VR-file error, desktop preservation and Restore. | Extend `ace-video-settings` |
| New repair · KS-MAN-RF2-SHARED-MEMORY | For absent Crew Chief telemetry, enable only the verified installed, disabled rF2 shared-memory plugin. Verify live data after restarting rF2. | New `rfactor2-shared-memory-telemetry` |
| New repair · KS-MAN-AC-MOZA-APP | For original AC telemetry, activate only the verified installed MOZA module. Confirm the shipped module mapping, preservation of all other modules and live output. | New `ac-moza-telemetry` and cross-link `companion-moza-clean-recovery` |
| Validate · KS-MAN-IR-CONTROL-PROFILE | Identify active and shared profiles in current iRacing before designing a per-profile controller recovery. | Proposed new `iracing-controller-profile` |
| Validate · KS-WIN-N-MEDIA | Reproduce a named missing media dependency on Windows N, establish edition/capability checks and isolate the result from other runtime changes. | Proposed new `windows-n-media-components` |
| Guidance · KS-MAN-VRS-TRAY | For the original DirectForce utility, check whether a working process has minimized to the tray after its splash. | Update `companion-vrs-clean-recovery` |

## Full manual Scout review - December 3, 2026

[Evidence, full product coverage, executable comparison and validation plans](Research/KnowledgeScoutReview-2026-12-03.md).
This review adds no newly qualified automatic repair. It records one detection
validation candidate and three guidance updates without changing app behavior or
publishing Diagnostic Library pages.

| Priority / ID | Work and next validation | Diagnostic Library deliverable / status |
| --- | --- | --- |
| Validation - KS-MAN-RR-SELF-RECOVERY | Capture a current RaceRoom 0.9.9.34+ log proving an initial shader-cache/compile failure, built-in rebuild/retry and successful continuation in the same launch. Only then suppress or resolve the redundant PitMedic cache finding; retain it for ambiguous, repeated or unrecovered failures. | Proposed updates to `raceroom-shader-cache` and `raceroom-loading-ffb-update-guidance`; no public change yet |
| Guidance - KS-MAN-RR-09938 | Replace the queued 0.9.9.31-only note with current 0.9.9.38 guidance for regional-format loading, low-memory/older-GPU UI fallback, competition loading, controller profile and Fanatec cases. Keep the built-in shader recovery distinct from PitMedic's approval-gated cache reset. | Proposed updates to `raceroom-loading-ffb-update-guidance` and `raceroom-shader-cache` |
| Guidance - KS-MAN-SIMPRO-326 | Match SIMAGIC SimPro 3.2.6 and the exact GT Neo restart, telemetry-compatibility or EVO Pro torque symptom. Keep device/firmware updates manual and distinct from process recovery. | Proposed update to `companion-simagic-clean-recovery` |
| Guidance - KS-MAN-RACEHUB-452 | Match Asetek RaceHub 4.5.2 and affected hardware for Initium maximum-brake or sequential mis-shift fixes. Keep bootloader/firmware failures outside the queued exact Base Profiles recovery. | Proposed update to `companion-asetek-clean-recovery`; revalidates `KS-MAN-AS-RACEHUB-CACHE` |

The best retained implementation batch remains `KS-MAN-IR-UI-REQUEST`,
`KS-MAN-LMU-RACELAB-TELEMETRY`, `KS-MAN-AS-RACEHUB-CACHE` and
`KS-MAN-IR-SIMHUB`. Each keeps its paired app and Diagnostic Library work.

## Signed 1.0.0.14 — November 27, 2026

[Signed release](https://github.com/rholmes426/PitMedic/releases/tag/v1.0.0.14)
and [protected signing run](https://github.com/rholmes426/PitMedic/actions/runs/46070172478).
The release publication synchronizes the download, updater, README and eight
Windows Diagnostic Library guides.

### Windows repair tools and silent thermal reports

- Home → Windows repair tools supports an explicit request without a simulator: DISM/SFC verification, system file repair, resolver-cache refresh, starting stopped Windows audio services, and Windows clock synchronization.
- Every action requires approval and the protected helper revalidates the fixed plan. Verification results are distinct from a repair. The shared OS repair actions preserve their logs; users retest the actual symptom. No service is stopped for the new audio action.
- Simulator Last Session now includes a silent thermal report from valid Intel DTS thermal-headroom observations and supported NVIDIA NVML thermal-slowdown flags. Retains the per-session result across app restarts and reports unavailable signals. No thermal popup, tray notification, focus change or crash incident. AMD CPU/GPU and Intel GPU thermal-limit providers need further hardware-specific validation.
- Six matching Diagnostic Library guides ship with 1.0.0.14: `windows-integrity-check`, `windows-system-file-integrity`, `windows-dns-cache-recovery`, `windows-audio-service-recovery`, `windows-time-sync`, `windows-thermal-limiting`.
- Remaining Windows research includes VC14 and legacy DirectX runtime recovery, app-scoped audio mute, full audio-service restart, evidence-qualified DNS, additional shared OS failure detection, memory commit, and driver/device and storage diagnosis, and current KB/build matching. Existing queued items retain their validation requirements.
- Added PatchManagement.org, r/sysadmin and additional patch reporting to the manual source inventory. Current Google Group and AskWoody access limits are documented in the Windows review.

### Automatic Windows and network health

- Home shows automatic, local-only Windows health and network recommendations, including when no simulator is running. No manual check button, notification or focus change. A Settings option turns the checks off.
- Sim Last Session saves aggregated adapter drop, IP, gateway, DNS and local packet-counter evidence. Require repeated configuration or counter anomalies before recommending changes; no active probes, packet content, adapter identifiers, addresses or DNS names in the report.
- Idle Windows checks recommend next steps for repeatedly stopped automatic audio services, repeated DNS timeouts, NTFS corruption, repeated storage retries, WHEA errors, display resets and Windows Update installation failures. The existing audio service recovery is recommended where appropriate and remains approval-gated. No network resets, Windows servicing, clock changes or update actions are automatically triggered.
- Ships Diagnostic Library guides `windows-network-health` and `windows-background-health` and the updated audio service guide. Live-cable/Wi-Fi disconnect, real Windows service recovery and multiplayer retests remain to be verified.

## Signed 1.0.0.13 — November 21, 2026

[Signed release](https://github.com/rholmes426/PitMedic/releases/tag/v1.0.0.13)
and [protected signing run](https://github.com/rholmes426/PitMedic/actions/runs/44938571634).
The publication PR synchronizes the GitHub README, website, updater and six
new Diagnostic Library guides. Pages verifies the live installer checksum.
Windows validation includes fixture tests. Simulator behavior still needs a live
retest with iRacing, rFactor 2, or the original Assetto Corsa installed.

### iRacing Loading Error 63 detection

- Keep one iRacing log cursor across launcher, simulator startup and exit. Recognize
  the exact code in current log entries and supported Windows dialogs.
- Offer approval-gated app.ini recovery while the finding is current and keep
  a single Error 63 alert when logs and the dialog report the same issue.
- Prefer the spotter repair over generic service evidence. Ask before restarting
  the Helper Service if the process being absent is the only signal.
- Update the matching Diagnostic Library guide.

### rFactor 2 support

- rFactor 2 Steam client monitoring and a dedicated simulator page, with optional
  Studio 397 trace logs preserved for review alongside Windows crash evidence.
- **Repair Tools → Verify Steam files** requests Steam verification after approval without guessing
  a repair from a generic crash. Wait for Steam Downloads before retesting.
- **Repair Tools → Rebuild shader and track caches** backs up and clears supported
  generated cache files after approval. Restore last backup brings those files back.
- The Diagnostic Library generates the rFactor 2 section and its three guides when
  the published download reaches 1.0.0.13 or later.

### Original Assetto Corsa support

- Separate original-AC navigation/monitoring setting, tracking `acs`/`acs_x86`
  races rather than the persistent launcher or Content Manager.
- Fresh exact log/fault evidence and normal-exit safeguards; no generic mod-crash
  settings reset. Symptom-selected Repair Tools work without a crash.
- Approved, backed-up `video.ini` and `controls.ini` recovery with Restore,
  closed-launcher/Content Manager guards, and original-game Steam verification
  (244210) with an estimate, modified-stock-file warning and honest retest state.
- Three paired guides prepared: `ac-video-config`, `ac-controls-config`,
  `ac-steam-content`. Availability is gated to 1.0.0.13 or later; group, sitemap
  and homepage original-AC lineup link appear with the supporting release.
- RaceRoom Racing Experience already has app/library coverage; no duplicate added.
- Fixture regression and generation validation cover this work; live original-AC
  gameplay and wheel retests remain user/hardware validation, not claimed success.

## Windows 10/11 Scout review - November 26, 2026

[Windows evidence, executable coverage, repair proposals and validation](Research/WindowsRepairReview-2026-11-26.md). Shared Windows troubleshooting for supported simulators and companion apps is planned, including explicit symptom selection when the app never launches.

| Priority / ID | Work and next validation | Diagnostic Library deliverable / status |
| --- | --- | --- |
| Repair - KS-WIN-VC14 | Match exact named runtime failure and executable architecture; use supported, signed Microsoft v14 install/repair after approval; verify package and relaunch. | Proposed `windows-visual-cpp-runtime` |
| Repair - KS-WIN-AUDIO-MUTE | Identify one active, owned, muted Windows audio session; approve unmute, preserve other audio and support undo for that session. | Proposed `windows-app-audio-mute` |
| Reuse - KS-WIN-INTEGRITY | Offer the current DISM/SFC executor across supported apps after evidence-led integrity verification and consent. | Proposed `windows-system-file-integrity`; update `iracing-windows-integrity` |
| Repair - KS-WIN-DIRECTX-LEGACY | Validate applicable, signed vendor/Microsoft legacy runtime setup for exact missing libraries or prerequisite message on Windows 10/11. | Proposed `windows-legacy-directx-runtime` |
| Repair - KS-WIN-AUDIO-SERVICE | Recover only the two applicable Windows audio services after approval and dependency/usage checks. | Proposed `windows-audio-service-recovery` |
| Repair - KS-WIN-DNS-CACHE | Diagnose a stale resolver-cache result for a verified service hostname; refresh the cache and repeat resolution. | Proposed `windows-dns-cache-recovery` |
| Diagnostic - KS-WIN-COMMIT | Capture actual commit/limit, event 2004 and page-file/drive state; validate before proposing persistent page-file changes. | Proposed `windows-commit-exhaustion`; update `lmu-memory-allocation` |
| Validation - KS-WIN-DEVICE | Identify exact current device instance and Windows problem code; validate controlled device restart on hardware. | Proposed `windows-wheel-device-problem` |
| Diagnostic - KS-WIN-GPU-OS-BUILDS | Correlate GPU/TDR, hardware and Windows build evidence. Match documented OS update issues to installed build and device. | Proposed `windows-graphics-driver-timeout`, `windows-known-update-issues` |
| Diagnostic - KS-WIN-SAVE-STORAGE | Distinguish folder redirection, exact blocked writes, inadequate space and disk I/O events. | Proposed `windows-save-and-storage-errors`; update `iracing-could-not-find-sim` |

Planned shared platform guides are gated to the corresponding implementation.
The implementation entry above records the first manual Windows tools. Real-hardware execution and broader diagnostic validation remain pending.

## Manual Scout review - November 24, 2026

[Evidence, coverage, validation and rollback plans](Research/KnowledgeScoutReview-2026-11-24.md).

| Priority / ID | Work and next validation | Diagnostic Library deliverable / status |
| --- | --- | --- |
| Repair - KS-MAN-LMU-RACELAB-TELEMETRY | Offer an explicit missing-data check for a confirmed Racelab installation. Back up LMU's plugin configuration and enable only the existing, disabled Racelab entry when the matching installed DLL is present. Test current on-track data and Restore. | Proposed `lmu-racelab-telemetry-config`, linked from `lmu-plugin-conflict` |
| Access - KS-MAN-IR-UI-REQUEST | Expose existing UI-cache recovery and the exact Welcome-screen UISafe workaround separately. Verify updater guards, current-user targeting, consent, Restore and UI relaunch. | Proposed updates to `iracing-ui-cache` and `iracing-ui-safe` |
| Validation - KS-MAN-RF2-CONTROLLER-JSON | Capture a current launch error naming malformed active `Controller.JSON`. Validate single-file regeneration, remapping and Restore before adding a repair option. | Proposed `rfactor2-controller-config` and a link from `rfactor2-trace-log` after validation |
| Guidance - KS-MAN-FANATEC-1723 | Document the 1.7.2.3 preview fix for quick-release connection loss with the GT DD Extreme wheel in the Tuning Menu. | Queued update to `companion-fanatec-process-recovery` |

The Asetek RaceHub profile proposal and existing iRacing/SimHub memory
setting work retain their November 17 queue entries.
`KS-MAN-RR-09931` is superseded by the current `KS-MAN-RR-09938` entry above;
the 0.9.9.31 cases remain part of the same planned RaceRoom guide update.

## Manual Scout review - November 17, 2026

[Evidence, coverage, exact mutation/rollback plans and paired library work](Research/KnowledgeScoutReview-2026-11-17.md).
Source inventory expanded from 49 to 55 entries. Manual-only process retained.
Two repair proposals (one new, one revalidated), two access improvements, four
validation candidates and three guidance items; original-AC implementation above
is separate. Research proposals below are not active available repairs.

| Priority / ID | Work and next validation | Diagnostic Library deliverable / status |
| --- | --- | --- |
| First batch - KS-MAN-AS-RACEHUB-CACHE | New exact wheel/display-profile recovery; power-off, firmware/update guards, backup/Restore, detection retest | Proposed `asetek-wheel-detection-config`, linked from `companion-asetek-clean-recovery` |
| First batch - KS-MAN-IR-SIMHUB | Revalidated existing November 13 item: only existing `[Misc] irsdkEnableMem=0` to `1`; close/updater guards, consent, Restore, live data retest | Proposed `iracing-simhub-data-config`; no bundled logging-rate or encoding edit |
| Access - KS-MAN-COMPANION-REQUEST | User-requested Fanatec/G HUB recovery using validated installed executables and retained firmware/game guards | Proposed updates to `companion-fanatec-clean-recovery` and `companion-logitech-ghub-service-recovery` |
| Access - KS-MAN-SIM-REQUEST | Reach existing ACC/AMS2/EVO/RaceRoom recovery by symptom after each transaction/Restore validates | Proposed updates to `acc-controls`, `ams2-controller-config`, `ace-video-settings`, `raceroom-graphics-config` |
| Validation - KS-MAN-IR-UTF8-COMPAT | SimHub decoding advice conflicts with Trading Paints stable 2.1.5; identify consumers/released versions before any setting test | Proposed compatibility section in `iracing-simhub-data-config`; no universal encoding toggle |
| Validation - KS-MAN-AMS2-SHARED-MEMORY | Project CARS 2 memory mode documented; stable current configuration-write format unverified | Proposed `ams2-companion-telemetry-config` if a narrow action validates |
| Validation - KS-MAN-SIMPRO-HPR | Legacy SimPro 3.0.3 ownership conflict; current 3.2.4 applicability and firmware state unresolved | Proposed updates to `companion-simagic-clean-recovery` and planned `iracing-simhub-data-config` |
| Guidance - KS-MAN-LMU-STARTUP-CLAIMS | Align historical CEF claims with current Coherent layout and actual two-INI executor | Queued coordinated app knowledge and `lmu-startup-config` correction |

Existing `KS-MAN-LMU-DIRECTINPUT` is strengthened by current official advice but
still needs current file/version/hardware validation; its existing queue entry
below remains the single repair proposal. The published `lmu-controller-config`
guide adds separate manual checks now. Existing RaceRoom update guidance gains
November 11/15/17 symptom/version checks in the same website publication batch.
These two guide edits add no automatic repair. Both are published and live-verified
after PR #206: content, canonical links, collection navigation and sitemap match.
Simagic polling and Simucube Link-port hardware tests remain pending, not new.

The Pages upload succeeded in run 44247245456, but its final release check hit
GitHub's unauthenticated API rate limit (403). A follow-up scopes the existing
workflow token to that read-only API request; checksum and metadata validation
remain required. This changes no app release or download.

## Published 1.0.0.12 — app and Diagnostic Library (November 14, 2026)

The owner authorized the next signed public release. Includes the merged crash
finding window fix, three scoped configuration repairs with Repair Tools/Restore,
exact Error 77 routing and paired library content. [Scope and validation record](Research/ReleaseReview-2026-11-14.md).
Implementation PR #191 passed all required Windows, installer, installed-prerequisite,
knowledge and backend checks before merge. Protected release run
[43631490230](https://github.com/rholmes426/PitMedic/actions/runs/43631490230)
validates, signs and verifies the exact tagged app, helpers and installer.
The accompanying publication PR synchronizes the README, website, updater and
70 Diagnostic Library records; Pages verifies the live installer checksum.
Hardware-specific investigations remain pending as listed below.

## Diagnostic Library work paired with the Scout queue (November 14, 2026)

The owner explicitly requires Diagnostic Library updates alongside Scout fixes.
Each item below is part of the same implementation/release delivery as its
corresponding runtime change. The first four items ship in 1.0.0.12; the
remaining IDs are proposals pending their recorded validation.

| Scout ID | Library deliverable | Status |
| --- | --- | --- |
| KS-MAN-IR-SOCKETS | New guide `iracing-socket-connection` | Published in 1.0.0.12 with its paired guide |
| KS-MAN-LMU-INPUT | New guide `lmu-controller-config` | Published in 1.0.0.12 with its paired guide |
| KS-MAN-IR-63 | New guide `iracing-spotter-loading-error-63` | Published in 1.0.0.12 with its paired guide |
| KS-MAN-IR-77 | Update `iracing-track-loading-errors` and `iracing-car-loading-errors` with exact Error 77 routing and target limits | Published in 1.0.0.12 with the paired guide updates |
| KS-MAN-IR-SIMAGIC | New planned guide `iracing-simagic-stutter` if the scoped repair validates | Awaiting repair validation |
| KS-MAN-IR-SIMHUB | New planned guide `iracing-simhub-data-config` if current compatibility and repair validate | Awaiting repair validation |
| KS-MAN-LMU-DIRECTINPUT | Existing `lmu-controller-config` manual checks published; future `lmu-directinput-pedal-flicker` only with validated narrow repair | Current official advice obtained November 17; filename/version conflict and hardware test remain |
| Existing Simucube Link-port item | Update `iracing-simucube-link-port-ffb-guidance` when automation validates | Current published manual guidance retained |

Completion requires app knowledge/reference/lifecycle changes as applicable,
guide explanations, generated pages/database/collection/sitemap outputs,
generation/catalog checks, required CI and live publication verification.
Public claims must match the supporting released app version. See the
[playbook checklist](Knowledge/SCOUT-REVIEW.md#diagnostic-library-delivery-is-part-of-each-fix).

## Manual Scout process and repair opportunities (November 13, 2026)

Owner requested manual Scout reviews and broader sources. The GitHub cron is
removed; optional source intake is manual only. The separate ChatGPT review
remains disabled. Use [the review playbook](Knowledge/SCOUT-REVIEW.md) and
[expanded source inventory](Knowledge/manual-scout-sources.json).

[Evidence, scope, tradeoffs and acceptance criteria](Research/KnowledgeScoutReview-2026-11-13.md).
The four first-batch items below ship in 1.0.0.12. Validation/evidence
items remain proposals; they are not available automatic repairs.
Old Research proposals were checked against current executable coverage rather
than assumed shipped. Public repair claims match the released executable coverage.

| Priority / ID | Repair work | Status / remaining validation |
| --- | --- | --- |
| First batch — KS-MAN-IR-SOCKETS | Backed-up core.ini connect_sockets A/B test for exact iRacing socket errors | Shipped scoped routing, one-key edit, backups and Restore; users retest the same connection |
| First batch — KS-MAN-LMU-INPUT | Official LMU four-file controller recovery | Shipped exact four-file reset, consent, backups and Restore; live remapping remains user-verified |
| First batch — KS-MAN-IR-63 | Error 63-specific backed-up app.ini regeneration | Shipped exact error routing, one-file recovery, consent and Restore; users retest spotter loading |
| First batch — KS-MAN-IR-77 | Route Error 77 to existing content recovery | Shipped exact single-target extraction and bounded recovery; ambiguous evidence uses verification |
| Validation — KS-MAN-IR-SIMAGIC | One-setting Simagic/360 Hz stutter A/B test | Current hardware/key scope and tradeoffs; no global automatic disabling |
| Validation - KS-MAN-IR-SIMHUB | Narrow existing irsdkEnableMem=0 to 1; no logging-rate/encoding bundle | Revalidated November 17; exact edit/Restore, consent and live data test pending |
| Evidence - KS-MAN-LMU-DIRECTINPUT | Pedal-flicker fallback without resetting all bindings | Official advice rechecked November 17; current file/version conflict and hardware reproduction remain |

Existing iRacing/Simucube Link-port automation remains pending hardware validation;
its 1.0.0.11 guidance is already published and is not counted as new. New repairs
need runtime implementation and tests before app/library publication.

## Published in 1.0.0.12 — simulator crash finding window

- Opens Finding Review from the dashboard or tray for a new simulator crash dump
  or matching Windows application fault when there is no repair to offer.
- Keeps one automatic Finding Review visible at a time. Additional findings
  remain available on the dashboard and in history.
- Regression coverage checks crash dumps, matching Windows faults, clean and
  unconfirmed exits, and the existing repair path.

## Published in 1.0.0.11 — Knowledge Scout guidance (November 7, 2026)

- Adds iRacing guidance for force feedback dropouts with Simucube ActivePedals
  and a non-Simucube wheelbase. The installed iRacing configuration contains
  the vendor-documented setting. Live testing on the matching hardware is
  pending before offering an opt-in repair.
- Adds RaceRoom version checks for loading crashes and force feedback loss
  addressed in client builds 0.9.9.14 and 0.9.9.15.
- Updates Fanatec App 1.7.1.4 and Logitech G HUB 2026.7 recovery guidance.
  Vendor software updates remain manual.
- Published in the app and Diagnostic Library. No detector or repair action changes.

## Published in 1.0.0.11 — app / website visual parity (October 26, 2026)

- Aligns app typography, button and card corners, and header branding with
  pitmedic.com: Trebuchet MS body text, Segoe UI headings, compact square controls,
  the existing P icon and a subtle header divider.
- Applies the styling to the main window, settings, findings, repair and update
  dialogs, including consent and usage previews. Carbon backgrounds, lime actions
  and semantic warning/error colors remain aligned with the website.
- Validation: existing contrast/resource tests and required Windows build/render
  checks. Published in signed 1.0.0.11.

## Published 1.0.0.9 — reviewed companion guidance (October 19, 2026)

The owner explicitly authorized publishing this reviewed batch to both website and
signed app. Signed release and website/updater publication completed October 20;
the live README, release, homepage, updater and installer checksum checks passed.

- Adds SimPro 3.2.3 launch/reinstall guidance, G HUB 2026.6 wheel-input/tray-crash/
  updater guidance, and Tuner 3.2.0 output ownership/profile export/Simucube 3 FFB
  guidance to the app and existing Diagnostic Library pages.
- Preserves earlier checks, manual vendor updates and 65 library records; no new
  automatic repairs, detector suppression or Tuner process monitoring.
- Reconciles the Scout review log with shipped October guidance and records current
  decisions. Narrow shopping/spam discovery filters preserve unresolved evidence.
- Includes System.Diagnostics.EventLog 10.0.13 from dependency proposal #152.
- Local validation: 23 Scout tests, 13 release/theme tests, catalog validation and
  generated-library consistency passed. Full Windows CI remains required.
- Evidence and limitations: Research/KnowledgeScoutReview-2026-10-19.md.
- Tuner detection, SIMAGIC firmware observability, unverified Fanatec/EVO/RaceRoom
  reports, and separate analytics dependency/deployment proposals remain pending.

## Published 1.0.0.8 — fixes and diagnostic guidance (October 5, 2026)

Owner requested all pending app/website updates, the recent fixes and diagnostic
guidance, and publication. This authorizes the protected signed release and website
publication for this batch.

- Implements all six October 5 guidance groups. Five new guidance-only records
  cover LMU, EVO, AMS2, iRacing and Simucube Tuner; SimPro/RaceHub recovery explanations
  include the relevant vendor fixes. The library now contains 65 records.
- Finding reviews show version/symptom checks separately from diagnosis and repair.
  Guidance carries no detector signatures and is excluded from repair selection.
- Updates moved Simucube sources with a narrow docs.simucube.com allowlist entry;
  adds official LMU/Fanatec release indexes (28 sources). Actual runner validation
  remains required; the Fanatec forum 403 is retained separately.
- Refreshes the existing Fanatec oscillation citation to official 1.5.4.2 notes.
- Dependency proposals #124–#131 remain pending as a separate analytics batch.
  Their local preparation reached Node types 26.6.4, pg 8.23.1, Cloudflare test plugin
  1.3.6 and Wrangler 4.147.0. Automatic approval review blocked a Worker dry-run
  because the analytics destination/payload needs separate authorization. This app
  release keeps the previously validated dependency inputs and does not trigger an
  analytics deployment. No required checks or deployment controls are weakened.
- Vitest 5 proposals #132/#133 remain incompatible: plugins 1.3.5 and 1.3.6 require
  Vitest/@vitest runner/snapshot ^4.1.0. No forced install or peer override.
- Tuner automatic monitoring and SIMAGIC firmware-state detection remain unimplemented:
  verified executable/update-state evidence is still needed. No repair is retired.
- The separate Neon function production deployment remains pending its specific
  owner approval recorded below; its dependency bundle is validated with this batch.
- Validation: 13 local release/theme tests, 20 Scout tests, lifecycle/source validation
  and generated-library consistency passed. Required Windows CI and publication
  verification are tracked on PR #134 and the protected release run.

## Published 1.0.0.7 — Carbon / Lime artwork completion (October 1, 2026)

- Recolored the existing P logo to near-black, off-white and neon lime, including
  the app window, executable, desktop shortcut and tray icon asset.
- Website logos, favicon, Apple touch icon, social preview and GitHub wordmark
  use new asset URLs to avoid stale cached navy/orange artwork.
- Homepage and LMU guide captures are rendered from the current WPF markup and
  shared theme with labeled example data. No real user diagnostics are included.
- Repair progress text and footer controls use separate columns to avoid overlap.
- Button labels inherit their button foreground, preserving dark-on-lime primary
  text and red cancellation text. The Windows renderer checks primary-label contrast.
- Website changes published through PR #117; Pages run 36902476264 passed live
  release/download verification. Windows validation run 36902043450 passed.
- Owner explicitly approved signed release 1.0.0.7 on October 1, 2026.
  Signing, timestamp and installer verification passed in release run 36906341052.
  Publication PR #119 synchronizes the website, GitHub README and updater.

## Published 1.0.0.6 — Carbon / Lime theme (September 30, 2026)

- Owner selected concept 1: near-black background, dark panels, neon lime primary
  actions, yellow warnings, orange accents and red errors.
- Shared app brushes cover Home, simulator pages, settings, findings and repair
  dialogs. Dark checkbox, list, tooltip and text-entry surfaces retain readability.
- Website palette covers the homepage, simulator guides and Diagnostic Library;
  its generator preserves the new two-tone textual wordmark. Existing genuine
  product screenshots and installed icon artwork are retained, not AI-recreated.
- No monitoring, repair, privacy, updater or release-version behavior changes.
- Validation: PR #114 passed Windows compilation, installer validation, all required
  Build Validation jobs and automated contrast/resource tests in run 36749040780.
  Local interactive visual rendering was blocked by runtime socket permissions.
- Website published through PR #114; deployment and live release/checksum validation
  succeeded in run 36749437751.
- Owner explicitly approved the signed app update on September 30, 2026.
  Version 1.0.0.6 passed protected signing, timestamp and installer verification in
  [release run 36805995891](https://github.com/rholmes426/PitMedic/actions/runs/36805995891).
  Publication PR #116 synchronizes the website, README and updater; its Pages run
  verifies the live release links and downloaded installer checksum after merge.

Public app baseline: **1.0.0.12**, published November 14, 2026.

Previous app baseline: **1.0.0.11**.

Previous app baseline: **1.0.0.8**, published October 6, 2026 (Pacific).

Previous app baseline: **1.0.0.7**, published October 1, 2026 (Pacific).

Previous app baseline: **1.0.0.6**, published September 30, 2026 (Pacific).

Previous app baseline: **1.0.0.5**, published September 27, 2026 (Pacific).
Publication metadata PR #112 and subsequent theme website PR #114 are merged.

Previous app baseline: **1.0.0.4**, published September 22, 2026.
The app, helpers and installer passed signed verification in
[release run 35680498864](https://github.com/rholmes426/PitMedic/actions/runs/35680498864).
Implementation PR #101 and publication metadata PR #102 are merged.
Final README, website, updater, installer URL and downloaded SHA-256 verification
passed in [Pages run 35767900939](https://github.com/rholmes426/PitMedic/actions/runs/35767900939).
The Neon function dependency deployment remains pending separate approval below.

Previous app baseline: **1.0.0.3**, published September 19, 2026.
The signed app, helpers and installer passed verification in [release run 35459555625](https://github.com/rholmes426/PitMedic/actions/runs/35459555625).
[Publication PR #82](https://github.com/rholmes426/PitMedic/pull/82) merged the README,
website and updater update. [Deployment run 35487314338](https://github.com/rholmes426/PitMedic/actions/runs/35487314338)
passed the final live release and installer checksum verification.
The September 14 items below are release history; the two blocked Vitest 5 upgrades remain deferred.

## Approved 1.0.0.5 — confirmed process exits (September 27, 2026)

- Owner explicitly requested the cross-simulator patch and signed public publication.
- Use a retained Windows process handle and confirmed termination for all six sims
  and companion apps; failed status queries no longer become exits.
- Suppress automatic simulator repairs while a simulator process is present.
- Filter legacy code-259 abnormal-exit records only when saved failed-repair evidence
  confirms the same simulator was still running. Preserve original evidence on disk.
- Stop presenting interrupted captures as manual snapshots or counting snapshots as issues.
- Regression coverage includes repeated live polling, genuine exit codes including 259,
  all supported sims, real-fault preservation and missing/corrupt evidence.
- Windows process regression tests, all component builds, installer packaging and installed
  driver-prerequisite validation passed on the code changes; final documentation CI pending.
- An isolated audit using the actual incident loader retained all 1,324 original incident files,
  excluded 1,261 unsupported exit diagnoses and grouped 33 repeated Windows-evidence records
  into one diagnostic-only finding. The separate Windows-evidence record was preserved.
- Signed publication completed in run 36379233517; publication metadata PR #112 merged.

## Published — website titles, keywords and link building (September 21, 2026)

- Updated homepage title/H1, six simulator titles/intros and natural topic headings.
- Added descriptive homepage guide links and README links to the website and relevant help pages.
- Prepared a sourced link-building plan and OverTake outreach draft in
  `Research/SEO-Link-Plan-2026-09-21.md`; no external messages or submissions sent.
- Published September 22 through PR #100; Pages run 35679986329 passed live
  release and installer checksum verification. No outreach was sent.

## Shipped in 1.0.0.4 — iRacing repair selection consistency (September 20, 2026)

- Remove the generic `iracing-electron` logger-name match from UI-cache repair detection.
- Use shared evidence-based iRacing repair selection during capture, saved-finding review,
  and elevated validation. Reassess older stored recommendations, including clearing
  unsupported stale repairs, while preserving captured evidence.
- Preserve narrow diagnostic signatures, elevated allowlists, independent plan reconstruction,
  and approval for Windows-wide operations. A connection reset does not establish cache corruption.
- Add regression coverage for an application fault followed by a launcher connection reset,
  genuine UI/EAC faults, legacy findings, and stale or altered saved recommendations.
- Owner approved publishing pending app updates on September 22, 2026. Included
  in the signed 1.0.0.4 release; all 20 synthetic regression scenarios passed.

## Approved 1.0.0.4 maintenance batch — September 22, 2026

The owner requested publication of pending app updates, authorizing the protected
signed app release and website publication for this batch. Automatic approval
review requires separate approval for the Neon analytics deployment.

- Includes iRacing repair PR #85, with all 20 regression scenarios retained.
- Includes 12 compatible dependency proposals: #86–#91, #94–#99.
  Node types 26.6.1 in all three services; Neon Functions 0.11.0; Cloudflare test
  plugin 1.1.12 and Wrangler 4.134.0; setup-python 7, upload-artifact 7,
  configure-pages 6 and setup-dotnet 6. Full combined validation passed in
  run 35680242948 and again in the protected release workflow.
- Vitest 5 proposals #92/#93 remain excluded: plugin 1.1.12 declares ^4.1.0 peers.
- SIMAGIC firmware observability and unresolved Scout evidence remain pending;
  they are not implemented fixes ready for publication.
- Collector/dashboard deployment triggered by the merge passed in run 35680474216.
- Neon function deployment was blocked by automatic approval review and remains
  pending separate owner approval. The validated Functions 0.11.0 bundle from
  run 35680242948 is prepared; the existing production function remains deployed.
- Standing website-only publication approval is recorded in Build/RELEASING.md.
  App releases and analytics deployments still require explicit approval.

## Approved 1.0.0.3 release — September 19, 2026

The owner requested processing pending updates and publishing the app. This authorizes
the protected signed release and its required collector, dashboard and website deployments.
Implemented and merged in [PR #81](https://github.com/rholmes426/PitMedic/pull/81).
Required Windows Build Validation passed. The collector migration and dashboard
[deployment](https://github.com/rholmes426/PitMedic/actions/runs/35459486295) succeeded
before signed app publication. The protected release workflow completed successfully.

- Integrated usage PR #78 and the complete review record from #80 without discarding either branch's work.
- Implemented guidance proposals KS-20260918-AMS2-SHIPPED, AMS2-SETUPS, GHUB and SIMPRO;
  refreshed vendor evidence September 19 and regenerated all 60 Diagnostic Library records.
  No detector signatures, automatic repair actions or lifecycle states change.
- Included eight compatible dependency proposals: EventLog 10.0.12 (#75), Node types
  26.5.1 in all three services (#14/#16/#74), Cloudflare test plugin 1.1.8 (#24/#28),
  and Wrangler 4.131.1 (#26/#27). Lockfiles resolve these tested versions.
- Vitest 5 (#19/#20) remains blocked: plugin 1.1.8 still requires Vitest ^4.1.0.
- The SIMAGIC firmware-interruption audit remains pending. The executor closes the
  declared SimPro process set but has no proven firmware-state signal. Added explicit
  user guidance not to recover during flashing or uncertain completion; this is not
  an automatic firmware guard. A guard requires reliable observability and active/unknown
  update tests before implementation. No fix is retired or marked human-approved.
- All inaccessible/uncertain Scout evidence remains pending as recorded in the September 18 report.
- Local release/Scout tests pass (8 + 20); catalog validates 60 repairs and 26 sources.
  Required Windows CI, installer prerequisite checks and production analytics deployment passed.
  Interactive Windows visual smoke testing is unavailable in this Linux workspace.

## Shipped in 1.0.0.3 — optional usage reliability

- Check reporting every 15 minutes while running, including while minimized to the tray; retry failed unchanged reports hourly.
- Add a separate opt-in first-launch report for new local profiles. Preserve state across upgrades; exclude existing profiles; deduplicate retries with a one-time receipt retained for at most the 90-day reporting window.
- Show first launches separately from active profiles and downloads; remove misleading monthly-first-seen install emails.
- Shorten the first-launch consent dialog and Settings explanation; retain No thanks, the payload preview, privacy details and all existing choices.
- The backward-compatible collector route and database migration deployed successfully before app distribution.
- Windows visual smoke check remains for the next requested build.

The owner approves development pushes and validation for requested changes. Keep
fixes and updates queued together; deliver a build only when requested, without a
separate ZIP or installer for each fix. Signing and public release require explicit
owner approval.

## Shipped in 1.0.0.2 — Steam window control

| Change | Implementation and validation | Tracking |
| --- | --- | --- |
| Hide Steam only during repair startup; let the user reopen it and preserve subsequent window choices. Update repair messages to match. | Merged into main. Eight Steam regression scenarios and the full required Windows Build Validation passed. A live Steam desktop smoke check remains for the next requested test build. | [PR #72](https://github.com/rholmes426/PitMedic/pull/72) |

## Approved dependency batch

All 19 proposals below are approved for the next update. Seventeen are prepared on
`codex/queued-dependency-updates`; their combined CI results are tracked on the batch
pull request. Two Vitest 5 proposals remain queued with a compatibility blocker.

The 17 prepared proposals merged in PR #73 on September 14, 2026, triggering the
existing website and analytics deployment workflows. Verify their production run
results before marking deployment complete.

| Area | Dependency | Current -> requested | Status | Proposal |
| --- | --- | --- | --- | --- |
| Workflows | actions/deploy-pages | 4 -> 5 | Merged in #73 | [#11](https://github.com/rholmes426/PitMedic/pull/11) |
| Workflows | actions/checkout | 4 -> 7 | Merged in #73 | [#12](https://github.com/rholmes426/PitMedic/pull/12) |
| Workflows | actions/upload-pages-artifact | 3 -> 5 | Merged in #73 | [#13](https://github.com/rholmes426/PitMedic/pull/13) |
| Worker | @types/node | 24.13.3 -> 26.4.1 | Merged in #73 | [#14](https://github.com/rholmes426/PitMedic/pull/14) |
| Workflows | actions/download-artifact | 4 -> 8 | Merged in #73 | [#15](https://github.com/rholmes426/PitMedic/pull/15) |
| Dashboard | @types/node | 24.13.3 -> 26.4.1 | Merged in #73 | [#16](https://github.com/rholmes426/PitMedic/pull/16) |
| Workflows | actions/setup-node | 4 -> 7 | Merged in #73 | [#17](https://github.com/rholmes426/PitMedic/pull/17) |
| Backend | typescript | 5.9.3 -> 7.0.2 | Merged in #73 | [#18](https://github.com/rholmes426/PitMedic/pull/18) |
| Worker | vitest | 4.1.11 -> 5.0.0 | Blocked: Cloudflare plugin compatibility | [#19](https://github.com/rholmes426/PitMedic/pull/19) |
| Dashboard | vitest | 4.1.11 -> 5.0.0 | Blocked: Cloudflare plugin compatibility | [#20](https://github.com/rholmes426/PitMedic/pull/20) |
| Backend | esbuild | 0.25.12 -> 0.28.2 | Merged in #73 | [#21](https://github.com/rholmes426/PitMedic/pull/21) |
| Worker | typescript | 5.9.3 -> 7.0.2 | Merged in #73 | [#22](https://github.com/rholmes426/PitMedic/pull/22) |
| Backend | @types/node | 24.13.3 -> 26.4.1 | Merged in #73 | [#23](https://github.com/rholmes426/PitMedic/pull/23) |
| Dashboard | @cloudflare/vitest-plugin | 1.1.2 -> 1.1.3 | Merged in #73 | [#24](https://github.com/rholmes426/PitMedic/pull/24) |
| Backend | @neon/functions | 0.8.0 -> 0.9.0 | Merged in #73 | [#25](https://github.com/rholmes426/PitMedic/pull/25) |
| Worker | wrangler | 4.127.1 -> 4.128.0 | Merged in #73 | [#26](https://github.com/rholmes426/PitMedic/pull/26) |
| Dashboard | wrangler | 4.127.1 -> 4.128.0 | Merged in #73 | [#27](https://github.com/rholmes426/PitMedic/pull/27) |
| Worker | @cloudflare/vitest-plugin | 1.1.2 -> 1.1.3 | Merged in #73 | [#28](https://github.com/rholmes426/PitMedic/pull/28) |
| Dashboard | typescript | 5.9.3 -> 7.0.2 | Merged in #73 | [#29](https://github.com/rholmes426/PitMedic/pull/29) |

### Compatibility blocker

The published npm metadata for `@cloudflare/vitest-plugin@1.1.3` requires Vitest,
`@vitest/runner`, and `@vitest/snapshot` **^4.1.0**. The latest stable plugin,
**1.1.13**, still declares that same requirement when rechecked on September 20, 2026.
Both projects therefore retain their working Vitest **4.1.11** lockfile versions.

Before including #19 and #20, obtain a Cloudflare plugin release that explicitly
supports Vitest 5, then regenerate both lockfiles and rerun type checks and all
Worker/Dashboard tests. Do not use forced installs, legacy peer dependency mode,
or peer overrides to hide this conflict.

### Validation

- Worker: TypeScript 7 checks, all 15 tests, and deployment dry-run passed locally.
- Dashboard: TypeScript 7 checks, all 18 tests, and deployment dry-run passed locally.
- Backend: TypeScript 7 checks and the esbuild bundle passed locally. The CI job
  now runs the type check as well as the bundle build.
- Release automation: all eight existing regression tests passed locally.
- Workflow inputs, permissions, triggers, runner operating systems, runtime Node
  version, and release approvals are preserved. The batch PR runs the required CI.
- Production deployment and signed-artifact promotion are authorized by the owner's
  September 14 request. Signing still uses the existing protected workflow.

## Knowledge Scout review — September 14, 2026

[Full dispositions and evidence](Research/KnowledgeScoutReview-2026-09-14.md) cover the
September 11 rolling report. Review/triage is complete; the following changes are
implemented in the 1.0.0.2 preparation branch; full CI validation and publication
are tracked on its release PR. The app guidance expands existing diagnostic
records without adding detector signatures or automatic repair actions.

| Group | Queued work | Acceptance criteria |
| --- | --- | --- |
| iRacing | Add update-first guidance for vendor-fixed minimize/replay crashes and the Season 4 AI-transition/Porsche Mission R crashes. | Cite exact vendor releases; establish symptom/version relevance; unknown versions get conditional guidance. Preserve genuine crash evidence and existing updater guards. |
| Le Mans Ultimate | Add vendor-known network/phantom-collision guidance. | Distinguish announced from shipped fixes; verify September 15 patch status before publication. Do not map generic crashes to this issue or make broad network changes. |
| Automobilista 2 | Add vendor-update guidance for weather-transition hitches and multiplayer crashes. | Confirm shipped release/version before asserting fixed status; resolve inconsistent version strings in the announcement. Do not reset profiles for a vendor bug. |
| Fanatec / RaceRoom | Explain App-versus-legacy compatibility; add CSL DD/GT DD Pro menu-return oscillation guidance backed by the official 1.5.4.1 hotfix. | Show relevant hardware/software context; link vendor instructions; keep uninstall, driver and firmware changes manual. Do not retire legacy repairs merely because development ended. |
| Scout maintenance | Deduplicate across sources, group forum pagination, validate canonical URLs, scope safety text to relevant products, retain review dispositions between scans, and check source health from the actual runner. | Regression examples: repeated iRacing URLs, malformed Reiza paths, unrelated driver-conduct/Logitech banners. Retain unresolved items across rolling report replacement; no auto-promotion to code or release. |

### Evidence still needed

- LMU G29/LmuFFB thread: reader returned forum index; obtain actual discussion before considering a remedy.
- LMU warping/crash thread: obtain actual discussion; official networking announcement alone does not prove the reported crash cause.
- AMS2 development thread page 2: inaccessible in this review; grouped with its parent without claiming its comments were verified.
- Fanatec forum: accessible through browser, but the Scout runner's 403 has not been retested.

Two unrelated safety signals were dismissed. G HUB service recovery is already
covered. No new automatic repair or repair-state change was approved by this review.

Keep this file current as queue items are validated, deployed, or released.

## Proposed Knowledge Scout follow-up — September 18, 2026

**Pending human review; not approved or release-authorized.**
[Evidence, dates and all dispositions](Research/KnowledgeScoutReview-2026-09-18.md).
Four guidance proposals from 30 retained sources; seven need evidence and nineteen
require no new entry. Four older unresolved records remain open. These are newly
reviewed sources, not four newly released fixes.

| ID | Proposed work | Acceptance / limits |
| --- | --- | --- |
| KS-20260918-AMS2-SHIPPED | Update existing AMS2 graphics/content guidance using shipped 1.6.9.95 notes instead of announcement-only evidence. | Match version/scenario; preserve unknown-cause wording and genuine faults. No reset, rollback or detector change. |
| KS-20260918-AMS2-SETUPS | Explain 1.6.8 setup-autoload behavior before assuming setup corruption. | Check version/preference; preserve saved data and existing evidence-based recovery. |
| KS-20260918-GHUB | Extend existing G HUB guidance with the reviewed July/August 2026 vendor escalation options. | Version-aware, manual vendor path; preserve settings and restart policy; no inferred crash signature. |
| KS-20260918-SIMPRO | Add conditional SimPro display/game-data update guidance. | Match issue, build and hardware; preserve generation compatibility; no firmware or profile mutation. |
| KS-20260918-SIMPRO-FIRMWARE | Safety-review-required: assess recovery while firmware flashing is active or uncertain. | Audit execution guards and test state handling; no proven PitMedic incident and no repair-state change authorized here. |
| KS-20260918-SCOUT-INTEGRATION | **Implemented in merged [PR #79](https://github.com/rholmes426/PitMedic/pull/79).** Evidence triage now runs inside each Scout scan; no separate recurring review task. | Deterministic triage only: bounded fetches, canonical deduplication, cache reuse, deferred/inaccessible retention and explicit pending status. No semantic approval, repair-state change or release action. |

Historical AMS2 CPU-thread workaround stays in investigation until current-build
and hardware-specific A/B validation; it is not a queued automatic optimization.
Fanatec runner 403 and inaccessible LMU/Kunos/KW discussions remain visible.
The separate review automation remains disabled. GitHub discovery and inline
evidence triage are both active; human review and release approval remain separate.

## Proposed — October 5 scout and external-source review

Research only; source-backed candidates are not implemented or approved repairs.
Full evidence, limitations and all 47 retained URLs:
[KnowledgeScoutReview-2026-10-05](Research/KnowledgeScoutReview-2026-10-05.md).

| Candidate | Proposed next work |
| --- | --- |
| KS-20261005-SIMPRO | Add version/symptom guidance for recurring Windows app failures and the older Assetto Corsa EVO startup conflict. |
| KS-20261005-RACEHUB | Add rotary-input freeze and LMU/EVO game-data guidance from the vendor's September update. |
| KS-20261005-LMU | Describe released crash and team-event synchronization fixes before suggesting configuration resets. |
| KS-20261005-AMS2 | Add a staff-recommended, reversible per-game Steam Input check for wheel/paddle loss. |
| KS-20261005-TUNER | Add separate Tuner library guidance; do not reuse True Drive recovery. |
| KS-20261005-IRACING | Add current patch guidance for specific reference-input display and spotter failures. |
| KS-20261005-SCOUT-COVERAGE | Repair moved Simucube source coverage and add accessible official release sources; confirm runner success. |
| KS-20261005-TUNER-DETECTION | Investigate actual Tuner executable identity and update state before extending app monitoring. |
| KS-20261005-FANATEC-CITATION | Refresh the already-covered oscillation fix's official citation/version context. |

Six guidance groups, two engineering investigations and one citation refresh.
No new automatic repair is established. The prior SIMPRO firmware-state investigation
and inaccessible forum findings remain pending. No app build, merge or release requested.
## October 9, 2026 — website search-discovery improvements

- Remove frozen early-September sitemap dates for hand-maintained pages; derive
  the library index date from its editorial changes and the latest guide updates.
- Add prominent homepage/library links to iRacing Content File Locked and Error 73.
- Add scoped manual procedures and official iRacing links to the three priority
  Steam-update/Error 73 guides; keep app repair behavior and verification dates unchanged.
- Local generation, catalog, sitemap and link validation completed. Publication
  follows protected PR checks and live Pages verification.
- Search Console indexing diagnosis remains incomplete; these changes do not
  establish the cause of the impressions drop or guarantee ranking recovery.

## Manual Scout review, December 26, 2026

[Original evidence and proposed scope](Research/KnowledgeScoutReview-2026-12-26.md). **Reviewed for risk:** [decision and verification record](Research/PendingRiskReview-2026-12-26.md). Low-risk subset implemented and approved for inclusion in 1.1.0.3, subject to protected validation and signing.

| Priority | Item | Scope | Diagnostic Library |
| --- | --- | --- | --- |
| First · New repair | KS-MAN-GHUB-DEVICE-DB | Explicit device-visible-in-Windows but missing-in-G-HUB symptom. Back up and isolate only the exact current-user database after app/device/firmware checks; defaults warning, verified Restore and live device retest. Not an automatic crash-triggered reset. | New `companion-logitech-ghub-device-detection`; update `companion-logitech-ghub-service-recovery`, `companion-logitech-ghub-settings-save` |
| Second · Diagnosis | KS-MAN-AMS2-MOZA-UDP | Read-only UDP 5606 ownership and symptom routing for AMS2/MOZA/SimHub; explain forwarding, no listener termination or undocumented edits. | New `ams2-moza-simhub-udp-conflict`; update `companion-moza-clean-recovery` |
| Validate | KS-MAN-LMU-TUNER-LEGACY-DLL | Reproduce a real conflict, verify compatible Tuner/LMU builds and exact obsolete DLL before any single-file quarantine/Restore. Vendor cleanup is optional, not a demonstrated crash fix. | Update `lmu-plugin-conflict`, `simucube-tuner-update-guidance` |
| Guidance | KS-MAN-FANATEC-1733-PREVIEW | Version/hardware-specific preview guidance, no firmware or driver automation. | Update `companion-fanatec-process-recovery` |
| Guidance | KS-MAN-WIN-DEC26-HFP | Windows 11 KB5135566 HFP-HF calling regression, resolved by KB5143899 or applicable superseding update; no general sound-driver or Windows 10 inference. | Update `windows-audio-service-recovery`, `windows-background-health` |

### Risk-reviewed implementation
- Implemented the local AMS2 UDP 5606 listener snapshot in existing Repair Tools, plus app and version-gated library guidance. No process or settings changes.
- Implemented G HUB device-discovery and Simucube legacy DLL guidance only. Database reset and DLL removal remain blocked pending current-device validation.
- Implemented Fanatec preview and Windows 11 HFP version-specific guidance; no driver, firmware or Windows update automation.
- Added explicit, approval-gated single desktop display-file isolation/Restore for AMS2 and ACC using the existing ProfileRecovery transaction. No new automatic selector. Existing RaceRoom/AMS2 profile and VR tools unchanged.
- Other hardware-dependent proposals remain held, with specific blockers in the risk review. Combined Windows build and generated-library checks passed; publication pending protected signing and website promotion.
