/** Preserve transitive direct-call source closures for static and repeatable quest logic. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''),DIR=path.join(ROOT,'data/raw/sandbox-dump');
const lines=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8').split(/\r?\n/);
const functions=[];let current=null;
for(let i=0;i<lines.length;i++){
 const h=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(h)current={name:h[1],params:h[2],returns:h[3],startLine:i+1,body:[]};
 if(!current)continue;
 current.body.push(lines[i]);
 if(lines[i].trim()==='endfunction'){
  current.endLine=i+1;current.source=current.body.join('\n');
  const code=current.source.replace(/"(?:\\.|[^"\\])*"/g,'""').replace(/\/\*[\s\S]*?\*\//g,'');
  current.calls=[...new Set([...code.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(m=>m[1]))];
  const callbackCode=code.replace(/^function\s+\w+\s+takes[^\n]*$/gm,'');
  current.callbackFunctions=[...new Set([...callbackCode.matchAll(/\bfunction\s+([A-Za-z_]\w*)/g)].map(m=>m[1]))];
  functions.push(current);current=null;
 }
}
const byName=new Map(functions.map(f=>[f.name,f]));
const callbacksByTrigger=new Map();
const source=lines.join('\n');
const functionStringTargets=new Map();
for(const m of source.matchAll(/\bset\s+(\w+)\s*=\s*"([A-Za-z_]\w*)"/g))if(byName.has(m[2]))functionStringTargets.set(m[1],[...(functionStringTargets.get(m[1])??[]),m[2]]);
const dynamicFor=f=>[...new Set([...f.source.matchAll(/\bExecuteFunc\((?:"([A-Za-z_]\w*)"|(\w+))\)/g)].flatMap(m=>m[1]?[m[1]]:functionStringTargets.get(m[2])??[]))];
for(const m of source.matchAll(/call\s+TriggerAddCondition\((\w+)\s*,\s*(?:Condition|Filter)\(function\s+(\w+)\)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
for(const m of source.matchAll(/call\s+TriggerAddAction\((\w+)\s*,\s*function\s+(\w+)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
const dispatchFor=f=>[...new Set([...f.source.matchAll(/\bTrigger(?:Evaluate|Execute)\((\w+)\)/g)].flatMap(m=>callbacksByTrigger.get(m[1])??[]))].filter(name=>byName.has(name));
const repeatable=JSON.parse(fs.readFileSync(path.join(DIR,'repeatable-quest-systems-source.json'),'utf8'));
const roots=[...new Set([...Object.values(repeatable.groups).flat().map(f=>f.name),'zof','aK0uc'])].sort();
const closures=new Map(),union=new Set();
for(const root of roots){const seen=new Set(),queue=[root];while(queue.length){const name=queue.pop();if(seen.has(name)||!byName.has(name))continue;seen.add(name);union.add(name);for(const call of byName.get(name).calls)if(byName.has(call))queue.push(call);for(const callback of byName.get(name).callbackFunctions)if(byName.has(callback))queue.push(callback);for(const callback of dispatchFor(byName.get(name)))queue.push(callback);for(const target of dynamicFor(byName.get(name)))queue.push(target);}closures.set(root,[...seen].sort());}
const rows=[...union].sort().map(name=>{const f=byName.get(name);return{name:f.name,params:f.params,returns:f.returns,startLine:f.startLine,endLine:f.endLine,calls:f.calls.filter(c=>byName.has(c)),callbackFunctions:f.callbackFunctions.filter(c=>byName.has(c)),triggerCallbacks:dispatchFor(f),executeFuncTargets:dynamicFor(f),source:f.source};});
const unresolvedRoots=roots.filter(name=>!byName.has(name));
const result={source:'data/_spike/war3map.deob.j',method:'transitive direct-call, static function-code callback, TriggerEvaluate/Execute callback, and statically assigned ExecuteFunc closure from repeatable quest groups and static quest initializers',rootCount:roots.length,unresolvedRoots,
 dynamicSystems:repeatable.dynamicSystems,roots:closures.size,reachableFunctionCount:rows.length,closures:Object.fromEntries(closures),functions:rows,triggerCallbackRegistrations:callbacksByTrigger.size,dynamicFunctionStringsResolvedByStaticAssignments:true,
 limitations:['ExecuteFunc targets are followed when a function name is assigned as a string to its argument variable in the source. Runtime-built strings and callback variables stored in arrays remain unresolved.']};
fs.writeFileSync(path.join(DIR,'quest-callgraphs-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({roots:result.rootCount,unresolvedRoots:unresolvedRoots.length,reachableFunctions:result.reachableFunctionCount}));
