// Server-rendered charts work with the dashboard's script-free security policy.
export type DailyValue = { day: string; value: number | null; status?: string };
const esc = (value: string) => value.replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]!);
const number = (value: number) => new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(value);
export const offsetDay = (day: string, offset: number) => new Date(Date.parse(day) + offset * 86400000).toISOString().slice(0, 10);
export function daysBetween(start: string, end: string): string[] {
  return Array.from({ length: Math.floor((Date.parse(end) - Date.parse(start)) / 86400000) + 1 }, (_, i) => offsetDay(start, i));
}
export function chartRange(start: string, end: string): { start: string; end: string } {
  return { start: start === end ? offsetDay(end, -29) : start, end };
}

export function renderDailyChart(title: string, points: DailyValue[], options: { note?: string; suffix?: string; timeZone?: string } = {}): string {
  points = points.map(point => ({ ...point, value: point.value !== null && Number.isFinite(point.value) ? point.value : null }));
  const display = (value: number) => number(value) + (options.suffix ?? '');
  const valid = points.filter(p => p.value !== null && Number.isFinite(p.value));
  const maximum = Math.max(1, ...valid.map(p => p.value!));
  const left = 76, top = 26, width = 820, height = 220;
  const x = (index: number) => left + (points.length <= 1 ? width / 2 : index / (points.length - 1) * width);
  const y = (value: number) => top + height - value / maximum * height;
  let penDown = false;
  const path = points.map((point, index) => {
    if (point.value === null || !Number.isFinite(point.value)) { penDown = false; return ''; }
    const segment = `${penDown ? 'L' : 'M'}${x(index).toFixed(2)},${y(point.value).toFixed(2)}`;
    penDown = true;
    return segment;
  }).join(' ');
  const ticks = Array.from({ length: 5 }, (_, index) => {
    const value = maximum * index / 4, row = y(value);
    return `<line x1="${left}" x2="${left + width}" y1="${row}" y2="${row}" class="chart-grid"/><text x="${left - 10}" y="${row + 5}" text-anchor="end">${esc(display(value))}</text>`;
  }).join('');
  const labels = [...new Set([0, Math.floor((points.length - 1) / 2), points.length - 1])].filter(i => i >= 0).map(i => `<text x="${x(i)}" y="278" text-anchor="${i === 0 ? 'start' : i === points.length - 1 ? 'end' : 'middle'}">${esc(points[i]!.day)}</text>`).join('');
  const table = [...points].reverse().map(point => {
    const index = points.indexOf(point), previous = points[index - 1];
    const change = point.value !== null && previous?.value != null ? point.value - previous.value : null;
    return `<tr><td>${esc(point.day)}</td><td class="number">${point.value === null ? '—' : esc(display(point.value))}</td><td class="number">${change === null ? '—' : `${change > 0 ? '+' : ''}${esc(number(change))}${options.suffix === '%' ? ' pp' : options.suffix ?? ''}`}</td><td>${esc(point.status ?? '')}</td></tr>`;
  }).join('');
  return `<section class="panel daily-chart"><div class="panel-head"><div><span class="eyebrow">DAY BY DAY · ${esc(options.timeZone ?? 'UTC')}</span><h2>${esc(title)}</h2></div></div>
    ${options.note ? `<p class="data-note">${esc(options.note)}</p>` : ''}
    ${valid.length ? `<div class="daily-chart-scroll"><svg class="daily-chart-svg" viewBox="0 0 920 300" role="img" aria-label="${esc(title)}. ${esc(points[0]!.day)} to ${esc(points.at(-1)!.day)}. Exact values and day-to-day changes follow in the table."><title>${esc(title)}</title>${ticks}<path d="${path}" class="chart-line"/>${points.map((point, index) => point.value === null ? '' : `<g class="chart-point" tabindex="0" role="img" aria-label="${esc(`${point.day}: ${display(point.value)}${point.status ? ' · ' + point.status : ''}`)}"><title>${esc(`${point.day}: ${display(point.value)}${point.status ? ' · ' + point.status : ''}`)}</title><circle class="chart-hit" cx="${x(index)}" cy="${y(point.value)}" r="12"/><circle cx="${x(index)}" cy="${y(point.value)}" r="4"/><g class="chart-tooltip" transform="translate(${Math.min(left + width - 214, Math.max(left, x(index) - 107))},${Math.max(0, y(point.value) - 52)})"><rect width="214" height="42" rx="6"/><text x="10" y="16">${esc(point.day)}${point.status ? ' · ' + esc(point.status) : ''}</text><text x="10" y="33">${esc(display(point.value))}</text></g></g>`).join('')}${labels}</svg></div>` : '<div class="empty">Daily history is not available for this selection yet.</div>'}
    <p class="data-note">Hover over a point or use Tab for its value. Gaps mean unavailable data. The table includes the change from the previous calendar day.</p>
    <details class="metric-definitions"><summary>Daily values and changes</summary><div class="table-wrap bounded-table" tabindex="0" role="region" aria-label="Daily values and changes"><table><thead><tr><th>Date</th><th class="number">Value${options.suffix === '%' ? ' (%)' : ''}</th><th class="number">Daily change${options.suffix === '%' ? ' (percentage points)' : ''}</th><th>Status</th></tr></thead><tbody>${table}</tbody></table></div></details></section>`;
}

export const dailyChartStyles = `
.daily-chart{margin:18px 0}.daily-chart-scroll{overflow-x:auto}.daily-chart-svg{display:block;width:100%;min-width:540px;overflow:visible}.daily-chart-svg text{font:14px ui-sans-serif,system-ui,sans-serif;fill:var(--muted)}.chart-grid{stroke:var(--line);stroke-width:1}.chart-line{fill:none;stroke:var(--orange);stroke-width:3;stroke-linejoin:round}.chart-point circle{fill:var(--navy);stroke:white;stroke-width:2}.chart-point .chart-hit{fill:transparent;stroke:none}.chart-point:hover circle:not(.chart-hit),.chart-point:focus circle:not(.chart-hit){fill:var(--orange);r:6}.chart-tooltip{display:none;pointer-events:none}.chart-tooltip rect{fill:var(--navy)}.daily-chart-svg .chart-tooltip text{fill:white;font-size:12px}.chart-point:hover .chart-tooltip,.chart-point:focus .chart-tooltip{display:block}.chart-point:focus{outline:none}.history-dates{display:flex;gap:14px;flex-wrap:wrap;align-items:end}.history-dates label{display:grid;gap:6px;font-size:14px}.history-dates input,.history-dates button{font:inherit;padding:9px;border:1px solid var(--line);border-radius:6px}.history-dates button{background:var(--navy);color:white;cursor:pointer}
`;
