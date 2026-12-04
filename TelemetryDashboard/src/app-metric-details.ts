import { chartRange, daysBetween, offsetDay, renderDailyChart, type DailyValue } from './daily-chart';
import { loadDownloadHistory } from './download-history';
import { esc, InvalidDetailRequest, webRange } from './metric-details';
import { saveUsageSnapshot } from './usage-snapshots';
import type { UsageBreakdown } from './usage-dashboard';

const labels: Record<string, string> = {
  active: 'Daily active installations', 'first-launches': 'First launches · trailing 30 days',
  'daily-first-launches': 'First launches each day', monthly: 'Month-to-date active installations',
  average: '30-day average daily active installations', versions: 'Versions active in the month to date',
  'github-total': 'GitHub cumulative downloads', 'github-daily': 'GitHub downloads observed each day',
  'github-seven': 'GitHub downloads · trailing 7-day observed total',
  'github-thirty': 'GitHub downloads · trailing 30-day observed total',
};
export function appDetailUrl(metric: string, start: string, end: string, filters: Record<string, string> = {}): string {
  return `/app/details?${new URLSearchParams({ ...filters, metric, start, end })}`;
}
export function appMetricUrl(metric: string, now: Date, filters: Record<string, string> = {}): string {
  const range = webRange(now);
  return appDetailUrl(metric, range.start, range.end, filters);
}
function params(url: URL): URLSearchParams {
  const q = url.searchParams, start = q.get('start') ?? '', end = q.get('end') ?? '';
  const valid = (day: string) => /^\d{4}-\d{2}-\d{2}$/.test(day) && Number.isFinite(Date.parse(day)) && new Date(day).toISOString().slice(0, 10) === day;
  if (!valid(start) || !valid(end) || start > end || Date.parse(end) - Date.parse(start) > 365 * 86400000 || !Object.hasOwn(labels, q.get('metric') ?? '')) throw new InvalidDetailRequest('Choose a supported metric and a valid date range of up to 366 days.');
  const clean = new URLSearchParams();
  for (const key of ['metric', 'start', 'end', 'version', 'channel', 'installation']) {
    const value = q.get(key);
    if (value !== null) {
      if (value.length > 128) throw new InvalidDetailRequest('Filter is too long.');
      clean.set(key, value);
    }
  }
  return clean;
}

