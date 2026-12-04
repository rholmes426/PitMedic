import { env } from 'cloudflare:workers';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { loadAppMetricHistory, renderAppMetricDetails } from '../src/app-metric-details';
import { renderDailyChart, offsetDay } from '../src/daily-chart';
import { renderMetricDetails } from '../src/metric-details';
import { saveUsageSnapshot } from '../src/usage-snapshots';

const now = new Date('2026-12-04T18:00:00Z'), end = '2026-12-04';
beforeEach(async () => {
  await env.DB.batch(['daily_active','daily_rollup','monthly_active','monthly_rollup','first_launch_receipts','first_launch_totals','usage_dashboard_snapshots','github_download_snapshots'].map(table => env.DB.prepare(`DELETE FROM ${table}`)));
  vi.restoreAllMocks();
});

describe('daily history calculations', () => {
  it('reconciles rolling averages and first launches using days before the chart, and preserves dimension filters', async () => {
    await env.DB.batch([
      env.DB.prepare('INSERT INTO daily_rollup VALUES (?, ?, ?, ?, ?)').bind('2026-11-05','1.0','stable','installer',30),
      env.DB.prepare('INSERT INTO daily_rollup VALUES (?, ?, ?, ?, ?)').bind(end,'1.0','stable','installer',60),
      env.DB.prepare('INSERT INTO daily_rollup VALUES (?, ?, ?, ?, ?)').bind(end,'2.0','preview','portable',900),
      env.DB.prepare('INSERT INTO daily_active VALUES (?, ?, ?, ?, ?)').bind(end,'private-daily-token','1.0','stable','installer'),
      env.DB.prepare('INSERT INTO first_launch_totals VALUES (?, ?, ?, ?, ?)').bind('2026-11-05','1.0','stable','installer',2),
      env.DB.prepare('INSERT INTO first_launch_totals VALUES (?, ?, ?, ?, ?)').bind(end,'1.0','stable','installer',3),
    ]);
    const filters = new URLSearchParams({version:'1.0',channel:'stable',installation:'installer'});
    const average = await loadAppMetricHistory(env.DB,'average','2026-12-03',end,filters,now);
    expect(average.points.map(p=>p.value)).toEqual([1,3]);
    const launches = await loadAppMetricHistory(env.DB,'first-launches','2026-12-03',end,filters,now);
    expect(launches.points.map(p=>p.value)).toEqual([2,5]);
    const daily = await loadAppMetricHistory(env.DB,'active',end,end,filters,now);
    expect(daily.points[0]?.value).toBe(61);
    expect(JSON.stringify(daily)).not.toContain('private-daily-token');
  });

  it('records exact aggregate monthly snapshots, updates the same day and leaves earlier days blank', async () => {
    await saveUsageSnapshot(env.DB,new Date('2026-11-30T23:00:00Z'));
    await env.DB.prepare('INSERT INTO monthly_active VALUES (?, ?, ?, ?, ?)').bind('2026-12','private-monthly-token','1.0','stable','installer').run();
    await saveUsageSnapshot(env.DB,new Date('2026-12-03T20:00:00Z'));
    await env.DB.prepare('INSERT INTO monthly_rollup VALUES (?, ?, ?, ?, ?)').bind('2026-12','2.0','stable','installer',4).run();
    await saveUsageSnapshot(env.DB,now);
    await saveUsageSnapshot(env.DB,new Date('2026-12-04T10:00:00Z'));
    const reach=await loadAppMetricHistory(env.DB,'monthly','2026-12-02',end,new URLSearchParams(),now);
    expect(reach.points.map(p=>p.value)).toEqual([null,1,5]);
    const versions=await loadAppMetricHistory(env.DB,'versions','2026-12-02',end,new URLSearchParams(),now);
    expect(versions.points.map(p=>p.value)).toEqual([null,1,2]);
    const filtered=await loadAppMetricHistory(env.DB,'monthly',end,end,new URLSearchParams({version:'1.0'}),now);
    expect(filtered.points[0]?.value).toBe(1);
    const snapshots=await env.DB.prepare('SELECT * FROM usage_dashboard_snapshots').all();
    expect(snapshots.results).toHaveLength(3);
    expect(JSON.stringify(snapshots.results)).not.toContain('private-monthly-token');
    const last=snapshots.results.find(row=>row.day===end);
    expect(last?.observed_at).toBe(now.toISOString());
  });

  it('keeps unobserved download days blank and uses the requested historical window', async () => {
    const assets=(count:number)=>JSON.stringify([{id:1,count,createdAt:'2026-01-01T00:00:00Z'}]);
    for(const [time,total] of [['2026-10-01T23:55:00Z',10],['2026-10-02T00:05:00Z',12],['2026-10-02T23:55:00Z',14]] as const) {
      await env.DB.prepare('INSERT INTO github_download_snapshots VALUES (?, ?, ?, ?)').bind(time,time.slice(0,10),assets(total),total).run();
    }
    const history=await loadAppMetricHistory(env.DB,'github-daily','2026-10-01','2026-10-03',new URLSearchParams(),now);
    expect(history.points.map(p=>p.value)).toEqual([null,4,null]);
    const total=await loadAppMetricHistory(env.DB,'github-total','2026-10-01','2026-10-03',new URLSearchParams(),now);
    expect(total.points.map(p=>p.value)).toEqual([10,14,null]);
    const rolling=await loadAppMetricHistory(env.DB,'github-seven','2026-10-02','2026-10-03',new URLSearchParams(),now);
    expect(rolling.points.map(p=>p.value)).toEqual([4,4]);
    expect(rolling.points.every(p=>p.status==='Partial coverage')).toBe(true);
  });

  it('rejects invalid app dates and preserves short chosen ranges', async () => {
    for(const query of ['metric=active&start=2026-02-30&end=2026-03-01','metric=unknown&start=2026-12-01&end=2026-12-04','metric=active&start=2026-12-04&end=2026-12-01']) {
      await expect(renderAppMetricDetails(new URL(`https://stats.example/app/details?${query}`),env.DB,now,'')).rejects.toThrow();
    }
    const html=await renderAppMetricDetails(new URL(`https://stats.example/app/details?metric=active&start=2026-12-01&end=${end}`),env.DB,now,'');
    expect(html).toContain('2026-12-01 to 2026-12-04');
  });
});

