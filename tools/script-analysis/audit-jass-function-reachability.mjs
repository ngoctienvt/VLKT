/** Classify JASS functions outside the statically reachable engine/trigger graph. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''),DIR=path.join(ROOT,'data/raw/sandbox-dump');
const sourceDump=JSON.parse(fs.readFileSync(path.join(DIR,'jass-function-source.json'),'utf8'));
const graph=JSON.parse(fs.readFileSync(path.join(DIR,'trigger-callgraphs-source.json'),'utf8'));
const triggers=JSON.parse(fs.readFileSync(path.join(DIR,'triggers.json'),'utf8'));
const byName=new Map(sourceDump.functions.map(f=>[f.name,f]));
const reachable=new Set(graph.functions.map(f=>f.name));
const incoming=new Map(sourceDump.functions.map(f=>[f.name,{fromReachable:[],fromUnreachable:[],edgeKinds:new Set()}]));
const add=(target,parent,kind)=>{const row=incoming.get(target);if(!row)return;row[parent===null?'fromReachable':reachable.has(parent)?'fromReachable':'fromUnreachable'].push(parent??kind);row.edgeKinds.add(kind);};
const callbackByTrigger=new Map();
const src=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
for(const m of src.matchAll(/call\s+TriggerAddCondition\((\w+)\s*,\s*(?:Condition|Filter)\(function\s+(\w+)\)\)/g))callbackByTrigger.set(m[1],[...(callbackByTrigger.get(m[1])??[]),m[2]]);
for(const m of src.matchAll(/call\s+TriggerAddAction\((\w+)\s*,\s*function\s+(\w+)\)/g))callbackByTrigger.set(m[1],[...(callbackByTrigger.get(m[1])??[]),m[2]]);
const staticStrings=new Map();
for(const m of src.matchAll(/\bset\s+(\w+)\s*=\s*"([A-Za-z_]\w*)"/g))if(byName.has(m[2]))staticStrings.set(m[1],[...(staticStrings.get(m[1])??[]),m[2]]);
for(const f of sourceDump.functions){
 const code=f.source.replace(/"(?:\\.|[^"\\])*"/g,'""').replace(/\/\*[\s\S]*?\*\//g,'');
 for(const m of code.matchAll(/\b([A-Za-z_]\w*)\s*\(/g))if(byName.has(m[1]))add(m[1],f.name,'direct_call');
 const callbackCode=code.replace(/^function\s+\w+\s+takes[^\n]*$/gm,'');
 for(const m of callbackCode.matchAll(/\bfunction\s+([A-Za-z_]\w*)/g))if(byName.has(m[1]))add(m[1],f.name,'code_callback');
 for(const m of code.matchAll(/\bTrigger(?:Evaluate|Execute)\((\w+)\)/g))for(const target of callbackByTrigger.get(m[1])??[])add(target,f.name,'trigger_callback');
 for(const m of code.matchAll(/\bExecuteFunc\((?:"([A-Za-z_]\w*)"|(\w+))\)/g))for(const target of m[1]?[m[1]]:staticStrings.get(m[2])??[])add(target,f.name,'static_execute_func');
}
for(const t of triggers)for(const name of [...t.conditions,...t.actions])add(name,null,'map_trigger_root');
for(const name of graph.engineEntryRoots)add(name,null,'engine_entry_root');
for(const name of [...callbackByTrigger.values()].flat())add(name,null,'static_trigger_registration_root');
for(const name of [...staticStrings.values()].flat())add(name,null,'static_execute_func_root');
for(const m of src.matchAll(/\bExecuteFunc\("([A-Za-z_]\w*)"\)/g))add(m[1],null,'literal_execute_func_root');
const stringReferrers=new Map();
for(const f of sourceDump.functions)for(const m of f.source.matchAll(/"((?:\\.|[^"\\])*)"/g))if(byName.has(m[1]))stringReferrers.set(m[1],[...(stringReferrers.get(m[1])??[]),f.name]);
const rows=sourceDump.functions.filter(f=>!reachable.has(f.name)).map(f=>{const x=incoming.get(f.name);return{name:f.name,startLine:f.startLine,endLine:f.endLine,classification:x.fromReachable.length?'static_incoming_from_reachable_graph':x.fromUnreachable.length?'only_referenced_from_unreachable_functions':'no_static_incoming_reference',nameAppearsAsStringLiteral:stringReferrers.has(f.name),stringLiteralReferrers:[...new Set(stringReferrers.get(f.name)??[])].slice(0,20),edgeKinds:[...x.edgeKinds].sort(),reachableParents:[...new Set(x.fromReachable)].slice(0,20),unreachableParents:[...new Set(x.fromUnreachable)].slice(0,10),sourceFile:'jass-function-source.json'};});
const result={source:'jass-function-source.json + trigger-callgraphs-source.json + war3map.deob.j',sourceFunctionCount:sourceDump.functionCount,reachableFunctionCount:reachable.size,unreachableFunctionCount:rows.length,unreachableReferencedFromReachable:rows.filter(x=>x.classification==='static_incoming_from_reachable_graph').length,onlyReferencedFromUnreachable:rows.filter(x=>x.classification==='only_referenced_from_unreachable_functions').length,noStaticIncoming:rows.filter(x=>x.classification==='no_static_incoming_reference').length,noStaticIncomingNameAppearsAsLiteral:rows.filter(x=>x.classification==='no_static_incoming_reference'&&x.nameAppearsAsStringLiteral).length,functions:rows,limitations:['Runtime-computed ExecuteFunc targets or callback handles without a static function reference cannot be assigned an incoming edge; the full source remains available.']};
fs.writeFileSync(path.join(DIR,'function-reachability-audit.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({sourceFunctions:result.sourceFunctionCount,reachable:result.reachableFunctionCount,unreachable:result.unreachableFunctionCount,unreachableReferencedFromReachable:result.unreachableReferencedFromReachable,onlyReferencedFromUnreachable:result.onlyReferencedFromUnreachable,noStaticIncoming:result.noStaticIncoming}));