export async function loadAppMetricHistory(db: D1Database, metric: string, start: string, end: string, filters: URLSearchParams, now: Date): Promise<{ points: DailyValue[]; note: string }> {
  const today = now.toISOString().slice(0, 10), days = daysBetween(start, end);
  if (metric.startsWith('github-')) {
    const history = await loadDownloadHistory(db, now, start, end);
    if (!history.available) throw new Error('Download history is temporarily unavailable');
    const rows = new Map(history.daily.map(row => [row.day, row]));
    const window = metric === 'github-seven' ? 7 : metric === 'github-thirty' ? 30 : 1;
    // Fetch the extra baseline/window days when graphing rolling totals.
    const full = window > 1 ? await loadDownloadHistory(db, now, offsetDay(start, 1 - window), end) : history;
    if (!full.available) throw new Error('Download history is temporarily unavailable');
    const all = new Map(full.daily.map(row => [row.day, row]));
    return { points: days.map(day => {
      const row = rows.get(day);
      if (day > today) return { day, value: null, status: 'Future day' };
      if (metric === 'github-total') return { day, value: row?.total ?? null, status: row?.total == null ? 'Not recorded' : day === today ? 'Partial day' : 'Last observed total' };
      const observed = daysBetween(offsetDay(day, 1 - window), day).map(d => all.get(d)).filter(r => r?.downloads != null);
      return { day, value: observed.length ? observed.reduce((sum, r) => sum + r!.downloads!, 0) : null, status: observed.length === window && observed.every(r => r!.status === 'recorded') ? 'Recorded' : 'Partial coverage' };
    }), note: 'GitHub counts file downloads, including repeats. Daily increases use observation dates (UTC). Earlier unrecorded days stay blank. Rolling totals include only observed increases; asset removal can reduce the cumulative total.' };
  }
  if (metric === 'monthly' || metric === 'versions') {
    await saveUsageSnapshot(db, now);
    const result = await db.prepare('SELECT day, active_installations, active_versions, breakdown_json FROM usage_dashboard_snapshots WHERE day BETWEEN ? AND ? ORDER BY day').bind(start, end).all<{ day: string; active_installations: number; active_versions: number; breakdown_json: string }>();
    const rows = new Map(result.results.map(row => [row.day, row]));
    return { points: days.map(day => {
      const row = rows.get(day);
      if (!row || day > today) return { day, value: null, status: 'Not recorded' };
      const breakdown = (JSON.parse(row.breakdown_json) as UsageBreakdown[]).filter(r => (!filters.has('version') || r.appVersion === filters.get('version')) && (!filters.has('channel') || r.channel === filters.get('channel')) && (!filters.has('installation') || r.installType === filters.get('installation')));
      const value = metric === 'versions' ? new Set(breakdown.map(r => r.appVersion)).size : breakdown.reduce((sum, r) => sum + r.activeInstallations, 0);
      return { day, value, status: day === today ? 'Partial day' : 'Last observed snapshot' };
    }), note: 'Each point is the last recorded month-to-date value on that UTC day. Values reset at the start of each month. Hourly aggregate snapshots begin with this update; earlier daily values cannot be reconstructed from monthly unique counts.' };
  }
  const rolling = metric === 'average' || metric === 'first-launches';
  const from = rolling ? offsetDay(start, -29) : start;
  const values: string[] = [from, end], conditions = ['period BETWEEN ? AND ?'];
  for (const [key, column] of [['version', 'app_version'], ['channel', 'channel'], ['installation', 'install_type']]) {
    if (filters.has(key!)) { conditions.push(`${column} = ?`); values.push(filters.get(key!)!); }
  }
  const source = metric.includes('first-launches')
    ? 'SELECT day AS period, app_version, channel, install_type, launches AS total FROM first_launch_totals'
    : `SELECT day AS period, app_version, channel, install_type, active_installations AS total FROM daily_rollup
       UNION ALL SELECT day AS period, app_version, channel, install_type, COUNT(*) AS total FROM daily_active GROUP BY day, app_version, channel, install_type`;
  const result = await db.prepare(`WITH combined AS (${source}) SELECT period, SUM(total) AS total FROM combined WHERE ${conditions.join(' AND ')} GROUP BY period ORDER BY period`).bind(...values).all<{ period: string; total: number }>();
  const totals = new Map(result.results.map(row => [row.period, row.total]));
  return { points: days.map(day => ({ day, value: day > today ? null : rolling ? Math.round(daysBetween(offsetDay(day, -29), day).reduce((sum, d) => sum + (totals.get(d) ?? 0), 0) / (metric === 'average' ? 30 : 1) * 10) / 10 : totals.get(day) ?? 0, status: day > today ? 'Future day' : day === today ? 'Partial day' : 'Daily aggregate' })), note: metric === 'average' ? 'Each point averages that day and the previous 29 UTC days, matching the dashboard card. Only opted-in profiles are counted.' : metric === 'first-launches' ? 'Each point totals first launches over that day and the previous 29 UTC days, matching the dashboard card. First launches are opted-in new local profiles, not confirmed unique installations.' : 'Only opted-in profiles are counted. Daily active counts cannot be added to calculate monthly reach. Today is still in progress.' };
}

export async function renderAppMetricDetails(url: URL, db: D1Database, now: Date, styles: string): Promise<string> {
  const q = params(url), metric = q.get('metric')!, start = q.get('start')!, end = q.get('end')!;
  const range = chartRange(start, end), result = await loadAppMetricHistory(db, metric, range.start, range.end, q, now);
  const filters = Object.fromEntries([...q].filter(([key]) => !['metric', 'start', 'end'].includes(key)));
  const shortcuts = [7, 30, 90].map(days => `<a class="metric-link" href="${esc(appDetailUrl(metric, offsetDay(end, 1 - days), end, filters))}">Last ${days} days</a>`).join(' · ');
  return `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>${esc(labels[metric]!)} · PitMedic Analytics</title><style>${styles}</style></head><body><header><a class="brand" href="/dashboard"><strong>PIT</strong><em>MEDIC</em><span>ANALYTICS</span></a><nav class="dashboard-nav"><a href="/dashboard">Overview</a><a class="active" href="/app">App usage</a><a href="/website">Website &amp; search</a></nav></header><main><section class="intro"><div><a class="panel-link" href="/app">Back to app usage</a><h1>${esc(labels[metric]!)}</h1><p>${esc(range.start)} to ${esc(range.end)} · UTC</p><p>${Object.entries(filters).map(([key, value]) => `${esc(key)}: ${esc(value)}`).join(' · ')}</p></div></section><section class="panel"><nav aria-label="Date shortcuts">${shortcuts}</nav><form class="history-dates" action="/app/details" method="get">${[...q].filter(([key]) => !['start', 'end'].includes(key)).map(([key, value]) => `<input type="hidden" name="${esc(key)}" value="${esc(value)}">`).join('')}<label>From<input type="date" name="start" value="${range.start}" required></label><label>To<input type="date" name="end" value="${end}" required></label><button type="submit">Apply dates</button></form></section>${renderDailyChart(labels[metric]!, result.points, { note: result.note })}${metric === 'first-launches' ? renderDailyChart(labels['daily-first-launches']!, (await loadAppMetricHistory(db, 'daily-first-launches', range.start, range.end, q, now)).points) : ''}<footer>Private aggregate analytics. No installation identifiers are displayed.</footer></main></body></html>`;
}
