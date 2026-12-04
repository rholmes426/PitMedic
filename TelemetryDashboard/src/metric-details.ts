import { type WebsiteAnalyticsEnv } from "./website-dashboard";
import { loadSearchConsoleData, type SearchConsoleEnv, type SearchMetricRow } from "./search-console";
import { chartRange, daysBetween, offsetDay, renderDailyChart } from './daily-chart';

export const esc = (v: string): string => v.replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]!));
const num = (v: number) => new Intl.NumberFormat("en-US",{maximumFractionDigits:1}).format(v);
export function detailUrl(metric: string, start: string, end: string, filters: Record<string,string> = {}): string {
  return `/website/details?${new URLSearchParams({...filters,metric,start,end})}`;
}
export function metricLink(value: string | number, href: string): string {
  return `<a class="metric-link" href="${esc(href)}">${esc(typeof value === "number" ? num(value) : value)}</a>`;
}
export function webRange(now: Date, days = 30): {start:string;end:string} {
  const end = now.toISOString().slice(0,10);
  return {end,start:new Date(Date.parse(end)-86400000*(days-1)).toISOString().slice(0,10)};
}
export class InvalidDetailRequest extends Error {}
export function detailParams(url: URL): URLSearchParams {
  const q = url.searchParams;
  const day = (v:string|null) => !!v && /^\d{4}-\d{2}-\d{2}$/.test(v) && Number.isFinite(Date.parse(v)) && new Date(v).toISOString().slice(0,10)===v;
  const start=q.get("start"),end=q.get("end");
  if (!day(start)||!day(end)||start!>end!||Date.parse(end!)-Date.parse(start!)>365*86400000) throw new InvalidDetailRequest("Choose a valid date range of up to 366 days.");
  if (!["views","organic","engaged","engaged-count","downloads","navigation","google-clicks","google-impressions","google-ctr","google-position"].includes(q.get("metric")||"")) throw new InvalidDetailRequest("Choose a supported metric.");
  const clean = new URLSearchParams();
  for (const key of ["metric","start","end","page","source","device","country","product","target","traffic","query"]) {
    const value = q.get(key);
    if (value!==null) {
      if(value.length>512) throw new InvalidDetailRequest("Filter is too long.");
      if(key==='page' && (!value.startsWith('/')||value.startsWith('//')||/[?#]/.test(value))) throw new InvalidDetailRequest("Invalid page filter.");
      clean.set(key,value);
    }
  }
  return clean;
}
const labels: Record<string,string> = {views:"Page views",organic:"Organic entries",engaged:"Engagement",'engaged-count':'Engaged views',downloads:"Installer clicks",navigation:"Internal link clicks","google-clicks":"Google clicks","google-impressions":"Google impressions","google-ctr":"Google CTR","google-position":"Google average position"};
type Breakdown = {dimension:string;label:string;secondary:string;count:number};
type DetailRow = {path:string;source:string;traffic_type:string;device_type:string;country:string;target:string;count:number};
type DetailData = {count:number;pageViews:number;breakdowns:Breakdown[];rows:DetailRow[];journeys:{path:string;target:string;count:number}[]};

export async function renderMetricDetails(url:URL,env:WebsiteAnalyticsEnv & SearchConsoleEnv,now:Date,styles:string):Promise<string> {
  const q=detailParams(url),metric=q.get('metric')!,start=q.get('start')!,end=q.get('end')!;
  const google=metric.startsWith('google-');
  const graphRange=chartRange(start,end);
  const countMetric=metric==='engaged'?'engaged-count':metric;
  const filtered=(key:string,value:string) => {const next=new URLSearchParams(q);next.set('metric',countMetric);next.set(key,value);return `/website/details?${next}`;};
  const link=(value:string|number,key:string,label:string) => metricLink(value,filtered(key,label));
  let content:string;
  if(google) {
    const data=await loadSearchConsoleData(env,now,{start,end,page:q.get('page')||undefined,query:q.get('query')||undefined,country:q.get('country')||undefined,device:q.get('device')||undefined});
    if(!data.available) content=`<div class="empty">${esc(data.message)}</div>`;
    else {
      const pending=data.daily.every(r=>r.status==='pending');
      const graphData=graphRange.start===start?data:await loadSearchConsoleData(env,now,{start:graphRange.start,end,page:q.get('page')||undefined,query:q.get('query')||undefined,country:q.get('country')||undefined,device:q.get('device')||undefined});
      const graph=graphData.available?renderDailyChart(`${labels[metric]} each day`,graphData.daily.map(row=>({day:row.date,value:row.status==='pending'?null:metric==='google-clicks'?row.clicks:metric==='google-impressions'?row.impressions:metric==='google-ctr'?(row.impressions?row.clicks/row.impressions*100:null):row.impressions&&row.position?row.position:null,status:row.status==='pending'?'Awaiting data':row.status==='preliminary'?'Preliminary':'Finalized'})),{suffix:metric==='google-ctr'?'%':'',timeZone:'Pacific',note:`Daily values for ${graphRange.start} to ${end}, using the same filters. Preliminary data may change; awaiting data stays blank. ${metric==='google-position'?'Lower average position is better.':''}`}):'<section class="panel"><p>Daily Google history is temporarily unavailable.</p></section>';
      const value=metric==='google-clicks'?data.clicks:metric==='google-impressions'?data.impressions:metric==='google-ctr'?`${num(data.ctr*100)}%`:data.position?num(data.position):'—';
      const searchLink=(value:string|number,selectedMetric:string,dimension:string,label:string) => metricLink(value,detailUrl(selectedMetric,start,end,{...Object.fromEntries([...q].filter(([key])=>!['metric','start','end'].includes(key))),[dimension]:label}));
      const searchTable=(title:string,rows:SearchMetricRow[],dimension?:string) => `<section class="panel"><h2>${title}</h2><div class="table-wrap"><table><thead><tr><th>${dimension==='query'?'Query':'Dimension'}</th><th>Clicks</th><th>Impressions</th><th>CTR</th><th>Position</th></tr></thead><tbody>${rows.map(r=>`<tr><td>${esc(r.label)}</td><td class="number">${dimension?searchLink(r.clicks,'google-clicks',dimension,r.label):num(r.clicks)}</td><td class="number">${dimension?searchLink(r.impressions,'google-impressions',dimension,r.label):num(r.impressions)}</td><td class="number">${dimension?searchLink(`${num(r.ctr*100)}%`,'google-ctr',dimension,r.label):`${num(r.ctr*100)}%`}</td><td class="number">${dimension?searchLink(r.position?num(r.position):'—','google-position',dimension,r.label):r.position?num(r.position):'—'}</td></tr>`).join('')||'<tr><td colspan="5">No reported rows for this selection.</td></tr>'}</tbody></table></div></section>`;
      content=`<section class="panel"><span class="eyebrow">${esc(labels[metric] || metric)}</span><h2>${pending?'Awaiting Google data':esc(String(value))}</h2><p>${data.daily.some(r=>r.status!=='final')?'This range includes preliminary or awaiting data. Google may revise it.':'Finalized date range.'} Lower average position is better.</p><p>Google omits some queries for privacy. Page impressions can exceed site impressions when several pages appear in one search; these breakdowns may not sum to the site total.</p></section>${graph}${searchTable('Landing pages',data.pages,'page')}${searchTable('Visible search queries',data.queries,'query')}${searchTable('Countries',data.countries||[],'country')}${searchTable('Devices',data.devices||[],'device')}`;
    }
  } else {
    const sourceParams=new URLSearchParams(q);if(metric==='engaged-count')sourceParams.set('metric','engaged');
    const response=await fetch(`${env.NEON_ANALYTICS_URL.replace(/\/+$/,'')}/v1/website-details?${sourceParams}`,{headers:{Authorization:`Basic ${env.NEON_ANALYTICS_CREDENTIALS.trim()}`},signal:AbortSignal.timeout(20000)});
    if(!response.ok) throw new Error('Website details are temporarily unavailable');
    const payload=await response.json() as {protocol:number;data:DetailData};
    if(payload.protocol!==1 || !payload.data || !Array.isArray(payload.data.rows)||!Array.isArray(payload.data.breakdowns)) throw new Error('Invalid website details');
    const data=payload.data;
    const fetchHistory=async(params:URLSearchParams):Promise<DetailData>=>{
      const response=await fetch(`${env.NEON_ANALYTICS_URL.replace(/\/+$/,'')}/v1/website-details?${params}`,{headers:{Authorization:`Basic ${env.NEON_ANALYTICS_CREDENTIALS.trim()}`},signal:AbortSignal.timeout(20000)});
      if(!response.ok) throw new Error('Website history is temporarily unavailable');
      const payload=await response.json() as {protocol:number;data:DetailData};
      if(payload.protocol!==1||!Array.isArray(payload.data?.breakdowns)) throw new Error('Invalid website history');
      return payload.data;
    };
    const graphParams=new URLSearchParams(sourceParams);graphParams.set('start',graphRange.start);
    const graphData=graphRange.start===start?data:await fetchHistory(graphParams);
    let viewData:DetailData|undefined;
    if(metric==='engaged'){const viewParams=new URLSearchParams(graphParams);viewParams.set('metric','views');viewData=await fetchHistory(viewParams);}
    const counts=new Map(graphData.breakdowns.filter(row=>row.dimension==='day').map(row=>[row.label,Number(row.count)]));
    const views=new Map(viewData?.breakdowns.filter(row=>row.dimension==='day').map(row=>[row.label,Number(row.count)]));
    const todayUtc=now.toISOString().slice(0,10);
    const graph=renderDailyChart(`${labels[metric]} each day`,daysBetween(graphRange.start,end).map(day=>({day,value:day>todayUtc?null:metric==='engaged'?(views.get(day)?(counts.get(day)??0)/views.get(day)!*100:null):counts.get(day)??0,status:day>todayUtc?'Future day':day===todayUtc?'Partial day':metric==='engaged'&&!views.get(day)?'No page views':'Daily aggregate'})),{suffix:metric==='engaged'?'%':'',note:`Daily values for ${graphRange.start} to ${end}, using the same filters. ${metric==='engaged'?'Engagement is engaged views divided by page views for each day. Days without page views have no rate.':'Counts are events, not unique people.'}`});
    const breakdown=(dimension:string,title:string) => `<section class="panel"><h2>${title}</h2><div class="table-wrap"><table><thead><tr><th>${title}</th><th>Count</th><th>Share</th></tr></thead><tbody>${data.breakdowns.filter(r=>r.dimension===dimension).map(r=>`<tr><td>${esc(r.label||'Unknown')} ${r.secondary?`<small>${esc(r.secondary)}</small>`:''}</td><td class="number">${dimension==='day'?metricLink(Number(r.count),detailUrl(countMetric,r.label,r.label,Object.fromEntries([...q].filter(([k])=>!['metric','start','end'].includes(k))))):link(Number(r.count),dimension,r.label)}</td><td class="number">${data.count?num(Number(r.count)/Number(data.count)*100):0}%</td></tr>`).join('')||'<tr><td colspan="3">No activity for this selection.</td></tr>'}</tbody></table></div></section>`;
    content=`<section class="panel"><span class="eyebrow">${esc(labels[metric] || metric)}</span><h2>${metric==='engaged'?`${num(data.pageViews?data.count/data.pageViews*100:0)}%` :num(Number(data.count))}</h2><p>${metric==='engaged'?`${num(Number(data.count))} engaged views / ${num(Number(data.pageViews))} page views. `:''}Counts are events, not unique people.</p></section>
    ${graph}<div class="web-grid two">${breakdown('page','Pages')}${breakdown('source','Referring domains and sources')}</div>
    <section class="panel"><h2>Pages and their traffic sources</h2><p>External referrals show domains. Exact external referring-page URLs are not collected.</p><div class="table-wrap"><table><thead><tr><th>Page</th><th>Source</th><th>Type</th><th>Device</th><th>Count</th></tr></thead><tbody>${data.rows.map(r=>`<tr><td>${esc(r.path)}${r.target?`<small>Target: ${esc(r.target)}</small>`:''}</td><td>${esc(r.source)}</td><td>${esc(r.traffic_type)}</td><td>${esc(r.device_type)}</td><td class="number">${metricLink(Number(r.count),detailUrl(countMetric,start,end,{...Object.fromEntries(q),page:r.path,source:r.source,traffic:r.traffic_type,device:r.device_type,country:r.country,target:r.target}))}</td></tr>`).join('')||'<tr><td colspan="5">No matching activity.</td></tr>'}</tbody></table></div></section>
    <div class="web-grid two">${breakdown('device','Devices')}${breakdown('country','Countries')}</div>${breakdown('day','Daily counts')}
    <section class="panel"><h2>Internal links clicked</h2><p>These are recorded link clicks during the selected range, not inferred visitor sessions.</p><div class="table-wrap"><table><thead><tr><th>From page</th><th>To page</th><th>Clicks</th></tr></thead><tbody>${data.journeys.map(r=>`<tr><td>${esc(r.path)}</td><td>${esc(r.target)}</td><td>${metricLink(Number(r.count),detailUrl('navigation',start,end,{page:r.path,target:r.target}))}</td></tr>`).join('')||'<tr><td colspan="3">No recorded internal link clicks.</td></tr>'}</tbody></table></div></section>`;
  }
  const today=google?new Intl.DateTimeFormat("en-CA",{timeZone:"America/Los_Angeles",year:"numeric",month:"2-digit",day:"2-digit"}).format(now):webRange(now,1).end;
  const previousDay=offsetDay(today,-1);
  const presetFilters=Object.fromEntries([...q].filter(([key])=>!['metric','start','end'].includes(key)));
  const presets:[string,string,string][]=[['Today',today,today],['Yesterday',previousDay,previousDay],['Last 7 days',new Date(Date.parse(today)-6*86400000).toISOString().slice(0,10),today],['Last 30 days',new Date(Date.parse(today)-29*86400000).toISOString().slice(0,10),today]];
  const shortcuts=presets.map(([label,from,to])=>`<a class="metric-link" href="${esc(detailUrl(metric,from,to,presetFilters))}"${start===from&&end===to?' aria-current="date"':''}>${label}</a>`).join(' · ');
  const filters=[...q].filter(([k])=>!['metric','start','end'].includes(k)).map(([k,v])=>`<span>${esc(k)}: ${esc(v)} ${metricLink('Remove',(()=>{const next=new URLSearchParams(q);next.delete(k);return `/website/details?${next}`;})())}</span>`).join(' · ');
  return `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>${esc(labels[metric] || metric)} · PitMedic Analytics</title><style>${styles}</style></head><body><header><a class="brand" href="/dashboard"><strong>PIT</strong><em>MEDIC</em><span>ANALYTICS</span></a><nav class="dashboard-nav"><a href="/dashboard">Overview</a><a href="/app">App usage</a><a href="/website">Website &amp; search</a></nav><span class="private-pill">PRIVATE</span></header><main><section class="intro"><div><a class="panel-link" href="/website">Back to website &amp; search</a><h1>${esc(labels[metric] || metric)}</h1><p>${esc(start)} to ${esc(end)} · ${google?'Pacific time':'UTC'} daily aggregates</p><p>${filters}</p></div></section><section class="panel"><nav aria-label="Date shortcuts" style="margin-bottom:16px">${shortcuts}</nav><form method="get" action="/website/details">${[...q].filter(([k])=>!['start','end'].includes(k)).map(([k,v])=>`<input type="hidden" name="${esc(k)}" value="${esc(v)}">`).join('')}<label>From <input type="date" name="start" required value="${start}"></label> <label>To <input type="date" name="end" required value="${end}"></label> <button type="submit">Apply dates</button></form></section>${content}<footer>Private daily aggregates. No visitor identifiers or full external referring URLs.</footer></main></body></html>`;
}
