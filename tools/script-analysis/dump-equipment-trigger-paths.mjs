/** Link equipment/socket API wrappers to their actual TriggerEvaluate condition handlers. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT = path.join(ROOT, 'data/raw/sandbox-dump');
const src = fs.readFileSync(path.join(ROOT, 'data/_spike/war3map.deob.j'), 'utf8');
const functions = new Map();
let current = null;
for (const [i, line] of src.split(/\r?\n/).entries()) {
  const m = line.match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
  if (m) current = { name: m[1], params: m[2], returns: m[3], startLine: i + 1, lines: [] };
  if (!current) continue;
  current.lines.push(line);
  if (line.trim() === 'endfunction') { current.endLine=i+1; current.source = current.lines.join('\n'); functions.set(current.name, current); current = null; }
}
const handlers = new Map();
for (const m of src.matchAll(/call TriggerAddCondition\((\w+),Condition\(function\s+(\w+)\)\)/g)) {
  const values=handlers.get(m[1])??[]; values.push(m[2]); handlers.set(m[1],values);
}
const wrappers = ['VN1','VNX','VNK','VNC','VNp','VNf','VNW','VNu','VNe','Vp6','VpD','Vp7','Vp8','VpV','Vpz','VpL','VpH','Vp2','Vpi','Vpg','Vpl','VpF','VpE','Vpd','Vpm','VpB','VpO','Vpn','Vpo','Vp1','Vpw','Vp0','Vpb','VpN','Vpp','Vpf'];
const result = [];
for (const name of wrappers) {
  const fn = functions.get(name); if (!fn) continue;
  const trig = fn.source.match(/TriggerEvaluate\((\w+)\)/)?.[1] ?? null;
  const triggerHandlers = trig ? [...new Set(handlers.get(trig)??[])] : [];
  const closureNames=new Set(),queue=[...triggerHandlers];
  while(queue.length){
    const current=queue.pop(); if(closureNames.has(current)||!functions.has(current))continue;
    closureNames.add(current); const body=functions.get(current).source;
    for(const m of body.matchAll(/\b([A-Za-z_]\w*)\s*\(/g))if(functions.has(m[1]))queue.push(m[1]);
    for(const m of body.matchAll(/\bfunction\s+([A-Za-z_]\w*)\b/g))if(functions.has(m[1]))queue.push(m[1]);
    for(const m of body.matchAll(/ExecuteFunc\("([A-Za-z_]\w*)"\)/g))if(functions.has(m[1]))queue.push(m[1]);
  }
  const closure=[...closureNames].map(n=>functions.get(n)).sort((a,b)=>a.startLine-b.startLine);
  result.push({ wrapper: name, wrapperParams: fn.params, wrapperLine: fn.startLine, trigger: trig, handlers:triggerHandlers,
    handlerLine: triggerHandlers.length?Math.min(...triggerHandlers.map(h=>functions.get(h)?.startLine??Infinity)):null,
    handlerSources:triggerHandlers.map(h=>{const f=functions.get(h);return {name:h,params:f.params,returns:f.returns,startLine:f.startLine,endLine:f.endLine,source:f.source};}),
    closureFunctionCount:closure.length,closureFunctions:closure.map(({name,params,returns,startLine,endLine,source})=>({name,params,returns,startLine,endLine,source})) });
}
const file = path.join(OUT, 'equipment-trigger-paths-source.json');
fs.writeFileSync(file, JSON.stringify({ source: 'data/_spike/war3map.deob.j', triggerCount:handlers.size,registeredTriggerCount: handlers.size, wrapperCount: result.length, paths: result }, null, 2) + '\n');
console.log(JSON.stringify({ registeredTriggerCount: handlers.size, wrapperCount: result.length, resolvedWrappers: result.filter(x=>x.handlers.length).length, closureFunctions:result.reduce((n,x)=>n+x.closureFunctionCount,0), bytes: fs.statSync(file).size }));
