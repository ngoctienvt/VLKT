/** Join every extracted map trigger to its exact JASS condition/action source. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const triggers=JSON.parse(fs.readFileSync(path.join(DIR,'triggers.json'),'utf8'));
const functions=JSON.parse(fs.readFileSync(path.join(DIR,'jass-function-source.json'),'utf8')).functions;
const byName=new Map(functions.map(f=>[f.name,f]));
const handlerNames=[...new Set(triggers.flatMap(t=>[...t.conditions,...t.actions]))].sort();
const missing=handlerNames.filter(name=>!byName.has(name));
if(missing.length)throw new Error(`Trigger handlers missing JASS source: ${missing.join(', ')}`);
const handlers=Object.fromEntries(handlerNames.map(name=>{const f=byName.get(name);return[name,{params:f.params,returns:f.returns,startLine:f.startLine,endLine:f.endLine,source:f.source}]}));
const result={source:'data/raw/triggers.json + data/_spike/war3map.deob.j',method:'every extracted trigger linked to source bodies for all referenced condition/action functions',triggerCount:triggers.length,handlerReferenceCount:triggers.reduce((n,t)=>n+t.conditions.length+t.actions.length,0),uniqueHandlerCount:handlerNames.length,triggers:triggers.map(t=>({...t,conditionSources:t.conditions,actionSources:t.actions})),handlers};
fs.writeFileSync(path.join(DIR,'trigger-handler-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({triggers:result.triggerCount,handlerReferences:result.handlerReferenceCount,uniqueHandlers:result.uniqueHandlerCount,missing:missing.length,bytes:fs.statSync(path.join(DIR,'trigger-handler-source.json')).size}));
