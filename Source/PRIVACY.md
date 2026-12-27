# PitMedic privacy statement

Last updated December 26, 2026

PitMedic is designed to perform monitoring, diagnostics, and repairs locally on the user's Windows computer.

## Information stored locally

PitMedic may store:

- Hardware telemetry used for the live trace and captured findings.
- Simulator process, log, and Windows event evidence related to a detected problem.
- Repair plans, progress, results, and recovery backups.
- Local counters such as sessions monitored, repairs completed, and estimated troubleshooting time saved.
- Application settings and operational logs.

These files remain on the computer unless the user deliberately opens, copies, exports, or shares them.

## Optional anonymous app-usage count

PitMedic checks every 15 minutes while running whether an optional active-installation count is due. It sends once per UTC day and again if the version, channel, or installation type changes. Failed requests retry no more often than hourly for unchanged data. Usage reporting is **off by default**. In the new setup screen, checking **Download updates automatically** and choosing **Continue** enables automatic downloads and anonymous usage reporting. Select **anonymous usage counts** to preview what PitMedic sends. Leaving it unchecked, pressing Escape, or closing the window keeps both off. You can change this choice later in Settings.

PitMedic 1.1.0.2 and earlier have separate options for sharing usage counts and checking for updates. Upgrading keeps those preferences and does not automatically enable downloads. You can turn off those previous options in Settings.

The request contains exactly:

- Protocol version.
- PitMedic version.
- Release channel (`preview` or `stable`).
- Installation type (`installer` or `portable`).
- A random-looking token that changes every UTC day.
- A separate random-looking token that changes every UTC month.

The tokens are derived from a random secret stored only in the current user's local PitMedic folder. The secret is never transmitted. Tokens contain no name, email address, Windows user name, computer name, hardware identifier, file path, diagnostic, finding, repair, simulator activity, session duration, or permanent installation identifier.

The service keeps current daily and monthly tokens only long enough to prevent duplicate counts. After the UTC day or month closes, it replaces the tokens with totals grouped by app version, release channel, and installation type, then deletes the raw tokens. Only those aggregate totals remain. The PitMedic service does not write request bodies, tokens, IP addresses, or user-agent strings to its database or application logs. Cloudflare necessarily processes network connection information, including the source IP address, to deliver and protect the service under Cloudflare's own privacy terms.

The project administrator can view these aggregate totals in a private, access-controlled dashboard. The dashboard cannot submit usage records and never reads or displays the rotating tokens. It reports only active-installation counts and their app-version, release-channel, and installation-type breakdowns.

Turning anonymous usage off immediately deletes the local secret and last-send state. Uninstalling PitMedic also removes those two usage-count files while leaving the user's diagnostic history untouched. Turning sharing on later creates a new unlinkable secret. Previously created aggregate counts cannot identify an installation and therefore cannot be individually removed.

### Optional first-launch count

New local PitMedic profiles can also send one first-launch report after opting in. Existing profiles upgrading to this feature are excluded. This measures participating new profiles, not all installs or unique people; multiple Windows profiles may count separately, and reinstalls that retain settings are not counted again.

The separate request contains protocol version, first-launch UTC date, the version/channel/installation type at that launch, and a random one-time receipt. It contains no daily/monthly activity tokens. The receipt is used only to deduplicate retries, is not attached to later activity, and is deleted from the server after its 90-day acceptance window. Aggregated counts by day, version, channel and installation type remain. Reports older than 90 days are rejected and the app discards them.

Locally, pending reports retry hourly until accepted or expired. Acceptance or opting out removes the pending payload and leaves a small completed/disabled marker. That marker stays across upgrades, opting out and re-enabling sharing, and uninstall/reinstall with retained settings, to prevent repeat first-launch counts. Clearing the entire local PitMedic profile can allow a new count. No report is sent while sharing is off, and opting out is not reported to the server.

## Other network behavior

Diagnostics, findings, repairs, hardware telemetry, and simulator activity are never sent to the PitMedic project. The installed read-only sensor service writes current CPU telemetry only to `%ProgramData%\PitMedic\sensor.json` on the same computer. Ordinary users can read but not change this service-owned file, and PitMedic ignores stale samples.

PitMedic does not read, store, display, or transmit simulator lap times, monitored duration, distance, track/layout identity, car identity, or clean streaks. Upgrading from a version that included simulator driving stats removes those legacy per-simulator fields from the local statistics file.

With update notifications enabled, PitMedic checks at startup and every six hours while running. It reads a small public version file from `pitmedic.com`. In Settings you can enable notifications alone without sharing usage counts or enabling automatic downloads. When an update is available, choose **Download & install**, or **Install update** if the installer was downloaded automatically. PitMedic verifies the published SHA-256 checksum and Windows publisher signature again before launching the installer with Windows administrator approval. Installation only starts after you choose it; existing opt-outs are respected. These requests carry no usage tokens, diagnostics or permanent identifiers. The hosting providers process connection information such as the source IP address to deliver the files.

You can still check for updates manually in Settings without opting in. On 1.1.0.2 and earlier, startup checks are enabled by default and the Download button opens a browser.

Choosing **Support PitMedic** opens the project's hosted PayPal page in the user's default browser. PitMedic does not receive or process payment details, and no donor identity or contribution information is written into the app.

Some user-approved repairs can ask Windows or Steam to perform actions such as validating installed game files. Those third-party applications operate under their own privacy policies.

## Website analytics

The PitMedic website uses Cloudflare Web Analytics to understand aggregate website traffic and performance. It can report page views, visited paths, referral sources, approximate country, general browser and device information, and site-performance measurements.

Cloudflare Web Analytics does not use cookies or local storage, fingerprint visitors, or track people across websites. Website analytics are separate from the installed PitMedic application: the website does not use PitMedic's app-usage tokens, app-usage consent does not affect website analytics, and the PitMedic project does not combine website analytics with app-usage counts or local PitMedic data. Cloudflare processes website requests under its [privacy policy](https://www.cloudflare.com/privacypolicy/).

The website also sends a small first-party event to the PitMedic aggregate analytics service when a page loads, when a visitor remains for 30 seconds or scrolls through at least half of a page, when an internal PitMedic link is selected, or when the signed Windows installer link is selected. The event contains only the event type, the PitMedic page path, an internal destination path or public release version when applicable, and the referring site's hostname. It never contains a full referrer URL, search terms, URL query parameters, IP address, cookie, local-storage identifier, app-usage token, or permanent visitor identifier.

Before storage, the service converts Cloudflare's request-country code and the browser user-agent into broad country and device-class labels. It does not store the source IP address or raw user-agent string. Events are immediately combined into daily counters by page, content category, simulator or companion software, traffic-source category, referring hostname, country, and device class. There is no visitor or session record to inspect or connect to installed-app activity. Aggregate website counters are retained for up to two years and are shown only in the same private, access-controlled dashboard used for aggregate app-usage totals.

## Future changes

Any future diagnostic-upload or additional cloud feature must be separately opt-in, show the user what will be shared, redact unnecessary personal identifiers, and update this statement before release.