describe('website and search charts', () => {
  it('calculates daily engagement with matching filtered daily page-view denominators', async () => {
    const fetcher=vi.spyOn(globalThis,'fetch').mockImplementation(async(input)=>{
      const q=new URL(String(input)).searchParams;
      expect(q.get('source')).toBe('google');
      expect(q.get('page')).toBe('/guide/');
      const engaged=q.get('metric')==='engaged';
      return Response.json({protocol:1,data:{count:engaged?3:12,pageViews:12,rows:[],journeys:[],breakdowns:[{dimension:'day',label:'2026-12-03',secondary:'',count:engaged?3:12}]}});
    });
    const html=await renderMetricDetails(new URL('https://stats.example/website/details?metric=engaged&start=2026-12-02&end=2026-12-04&source=google&page=%2Fguide%2F'),{NEON_ANALYTICS_URL:'https://neon.example',NEON_ANALYTICS_CREDENTIALS:'test'},now,'');
    expect(html).toContain('2026-12-03: 25%');
    expect(html).toContain('No page views');
    expect(html).toContain('percentage points');
    expect(fetcher).toHaveBeenCalledTimes(2);
  });

  it.each(['google-clicks','google-impressions','google-ctr','google-position'])('charts %s without treating pending or undefined rates as zero', async metric => {
    const pair=await crypto.subtle.generateKey({name:'RSASSA-PKCS1-v1_5',modulusLength:2048,publicExponent:new Uint8Array([1,0,1]),hash:'SHA-256'},true,['sign','verify']) as CryptoKeyPair;
    const bytes=new Uint8Array(await crypto.subtle.exportKey('pkcs8',pair.privateKey) as ArrayBuffer);
    const key=`-----BEGIN PRIVATE KEY-----\n${btoa(String.fromCharCode(...bytes))}\n-----END PRIVATE KEY-----`;
    const requests:Record<string,unknown>[]=[];
    vi.spyOn(globalThis,'fetch').mockImplementation(async(input,init)=>{
      if(String(input).includes('oauth2')) return Response.json({access_token:'test-only',expires_in:3600});
      const body=JSON.parse(String(init?.body));requests.push(body);
      if(body.dimensions?.[0]==='date') return Response.json({metadata:{first_incomplete_date:'2026-12-03'},rows:[{keys:['2026-12-01'],clicks:1,impressions:10,ctr:.1,position:4.5}]});
      return Response.json({rows:[]});
    });
    const html=await renderMetricDetails(new URL(`https://stats.example/website/details?metric=${metric}&start=2026-12-01&end=${end}&query=test`),{NEON_ANALYTICS_URL:'https://neon.example',NEON_ANALYTICS_CREDENTIALS:'test',GOOGLE_SERVICE_ACCOUNT_JSON:JSON.stringify({client_email:'test@project.iam.gserviceaccount.com',private_key:key}),SEARCH_CONSOLE_PROPERTY:'https://pitmedic.com/'},now,'');
    expect(html).toContain('daily-chart-svg');
    expect(html).not.toContain('2026-12-03: 0');
    if(metric==='google-position') expect(html).toContain('2026-12-01: 4.5');
    if(metric==='google-ctr') expect(html).toContain('2026-12-01: 10%');
    expect(requests.some(body=>JSON.stringify(body.dimensionFilterGroups).includes('test'))).toBe(true);
  });
});

it('escapes chart text, breaks lines at gaps and never computes a change across missing days', () => {
  const html=renderDailyChart('<script>',[{day:offsetDay(end,-2),value:3},{day:offsetDay(end,-1),value:null,status:'<missing>'},{day:end,value:5}]);
  expect(html).toContain('&lt;script&gt;');
  expect(html).toContain('&lt;missing&gt;');
  expect(html).not.toContain('<script>');
  expect(html).toMatch(/d="M[^"]+ M/);
  expect(html).not.toContain('+2');
  expect(html).toContain('tabindex="0"');
});
