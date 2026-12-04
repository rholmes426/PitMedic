# Full manual Scout review - December 3, 2026

## Baseline, scope and result

Main: [`cde931a`](https://github.com/rholmes426/PitMedic/commit/cde931af172a17b032905fc3f19f5798f8eb5dab).
Public download: [signed 1.0.0.14](https://github.com/rholmes426/PitMedic/releases/tag/v1.0.0.14).
GitHub returned no open pull requests at the start of the review.

This was a fresh manual discovery and executable-coverage review across all
eight supported simulators, seven monitored companion families, related SimHub
integration and shared Windows failures. It checked the 28 enabled base sources,
the previous 43-source manual inventory, current official release/support pages,
accessible community outcomes, the current repair planner/executor/live-log
routes, and all Diagnostic Library records. Six productive discovery sources
were added, bringing the manual inventory to 49 entries.

No newly discovered remedy qualifies as a new automatic repair in this pass.
The strongest new app opportunity is a RaceRoom detection validation: current
RaceRoom can rebuild a corrupt shader cache and retry shader work itself, while
PitMedic currently treats any matching `corrupt` or `failed` shader line as an
actionable cache finding. PitMedic should suppress or resolve that finding only
after a current log fixture proves the same launch recovered successfully.

Counts from this review:

| Disposition | New count | Result |
| --- | ---: | --- |
| Automatic repair proposals | 0 | No new remedy met the evidence, safe mutation and validation bar. |
| Implementation-ready routing/detection improvements | 0 | RaceRoom self-recovery still needs a real current log fixture. |
| Validation candidates | 1 | `KS-MAN-RR-SELF-RECOVERY` |
| Guidance-only items | 3 | Current RaceRoom, SIMAGIC and Asetek releases |
| Unresolved or conflicting leads | 6 | LMU DirectInput layout, SimHub LMU telemetry, MOZA disconnects, Logitech loading/localization, AMS2 controller startup, rFactor 2 Controller.JSON |
| Newly published app/library items | 0 | This review changes research, queue and source inventory only. |

The locally executed source-intake helper found no catalog inconsistency or
safety signal. It recorded 26 first-run baselines because no retained state was
provided, so that result is not evidence that those pages were unchanged since
the prior review. Both automated RaceRoom forum fetches returned HTTP 503; the
publisher's accessible Steam news page supplied the current official notes.

## Ranked opportunities

### 1. KS-MAN-RR-SELF-RECOVERY - validate RaceRoom recovered-shader detection

**Symptom and evidence.** RaceRoom 0.9.9.34 added automatic detection and
rebuilding of a corrupt shader cache, plus retries when shader compilation or
loading fails. The current December 3 publisher page lists client 0.9.9.38 and
retains that earlier change in the current release history.
[Publisher release history](https://steamcommunity.com/app/211500/allnews/).

**Existing overlap and gap.** `SimulatorLiveLogMonitor.MatchRaceRoom` currently
creates `raceroom-shader-cache` when a line contains `shadercache` or `shader`
and any broad failure word, including `failed` or `corrupt`. `RepairPlanner`
then offers the existing approval-gated, backed-up cache rebuild. The matcher
does not recognize that a later line in the same current launch may prove the
game rebuilt the cache and retried successfully. A stale warning could prompt a
redundant PitMedic reset after RaceRoom has already recovered.

**Proposed behavior.** Do not mutate files for this item. First capture a clean
0.9.9.34-or-later log where RaceRoom reports the initial cache/shader failure,
its self-rebuild/retry, and a successful continuation. Add narrowly versioned,
ordered recovery evidence to the RaceRoom live monitor. Resolve or suppress the
cache finding only when all required success signals occur in the same launch
after the failure. A crash, incomplete rebuild, repeated failure, missing
version or ambiguous ordering must retain the existing repair option.

**Preservation, verification and tradeoff.** No backup or Restore is needed
because the proposed change is classification only. The material risk is hiding
a real cache failure. Add positive, negative, repeated-failure, out-of-order and
old-build fixtures; prove that the current repair remains available when
recovery is absent; then reproduce both successful self-recovery and persistent
failure on a current RaceRoom installation. Record the exact log evidence and
the final launch result separately.

**Acceptance criteria.** A supported current fixture that proves recovery no
longer opens a cache repair; a fixture with only `corrupt`/`failed` still does;
normal crash classification and the existing reversible repair are unchanged.

**Diagnostic Library.** Update existing `raceroom-shader-cache` and
`raceroom-loading-ffb-update-guidance` together with the supporting app release.
Explain RaceRoom's built-in recovery, the evidence PitMedic needs, and when the
approval-gated PitMedic cache rebuild is still offered. Status: proposed; no
public guide was changed by this review.

### 2. KS-MAN-RR-09938 - current RaceRoom release guidance

RaceRoom 0.9.9.38 / Steam build 27115066 fixes a crash on Windows regional
formats that use a comma decimal separator, falls back to a less demanding UI
mode after an out-of-memory condition or on older AMD/Intel GPUs, fixes a
competition-server hang, improves controller-profile handling for moved or
disconnected devices, and fixes Fanatec wheel/rim cases. Earlier current-history
entries also document automatic shader-cache recovery, a software-rendered UI
fallback and a Windows force-feedback driver crash affecting mainly MOZA and
Thrustmaster devices.
[Publisher release history](https://steamcommunity.com/app/211500/allnews/).

This is guidance, not a local PitMedic mutation. Match the installed build,
hardware and exact symptom, let Steam finish the supported update, then retest
the same session and controls before resetting profiles. The publisher warns
that profiles already affected by moved devices may still need rebinding.

**Diagnostic Library.** Update `raceroom-loading-ffb-update-guidance`; also add
the built-in recovery distinction to `raceroom-shader-cache`. Status: proposed
guidance. This supersedes the queued 0.9.9.31-only wording rather than creating
a duplicate entry.

### 3. KS-MAN-SIMPRO-326 - SIMAGIC 3.2.6 guidance

SIMAGIC lists SimPro Manager 3.2.6, released December 3, with a fix for a GT Neo
that fails to come online after a PC shutdown/restart, improved telemetry
compatibility, and an EVO Pro torque-deviation correction.
[SIMAGIC download center](https://simagic.com/pages/download-center).

The current app can recognize and restart the checked SimPro process, but that
does not reproduce these device/firmware fixes. Match the hardware, installed
SimPro/firmware versions and symptom before pointing to the vendor-supported
update. Keep firmware and device updating manual; do not interrupt it or claim
PitMedic process recovery applied the vendor fix.

**Diagnostic Library.** Update `companion-simagic-clean-recovery` with a clear
process-recovery versus vendor-update distinction. Status: proposed guidance.

### 4. KS-MAN-RACEHUB-452 - Asetek RaceHub 4.5.2 guidance

Asetek lists RaceHub 4.5.2 with DD10 support and corrections for excessive
maximum brake input on Initium pedals and sequential-mode mis-shifts.
[RaceHub release page](https://www.asetek.com/simsports/racehub/).
The vendor's steering-wheel recovery continues to document the exact Base
Profiles `Steering wheel` and `Display` paths when a powered wheel is missing
from RaceHub.
[Steering-wheel troubleshooting](https://www.asetek.com/simsports/knowledge-base/steering-wheel-troubleshooting/).

This release guidance does not replace queued `KS-MAN-AS-RACEHUB-CACHE`.
A recent bootloader-mode report did not recover through profile deletion, which
reinforces that the proposed profile repair must stop for bootloader, firmware
and hardware failures. Match hardware and version before a manual update.

**Diagnostic Library.** Update `companion-asetek-clean-recovery`; keep the exact
profile-recovery proposal and its Restore workflow as a separate future app
change. Status: proposed guidance; existing repair proposal revalidated.

## Best next implementation batch from the retained queue

No new item displaced the strongest already queued work. The next efficient
implementation batch remains:

1. `KS-MAN-IR-UI-REQUEST`: expose the existing backed-up iRacing UI cache and
   UISafe repairs through symptom-selected Repair Tools, with updater guards,
   side effects and Restore. Update `iracing-ui-cache` and `iracing-ui-safe`.
2. `KS-MAN-LMU-RACELAB-TELEMETRY`: enable only an existing disabled Racelab
   plugin key after exact DLL/config checks and approval. Add proposed
   `lmu-racelab-telemetry-config` and cross-link `lmu-plugin-conflict`.
3. `KS-MAN-AS-RACEHUB-CACHE`: preserve and regenerate only the vendor-documented
   wheel/display Base Profiles for the exact missing-wheel symptom. Update
   `companion-asetek-clean-recovery` and add the proposed
   `asetek-wheel-detection-config` guide.
4. `KS-MAN-IR-SIMHUB`: validate and expose the narrow existing iRacing
   `irsdkEnableMem` telemetry setting with backup/Restore. Add proposed
   `iracing-simhub-data-config`.

The first item mostly reuses existing executors and therefore offers the
lowest implementation risk. The other three still require current installed
software or hardware validation before their acceptance criteria can be met.

## Full coverage matrix

| Product | Fresh evidence and executable/library disposition |
| --- | --- |
| Le Mans Ultimate | Current [known issues](https://guide.lemansultimate.com/hc/en-gb/articles/13240843908623-Known-Issues-and-Advice), support guidance and December 3 [v1.5 preview](https://lemansultimate.com/le-mans-ultimate-announces-final-us-track-dlc-together-with-new-racecontrol-gg/) were reviewed. The DirectInput advice still conflicts over file layout and version/hardware behavior. V1.5 is scheduled for December 8 and is not treated as a current fix. Existing four-file input recovery and queued Racelab work remain the right scopes. |
| iRacing | The November 5 [updater support article](https://support.iracing.com/support/solutions/articles/31000133485-issues-updating-the-iracing-software-for-direct-iracing-accounts-) calls for clearing downloads and `version_system.txt`; the app already performs that exact backed-up reset. UI access and SimHub telemetry remain queued. The announced 2027 Season 1 build is future, not current evidence. |
| Original Assetto Corsa | Recent launch, controls and mod discussions did not isolate a new current remedy. Existing targeted video/controls recovery and Steam verification cover the qualified paths; no whole-profile or Content Manager reset was added. |
| Assetto Corsa EVO | Current official/community results did not establish a new file-level repair beyond existing profile/graphics and content guidance. Broad Documents deletion remains too destructive for generic launch failures. |
| Assetto Corsa Competizione | Recent controls/FFB and launch results overlap existing controls, FFB, profile, graphics and Steam-content recovery. No new deterministic trigger or safer mutation was found. |
| Automobilista 2 | A current community outcome used a whole Documents-folder rename for a G29 problem, but the app already has narrower controller, profile and Steam Input guidance. The broad reset does not isolate cause and is not a new repair. Shared-memory validation remains pending. |
| RaceRoom Racing Experience | The current publisher history produced the only new detection candidate and the strongest guidance update. Existing browser, shader, graphics, profile and Steam-content paths remain active. |
| rFactor 2 | Current support/release checks produced no new repair. Keep `Controller.JSON` as a validation candidate until a current exact parse failure, regeneration and Restore are reproduced. Existing cache and Steam verification remain available. |
| MOZA Pit House | Current downloads, disconnect support and community outcomes were checked. Reports mix firmware, USB, driver and device states; no new safe process/file mutation qualified. Existing checked-process recovery remains distinct. |
| Simucube True Drive / Tuner | Current developer changelog and recent outcomes produced no newer scoped repair. Existing process recovery and queued integration validation remain unchanged; firmware and Link/device work stay manual. |
| Fanatec | Current official/support and community results revalidate the queued 1.7.2.3 preview guidance and process-access work. No firmware or driver mutation was added. |
| Logitech G HUB | Current release/support and localization/loading reports did not isolate a general remedy beyond the existing service sequence. Diagnostic dumps requested by vendor support are not a repair. |
| SIMAGIC SimPro Manager | Official 3.2.6 notes support a new guidance update only. Current process restart cannot stand in for device or firmware fixes. |
| Asetek RaceHub | Official 4.5.2 notes and the exact profile paths support guidance and revalidate the queued profile repair. Bootloader/firmware failures are explicitly excluded. |
| VRS DirectForce / VRS ONE | Current vendor downloads and community results produced no newer repair. The app already recognizes VRS ONE and checked process recovery is the appropriate current scope. |
| SimHub integration | Developer 9.13.9 notes and open issue 2264 were reviewed. The LMU no-telemetry issue remains open without a verified local remedy; existing UTF-8 and iRacing memory-setting validation items remain pending. The developer release page was added to the inventory. |
| Windows 10/11 | Microsoft KB5132061/release health and the current r/sysadmin Patch Tuesday discussion were checked. The USB Audio 1.0 Code 10 / AMD HDMI-DisplayPort audio fix revalidates queued `KS-WIN-GPU-OS-BUILDS`; the November security-install issue was resolved server-side. Community reports about enterprise Hotpatch/Citrix and uncorroborated Dell boot failures do not qualify as PitMedic consumer repairs. Existing 1.0.0.14 Windows tools and the November 26 backlog remain current. |

## Evidence conflicts, blocked sources and exclusions

- The RaceRoom official forum endpoints returned HTTP 503 twice. The accessible
  publisher Steam news page was used for current release facts; no forum-only
  remedy was promoted.
- The Fanatec community forum/release page remained unreliable to open. The
  previously queued preview note stays guidance and firmware remains manual.
- PatchManagement.org's current Google Group still requires access, AskWoody
  previously returned 403, and the public MARC archive remains historical.
  Current Microsoft documentation and readable r/sysadmin threads were used;
  inaccessible snippets were not treated as outcomes.
- LMU currently documents DirectInput fallback, but sources disagree on the
  active file and newer builds changed related device behavior. No automatic
  JSON edit is justified without a current installation and hardware fixture.
- SimHub issue 2264 reports LMU process detection without telemetry, but it is
  unresolved. A report of a problem is not a verified repair.
- MOZA, Fanatec, SIMAGIC, Asetek and Logitech community leads frequently cross
  process, driver, firmware, USB and hardware states. None justified a generic
  restart, driver install, firmware rollback or profile deletion.
- Future LMU v1.5 and iRacing 2027 Season 1 releases were recorded as watch
  items only. Recheck them in the next owner-requested Scout review after their
  public releases; no recurring automation was created.

## Source inventory and publication status

Added developer SimHub release notes and focused MOZA, SIMAGIC, Asetek,
Fanatec and Logitech community discovery routes to
`Knowledge/manual-scout-sources.json`. Community entries remain leads: their
complete outcomes and current applicability must be read before use. The 28
enabled base sources plus 49 manual entries now provide 77 active inventory
routes; searches can still go beyond the list when a useful lead warrants it.

Newly discovered in this pass: one RaceRoom validation candidate and three
release-guidance items. Newly published: none. Revalidated old backlog:
iRacing updater reset already shipped, Asetek profile recovery, Fanatec preview
guidance, LMU DirectInput validation, SimHub/iRacing telemetry settings and the
Windows build/device diagnostic proposal. No runtime catalog, lifecycle record,
generated public page, signed build or release workflow was changed.
