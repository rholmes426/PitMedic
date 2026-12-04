export async function saveUsageSnapshot(db: D1Database, now = new Date()): Promise<void> {
  const day = now.toISOString().slice(0, 10), month = day.slice(0, 7);
  // A single statement captures a consistent aggregate, including empty days.
  await db.prepare(`WITH combined AS (
    SELECT app_version, channel, install_type, active_installations AS total FROM monthly_rollup WHERE month = ?
    UNION ALL
    SELECT app_version, channel, install_type, COUNT(*) AS total FROM monthly_active WHERE month = ?
    GROUP BY app_version, channel, install_type
  ), grouped AS (
    SELECT app_version, channel, install_type, SUM(total) AS total FROM combined
    GROUP BY app_version, channel, install_type
  ) INSERT INTO usage_dashboard_snapshots (day, observed_at, active_installations, active_versions, breakdown_json)
    SELECT ?, ?, COALESCE(SUM(total), 0), COUNT(DISTINCT app_version),
      json_group_array(json_object('appVersion', app_version, 'channel', channel, 'installType', install_type, 'activeInstallations', total))
    FROM grouped WHERE true
    ON CONFLICT(day) DO UPDATE SET observed_at=excluded.observed_at,
      active_installations=excluded.active_installations, active_versions=excluded.active_versions,
      breakdown_json=excluded.breakdown_json
    WHERE excluded.observed_at >= usage_dashboard_snapshots.observed_at`)
    .bind(month, month, day, now.toISOString()).run();
}
