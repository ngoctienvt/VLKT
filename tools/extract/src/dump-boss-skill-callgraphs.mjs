/** Preserve transitive user-function source closures for every dispatched mob skill. */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../../..');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const sourcePath=path.join(ROOT,'data/_spike/war3map.deob.j');
const source=fs.readFileSync(sourcePath,'utf8'), lines=source.split(/\r?\n/);
const functions=[]; let current=null;
for(let i=0;i<lines.length;i++){
 const header=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(header)current={name:header[1],params:header[2],returns:header[3],startLine:i+1,body:[]};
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
const functionStringTargets=new Map();
for(const m of source.matchAll(/\bset\s+(\w+)\s*=\s*"([A-Za-z_]\w*)"/g))if(byName.has(m[2]))functionStringTargets.set(m[1],[...(functionStringTargets.get(m[1])??[]),m[2]]);
const dynamicFor=f=>[...new Set([...f.source.matchAll(/\bExecuteFunc\((?:"([A-Za-z_]\w*)"|(\w+))\)/g)].flatMap(m=>m[1]?[m[1]]:functionStringTargets.get(m[2])??[]))];
const callbacksByTrigger=new Map();
for(const m of source.matchAll(/call\s+TriggerAddCondition\((\w+)\s*,\s*(?:Condition|Filter)\(function\s+(\w+)\)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
for(const m of source.matchAll(/call\s+TriggerAddAction\((\w+)\s*,\s*function\s+(\w+)\)/g))callbacksByTrigger.set(m[1],[...(callbacksByTrigger.get(m[1])??[]),m[2]]);
const dispatchFor=f=>[...new Set([...f.source.matchAll(/\bTrigger(?:Evaluate|Execute)\((\w+)\)/g)].flatMap(m=>callbacksByTrigger.get(m[1])??[]))].filter(name=>byName.has(name));
const skills=JSON.parse(fs.readFileSync(path.join(DIR,'boss-skill-functions-source.json'),'utf8')).functions;
const closures=new Map(), union=new Set();
for(const skill of skills){
 const seen=new Set(),queue=[skill.fn];
 while(queue.length){const name=queue.pop();if(seen.has(name)||!byName.has(name))continue;seen.add(name);union.add(name);for(const call of byName.get(name).calls)if(byName.has(call))queue.push(call);for(const callback of byName.get(name).callbackFunctions)if(byName.has(callback))queue.push(callback);for(const callback of dispatchFor(byName.get(name)))queue.push(callback);for(const target of dynamicFor(byName.get(name)))queue.push(target);}
 closures.set(skill.fn,[...seen].sort());
}
const rows=[...union].sort().map(name=>{const f=byName.get(name);return {name:f.name,params:f.params,returns:f.returns,startLine:f.startLine,endLine:f.endLine,calls:f.calls.filter(c=>byName.has(c)),callbackFunctions:f.callbackFunctions.filter(c=>byName.has(c)),triggerCallbacks:dispatchFor(f),executeFuncTargets:dynamicFor(f),source:f.source};});
const result={source:'data/_spike/war3map.deob.j',method:'transitive direct-call, static function-code callback, TriggerEvaluate/Execute callback, and statically assigned ExecuteFunc closure; exact function bodies retained once and referenced by skill roots',
 skillFunctionCount:skills.length,reachableFunctionCount:rows.length,closures:Object.fromEntries(closures),functions:rows,
 triggerCallbackRegistrations:callbacksByTrigger.size,dynamicFunctionStringsResolvedByStaticAssignments:true,
 limitations:['ExecuteFunc targets are followed when a function name is assigned as a string to its argument variable in the source. Runtime-built strings and callback variables stored in arrays remain unresolved.']};
fs.writeFileSync(path.join(DIR,'boss-skill-callgraphs-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({skillRoots:result.skillFunctionCount,reachableFunctions:result.reachableFunctionCount,largestClosure:Math.max(...[...closures.values()].map(x=>x.length))}));
