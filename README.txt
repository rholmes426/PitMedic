PITMEDIC v1.1.0.1 - FULL DEVELOPMENT PACKAGE
===============================================

PitMedic is a free, open-source Windows sim-racing diagnostics and automated
repair utility.

THIS PACKAGE IS COMPLETE
------------------------
This repository contains the full source tree, PitMedic assets, repair knowledge
base, documentation, website, telemetry services, and Windows build/run command
file. It is not a patch-only package.

WHAT CHANGED IN v1.1.0.1
------------------------
- Fixed a recovery loop that could keep asking you to restart MOZA Pit House after it had already reopened.
- PitMedic now leaves the newer Pit House session running and keeps the original finding available for review.
- When PitMedic closes a companion app during recovery, it ignores that specific exit once. Monitoring continues for the next session.

PREVIOUS UPDATE v1.1.0.0
------------------------
- Redesigned the Windows app with graphite surfaces, muted blue accents, and clearer navigation.
- Home puts findings that need attention first and shows the latest session and live hardware readings at a glance.
- Findings includes a review queue, history, and filters by software and status.
- System brings together hardware readings, Windows and network health, repair tools, and detected companion software.
- Simulator pages put the last session first and show separate temperature and GPU power charts. Both charts have labeled axes, and the temperature chart shows min, max, and average for the selected range.

PREVIOUS UPDATE v1.0.0.14
-------------------------
- Automatic, local Windows and network health checks and recommendations.
- Quiet per-session network and supported Intel CPU/NVIDIA GPU thermal reports.
- Approval-gated Windows repair tools and eight new Diagnostic Library guides.

PREVIOUS UPDATE v1.0.0.13
-------------------------
- rFactor 2 monitoring with optional trace capture, Steam file verification, and
  shader and track cache recovery with Restore last backup.
- Original Assetto Corsa monitoring with backed-up display and control resets,
  and Steam file verification.
- Matching Diagnostic Library guides for both simulators.

PREVIOUS UPDATE v1.0.0.7
-------------------------
- Carbon / Lime logos in app windows, desktop/Start menu shortcuts and the tray.
- Dark-on-lime primary labels and readable warning-colored button text.
- Repair-progress text, estimates and footer buttons no longer overlap.
- Matching website logos and current WPF example captures.
- Retains the dark theme and confirmed-process-exit fixes from 1.0.0.6.

PREVIOUS UPDATE v0.6.0.18
-------------------------
- Suppresses misleading iRacing update-related findings while the updater runs.
- Defers iRacing repairs until the update and a short settling period finish.
- Loads the tray icon directly and refreshes desktop and Start menu shortcut icons.
- Updates the matching iRacing Diagnostic Library guidance.

PREVIOUS UPDATE v0.6.0.17
-------------------------
- New racing-line P branding across the app, installer, website and browser icons.
- Matching horizontal wordmark and multi-resolution Windows icons.

PREVIOUS UPDATE v0.6.0.16
-------------------------
- PitMedic automatically opens the detected simulator page and selects it again
  when the session ends, leaving the last-run simulator active afterward.
- Every simulator page now shows the last completed session's local start time,
  duration, and observed result in a summary at the bottom of the page.
- Only the latest session summary for each simulator is stored locally. It is not
  included in anonymous usage reporting.
- The main window opens centered at 1500 by 1000 pixels so Home fits without
  scrollbars at normal Windows scaling.

BUILD + RUN
-----------
Extract the complete package and double-click:
    Build and Run PitMedic.cmd

The script requires a stable .NET 10 SDK and creates an unsigned development
build. Official public installers are built, signed, timestamped, and verified
by the protected GitHub release workflow.

PUBLIC RELEASE
--------------
Official releases include a signed Windows installer, portable ZIP, SHA-256
checksums, and signature manifests. PitMedic remains free and open source;
voluntary support unlocks nothing.

The ordinary app runs unelevated. The installer registers the narrowly scoped
read-only CPU sensor service, and protected repairs use a separate one-shot
repair helper only when a protected change is selected.
