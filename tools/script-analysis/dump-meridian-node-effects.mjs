/** Dump exact per-node stat-effect branches from zq3 without evaluating runtime expressions. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const src=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
const lines=src.split(/\r?\n/);
let inFunction=false, functionLines=[], startLine=0;
for(let i=0;i<lines.length;i++){
  if(/^function zq3\b/.test(lines[i])){inFunction=true;startLine=i+1;}
  if(inFunction) functionLines.push(lines[i]);
  if(inFunction&&lines[i].trim()==='endfunction') break;
}
if(!functionLines.length) throw new Error('Could not locate zq3');
const branchStarts=[];
for(let i=0;i<functionLines.length;i++){
  const m=functionLines[i].match(/^(?:if|elseif) Fg==(\d+) then$/);
  if(m) branchStarts.push({nodeId:+m[1],lineIndex:i});
}
const system=JSON.parse(fs.readFileSync(path.join(DIR,'meridian-system-decoded.json'),'utf8'));
const branchById=new Map();
for(let i=0;i<branchStarts.length;i++){
  const b=branchStarts[i], end=branchStarts[i+1]?.lineIndex??functionLines.length-1;
  const body=functionLines.slice(b.lineIndex,end).join('\n');
  const rawcodeOps=[...body.matchAll(/'([A-Za-z0-9]{4})'(?:\/\*([^*]*)\*\/)?/g)].map(m=>({rawcode:m[1],label:(m[2]??'').trim()}));
  const calls=[...body.matchAll(/^\s*call\s+([A-Za-z_]\w*)\((.*)\)$/gm)].map(m=>({function:m[1],arguments:m[2]}));
  const sectConditions=[...body.matchAll(/B2\[lk\]==(\d+)/g)].map(m=>+m[1]);
  branchById.set(b.nodeId,{nodeId:b.nodeId,sourceLine:startLine+b.lineIndex,hasBranch:true,sectConditions:[...new Set(sectConditions)],rawcodeOps,calls,jass:body});
}
const nodes=[];
for(let nodeId=1;nodeId<=60;nodeId++){
  const meridianIndex=Math.floor((nodeId-1)/15)+1, slot=((nodeId-1)%15)+1;
  const branch=branchById.get(nodeId)??{nodeId,sourceLine:null,hasBranch:false,sectConditions:[],rawcodeOps:[],calls:[],jass:''};
  nodes.push({...branch,meridianIndex,slot,abilityRawcode:system.meridians[meridianIndex-1]?.rawcode??null,
    note:branch.hasBranch?'Exact JASS branch retained; dynamic player/stat expressions intentionally unevaluated.':'No zq3 effect branch for this node; JASS zqT/ability level update still applies.'});
}
const missingBranches=[...branchById.keys()].filter(id=>id<1||id>60);
if(missingBranches.length) throw new Error(`Unexpected zq3 node IDs: ${missingBranches.join(',')}`);
const result={source:'data/_spike/war3map.deob.j:function zq3',method:'case extraction by global node ID Fg; no dynamic formula evaluation',nodeCount:nodes.length,
  branchesFound:branchById.size,nodesWithDirectEffect:nodes.filter(n=>n.calls.length).length,nodesWithoutEffect:nodes.filter(n=>!n.hasBranch||!n.calls.length).map(n=>n.nodeId),
  runtimeVariables:['Fh','B2[lk]','cE[lk]'],nodes};
fs.writeFileSync(path.join(DIR,'meridian-node-effects-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({nodes:result.nodeCount,branches:result.branchesFound,effectBranches:result.nodesWithDirectEffect,withoutDirectEffect:result.nodesWithoutEffect.length}));
