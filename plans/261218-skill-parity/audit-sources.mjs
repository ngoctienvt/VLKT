import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {AssetResolver} from '../../tools/extract/src/archive.mjs';
const read=p=>fs.readFileSync(new URL('../../'+p,import.meta.url),'utf8');
const json=p=>JSON.parse(read(p));
const save=(name,data)=>fs.writeFileSync(new URL(name,import.meta.url),JSON.stringify(data,null,2)+'\n');
const digest=b=>createHash('sha256').update(b).digest('hex');
const dump=json('data/raw/sandbox-dump/boss-skill-assignments.json');
const raw=json('data/raw/boss-skill-functions.json').list.flatMap(f=>f.uses.map(u=>({...u,fn:f.fn})));
const key=x=>x.unitId+'.'+x.slot;
const signature=x=>JSON.stringify([key(x),x.fn,x.feCoef,x.args]);
const remaining=new Map();
for(const x of raw)remaining.set(signature(x),(remaining.get(signature(x))??0)+1);
const archiveNames=['VLKT v2.396.w3x','VLKT v2.396_decoded.w3x'];
const scripts=['data/raw/war3map.readable.j','VLKT v2.396_decoded.j'].map(read);
const handlers=scripts.map(text=>new Map([...text.matchAll(/^function (\w+) takes[\s\S]*?^endfunction/gm)].map(m=>[m[1],m[0].replaceAll('\r','')])));
const kits=json('game/Content/mob-skills.json');
const generated=new Map(),overrides=new Map();
for(const kit of kits){
  if(!/^[a-zA-Z0-9]{4}$/.test(kit.unitId))throw Error(kit.unitId);
  const source=json(`tools/extract/data/mob-skill-overrides/${kit.unitId}.json`);
  if(source.unitId!==kit.unitId)throw Error('case mismatch: '+kit.unitId);
  for(const slot of ['attack','line','point','instant'])if(kit[slot]){
    const id=kit.unitId+'.'+slot;
    if(generated.has(id))throw Error('duplicate '+id);
    generated.set(id,kit[slot]);overrides.set(id,source.abilities[slot]);
  }
}
const normalize=s=>s.replace(/"(?:\\.|[^"\\])*"|'[^']*'|\$[\da-f]+/gi,t=>t.startsWith('$')?String(parseInt(t.slice(1),16)):t);
// Only remove identifier annotations immediately following a rawcode outside strings.
const withoutLabels=s=>s.replace(/"(?:\\.|[^"\\])*"|'....'\/\*\w+\*\//g,t=>t.startsWith("'")?t.slice(0,6):t);
const assignments=dump.assignments.map(x=>{
  const id=key(x),sig=signature(x),spec=overrides.get(id),issues=[];
  if(!remaining.get(sig))issues.push('not-in-raw');else remaining.set(sig,remaining.get(sig)-1);
  if(!generated.has(id))issues.push('missing');
  else if(!spec?.fn)issues.push('inline-review');
  else {if(spec.fn!==x.fn)issues.push('handler');if(spec.feCoef!==x.feCoef)issues.push('coefficient');}
  const [r,d]=handlers.map(h=>h.get(x.fn));
  const stripColor=s=>normalize(s).replace(/\|c[0-9a-f]{8}|\|r/gi,'');
  const comparison=!r||!d?'unresolved':r===d?'same':normalize(r)===normalize(d)?'hex-only':stripColor(r)===stripColor(d)?'color-and-number-format':withoutLabels(stripColor(r))===withoutLabels(stripColor(d))?'rawcode-label-and-format':'review';
  return {id,fn:x.fn,args:x.args,fe:x.feCoef,comparison,override:spec?.fn,overrideFe:spec?.feCoef,issues};
});
const slots=new Set(assignments.map(x=>x.id));
const extra=[...generated.keys()].filter(k=>!slots.has(k));
const counts={};for(const x of assignments)for(const issue of x.issues)counts[issue]=(counts[issue]??0)+1;
const comparisons=Object.fromEntries(Object.entries(Object.groupBy(assignments,x=>x.comparison)).map(([k,v])=>[k,new Set(v.map(x=>x.fn)).size]));
const repeated=Object.entries(Object.groupBy(assignments,x=>x.id)).filter(([,g])=>g.length>1);
const bySlot=Object.fromEntries(Object.entries(Object.groupBy(dump.assignments,x=>x.slot)).map(([slot,rows])=>{
  const ids=[...new Set(rows.map(key))];
  return [slot,{rows:rows.length,slots:ids.length,generated:ids.filter(id=>generated.has(id)).length,missing:ids.filter(id=>!generated.has(id)).length}];
}));
const summary={bySlot,repeatedSlots:repeated.length,additionalCalls:assignments.length-slots.size,rows:assignments.length,slots:slots.size,generated:generated.size-extra.length,extra:extra.length,counts,comparisons};
const rawOnly=[...remaining].filter(([,n])=>n>0);
const csv=rows=>rows.map(row=>row.map(v=>'"'+String(v??'').replaceAll('"','""')+'"').join(',')).join('\n')+'\n';
const baseline=dump.assignments.map((x,i)=>[x.unitId,x.name,x.slot,x.dispatcherFunction,x.fn,x.feCoef,x.args,assignments[i].comparison,generated.get(key(x))?.id]);
fs.writeFileSync(new URL('boss-baseline.csv',import.meta.url),csv([['unitId','name','slot','dispatcher','fn','feCoef','args','jassText','generatedSkillId'],...baseline]));
save('assignment-audit.json',{summary,extra,rawOnly,assignments});console.log(summary,'rawOnly',rawOnly.length);
const models=new Map();
function collect(v,id){
  if(v && typeof v==='object'){for(const child of Object.values(v))collect(child,id);return;}
  if(typeof v!=='string'||!/^([^:\r\n"<>|]+)\.md[lx]$/i.test(v))return;
  const name=v.replaceAll('/','\\').replace(/\.mdl$/i,'.mdx').toLowerCase();
  if(!models.has(name))models.set(name,new Set());models.get(name).add(id);
}
for(const skill of [...json('game/Content/skills.json'),...generated.values()])collect(skill.vfx,skill.id);
const files=[...models].map(([name,ids])=>({name,ids:[...ids],archives:[]}));
const candidates=new Map();
for(const text of scripts)for(const [,literal] of text.matchAll(/"([^"\r\n]+\.md[lx])"/gi)){
  const path=literal.replaceAll('\\\\','\\').replace(/\.mdl$/i,'.mdx');
  if(!/^[\w .\\-]+$/.test(path)||path.includes('..'))continue;
  const name=path.split('\\').at(-1).toLowerCase();
  if(!candidates.has(name))candidates.set(name,new Set());
  candidates.get(name).add(path);
}
for(const name of ['war3map.w3a','war3map.w3u','war3map.w3i','war3map.w3e','war3map.j'])files.push({name,archives:[]});
for(const w3xFile of archiveNames){
  const a=new AssetResolver({w3xFile,rootDir:fs.realpathSync(new URL('../../',import.meta.url)),cascDir:''});
  try{await a.open();for(const file of files){
    const paths=file.ids&&!file.name.includes('\\')?['war3mapImported\\'+file.name,file.name]:[file.name];
    paths.push(...(candidates.get(file.name)??[]));
    let hit=null;for(const path of paths){const buf=a.readFromMpq(path);if(buf){hit={path,sha256:digest(buf)};break;}}
    file.archives.push(hit);
    if(!hit&&file.ids&&!file.pack)for(const path of paths){const buf=a.readFromDataPack(path);if(buf){file.pack=digest(buf);break;}}
  }}finally{a.close();}
}
for(const f of files){const [a,b]=f.archives;f.status=a&&b?(a.sha256===b.sha256?'identical':'different'):a?'original-only':b?'decoded-only':f.pack?'pack-only':'unresolved';}
save('model-audit.json',{archiveNames,files});console.log('models',models.size,Object.fromEntries(Object.entries(Object.groupBy(files.filter(f=>f.ids),f=>f.status)).map(([k,v])=>[k,v.length])));
