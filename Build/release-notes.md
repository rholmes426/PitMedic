# PitMedic 1.1.0.3

- Update notifications now appear in the app or notification area. Choose Download & install (or Install update for a verified, pre-downloaded package). PitMedic checks the checksum and Windows publisher, requires your action, and waits until the simulator and any repair have closed.
- First-run setup and Settings use simpler update choices. Automatic downloads and anonymous usage counts require opt-in; existing preferences are preserved, and notification-only and manual update checks remain available.
- Gaming hardware is easier to read on Home, System and simulator pages: CPU and GPU utilization and temperatures, RAM and VRAM used/capacity, plus clearly labeled secondary sensors on System. Corrected VRAM units; unavailable readings are not shown as zero.
- Repair prompts show the proposed action and estimated time more clearly, with technical details available on demand.
- AMS2 Repair Tools can check which local process owns UDP port 5606 for MOZA/SimHub telemetry troubleshooting without changing processes or settings.
- ACC and AMS2 desktop display recovery can back up and isolate only the selected graphics configuration file, with approval and Restore. Controls, VR and other files are left alone.
- Updated Diagnostic Library and in-app guidance for Logitech G HUB device discovery, Simucube Tuner and LMU compatibility, Fanatec preview software, and Windows 11 Bluetooth hands-free calling. These are guidance only, not firmware, driver or Windows-update automation.

The integrated Windows validation build passed the repair, privacy, updater, hardware presentation and installer tests. Connected wheelbase/headset behavior and a real signed upgrade on a user's PC have not been independently field-tested; unverified hardware-dependent repairs remain disabled.
