/** Build per-handler call closures for every extracted map trigger. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''),DIR=path.join(ROOT,'data/raw/sandbox-dump');
const triggers=JSON.parse(fs.readFileSync(path.join(DIR,'triggers.json'),'utf8'));
const functions=JSON.parse(fs.readFileSync(path.join(DIR,'jass-function-source.json'),'utf8')).functions;
const byName=new Map(functions.map(f=>{const code=f.source.replace(/"(?:\\.|[^"\\])*"/g,'""').replace(/\/\*[\s\S]*?\*\//g,'');const calls=[...new Set([...code.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(m=>m[1]))];const callbackCode=code.replace(/^function\s+\w+\s+takes[^\n]*$/gm,'');const callbackFunctions=[...new Set([...callbackCode.matchAll(/\bfunction\s+([A-Za-z_]\w*)/g)].map(m=>m[1]))];return[f.name,{...f,calls,callbackFunctions}]}));
const source=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
const callbacksByTrigger=new Map();
for(const m of source.matchAll(/call\s+TriggerAddCondition\((\w+)\s*,\s*(?:Condition|Filter)\(function\s+(\w+)\)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
for(const m of source.matchAll(/call\s+TriggerAddAction\((\w+)\s*,\s*function\s+(\w+)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
const stringsByVariable=new Map();
for(const m of source.matchAll(/\bset\s+(\w+)\s*=\s*"([A-Za-z_]\w*)"/g))if(byName.has(m[2]))stringsByVariable.set(m[1],[...(stringsByVariable.get(m[1])??[]),m[2]]);
const triggerCallbacks=f=>[...new Set([...f.source.matchAll(/\bTrigger(?:Evaluate|Execute)\((\w+)\)/g)].flatMap(m=>callbacksByTrigger.get(m[1])??[]))].filter(n=>byName.has(n));
const executeFuncTargets=f=>[...new Set([...f.source.matchAll(/\bExecuteFunc\((?:"([A-Za-z_]\w*)"|(\w+))\)/g)].flatMap(m=>m[1]?[m[1]]:stringsByVariable.get(m[2])??[]))];
const mapTriggerRoots=new Set(triggers.flatMap(t=>[...t.conditions,...t.actions]));
const registeredCallbackRoots=new Set([...callbacksByTrigger.values()].flat().filter(n=>byName.has(n)));
const staticExecuteFuncRoots=new Set([...stringsByVariable.values()].flat().filter(n=>byName.has(n)));
const literalExecuteFuncRoots=new Set([...source.matchAll(/\bExecuteFunc\("([A-Za-z_]\w*)"\)/g)].map(m=>m[1]).filter(n=>byName.has(n)));
const engineEntryRoots=new Set(['config','main'].filter(n=>byName.has(n)));
const roots=[...new Set([...engineEntryRoots,...mapTriggerRoots,...registeredCallbackRoots,...staticExecuteFuncRoots,...literalExecuteFuncRoots])].sort();
const closures={},union=new Set();
for(const root of roots){const seen=new Set(),queue=[root];while(queue.length){const name=queue.pop();if(seen.has(name)||!byName.has(name))continue;seen.add(name);union.add(name);const f=byName.get(name);for(const next of [...f.calls,...f.callbackFunctions,...triggerCallbacks(f),...executeFuncTargets(f)])if(byName.has(next))queue.push(next);}closures[root]=[...seen].sort();}
const rows=[...union].sort().map(name=>{const f=byName.get(name);return{name,params:f.params,returns:f.returns,startLine:f.startLine,endLine:f.endLine,calls:f.calls.filter(n=>byName.has(n)),callbackFunctions:f.callbackFunctions.filter(n=>byName.has(n)),triggerCallbacks:triggerCallbacks(f),executeFuncTargets:executeFuncTargets(f),source:f.source};});
const unreachableFunctions=functions.filter(f=>!union.has(f.name)).map(f=>({name:f.name,startLine:f.startLine,endLine:f.endLine,sourceFile:'jass-function-source.json'}));
const result={source:'data/raw/sandbox-dump/triggers.json + data/_spike/war3map.deob.j',method:'transitive direct-call, static function-code callback, TriggerEvaluate/Execute callback, and literal or statically assigned ExecuteFunc closure from engine entrypoints, map handlers, and every named JASS trigger callback registration',sourceFunctionCount:functions.length,triggerCount:triggers.length,engineEntryRoots:[...engineEntryRoots],mapTriggerHandlerRoots:mapTriggerRoots.size,registeredCallbackRoots:registeredCallbackRoots.size,staticExecuteFuncRoots:staticExecuteFuncRoots.size,literalExecuteFuncRoots:literalExecuteFuncRoots.size,triggerHandlerRoots:roots.length,reachableFunctionCount:rows.length,unreachableFunctionCount:unreachableFunctions.length,unreachableFunctions,closureByHandler:closures,triggers:triggers.map(t=>({id:t.id,enabled:t.enabled,events:t.events,conditions:t.conditions,actions:t.actions})),functions:rows,triggerCallbackRegistrations:callbacksByTrigger.size,limitations:['Runtime-built ExecuteFunc strings and callback handles without a static function-name value are not resolved. Unreachable functions remain fully preserved in jass-function-source.json.']};
fs.writeFileSync(path.join(DIR,'trigger-callgraphs-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({triggers:result.triggerCount,handlerRoots:roots.length,reachableFunctions:rows.length,largestClosure:Math.max(0,...Object.values(closures).map(c=>c.length))}));
