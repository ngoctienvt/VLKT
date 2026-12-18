/** Index observable mechanics and source literals for all boss skill functions. */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../../..');
const OUT=path.join(ROOT,'data/raw/sandbox-dump');
const input=JSON.parse(fs.readFileSync(path.join(OUT,'boss-skill-functions-source.json'),'utf8'));
const knownNatives=new Set(['GetUnitX','GetUnitY','GetUnitFacing','GetUnitState','GetUnitTypeId','GetUnitAbilityLevel','GetPlayerId','GetRandomReal','GetRandomInt','GroupEnumUnitsInRange','GroupEnumUnitsInRangeOfLoc','IsUnitEnemy','IsUnitType','CreateGroup','DestroyGroup','FirstOfGroup','GroupRemoveUnit','GroupAddUnit','AddSpecialEffect','AddSpecialEffectTarget','DestroyEffect','BlzSetSpecialEffectScale','BlzSetSpecialEffectYaw','BlzSetSpecialEffectZ','BlzSetSpecialEffectPosition','CreateUnit','UnitAddAbility','UnitRemoveAbility','SetUnitAnimation','SetUnitTimeScale','TimerStart','CreateTimer','PauseUnit','IssuePointOrder','IssueTargetOrder','SetUnitX','SetUnitY']);
function splitArgs(text){const out=[];let part='',depth=0,quote=false;for(let i=0;i<text.length;i++){const c=text[i];if(c==='"'&&text[i-1]!=='\\')quote=!quote;if(!quote){if(c==='(')depth++;else if(c===')')depth--;else if(c===','&&depth===0){out.push(part.trim());part='';continue;}}part+=c;}if(part.trim())out.push(part.trim());return out;}
const rows=input.functions.map(f=>{
 const source=f.source??'';
 const calls=[...new Set([...source.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(m=>m[1]))];
 const quoted=[...source.matchAll(/"((?:\\.|[^"\\])*)"/g)].map(m=>m[1]);
 const rawcodes=[...new Set([...source.matchAll(/'([A-Za-z0-9]{4})'/g)].map(m=>m[1]))];
 const models=[...new Set(quoted.filter(s=>/\.(?:mdl|mdx|blp|tga)$/i.test(s)))];
 const timers=source.split('\n').filter(line=>/TimerStart|V5a\(/.test(line)).map(line=>line.trim());
 const ranges=source.split('\n').filter(line=>/GroupEnumUnitsInRange|CreateGroup\(/.test(line)).map(line=>line.trim());
 const damageEvents=source.split('\n').flatMap(line=>{const m=line.match(/call\s+VrK\((.*)\)\s*$/);return m?[{helper:'VrK',args:splitArgs(m[1]),sourceLine:line.trim()}]:[];});
 const projectileEvents=source.split('\n').flatMap(line=>{const m=line.match(/call\s+z2L\((.*)\)\s*$/);return m?[{helper:'z2L',args:splitArgs(m[1]),sourceLine:line.trim()}]:[];});
 return {fn:f.fn,params:f.params,sourceLine:f.startLine,usedBy:f.uses.map(u=>({unitId:u.unitId,name:u.name,slot:u.slot,feCoef:u.feCoef,args:u.args})),
   jassCalls:calls,engineCalls:calls.filter(c=>knownNatives.has(c)),helperCalls:calls.filter(c=>!knownNatives.has(c)&&c!==f.fn),rawcodes,modelPaths:models,
   mechanics:{usesAreaEnumeration:/GroupEnumUnitsInRange/.test(source),usesProjectileHelper:/\bz2L\(/.test(source),addsAbility:/UnitAddAbility/.test(source),usesTimer:/TimerStart|V5a\(/.test(source),playsAnimation:/SetUnitAnimation/.test(source)},damageEvents,projectileEvents,timerExpressions:timers,areaExpressions:ranges};
});
const byFn=Object.fromEntries(rows.map(x=>[x.fn,x]));
const summary={functions:rows.length,uses:rows.reduce((n,x)=>n+x.usedBy.length,0),withSource:input.dumpCounts.functionsWithSource,
 areaEnumeration:rows.filter(x=>x.mechanics.usesAreaEnumeration).length,projectileHelper:rows.filter(x=>x.mechanics.usesProjectileHelper).length,
 abilityChanges:rows.filter(x=>x.mechanics.addsAbility).length,timers:rows.filter(x=>x.mechanics.usesTimer).length,animation:rows.filter(x=>x.mechanics.playsAnimation).length,
 directDamageCalls:rows.reduce((n,x)=>n+x.damageEvents.length,0),directProjectileCalls:rows.reduce((n,x)=>n+x.projectileEvents.length,0)};
const result={source:'boss-skill-functions-source.json',summary,functions:byFn};
fs.writeFileSync(path.join(OUT,'boss-skill-function-facts.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify(summary));
