-- Only aggregate month-to-date counters; no identifiers or activity tokens.
CREATE TABLE IF NOT EXISTS usage_dashboard_snapshots (
  day TEXT PRIMARY KEY,
  observed_at TEXT NOT NULL,
  active_installations INTEGER NOT NULL,
  active_versions INTEGER NOT NULL,
  breakdown_json TEXT NOT NULL
);
