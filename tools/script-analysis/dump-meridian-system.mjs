/** Extract the meridian system's literal tables and invariant formulas from JASS. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT = path.join(ROOT, 'data/raw/sandbox-dump');
const src = fs.readFileSync(path.join(ROOT, 'data/_spike/war3map.deob.j'), 'utf8');
const abilities = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/abilities.json'), 'utf8'));
const lines = src.split(/\r?\n/);
const bodies = new Map();
let f = null;
for (let i=0;i<lines.length;i++) {
  const h=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
  if(h) f={name:h[1],params:h[2],returns:h[3],startLine:i+1,lines:[]};
  if(!f) continue;
  f.lines.push(lines[i]);
  if(lines[i].trim()==='endfunction'){f.endLine=i+1;f.source=f.lines.join('\n');bodies.set(f.name,f);f=null;}
}
const meridians=[];
for(const m of src.matchAll(/set\s+DZf\[(\d+)\]\s*='(\w{4})'(?:\/\*([^*]*)\*\/)?/g)) meridians.push({index:+m[1],rawcode:m[2],label:(m[3]??'').trim()});
const realms=[];
const initBody=[...bodies.values()].find(x=>/set\s+DZM\[1\]=/.test(x.source))?.source??'';
for(const m of initBody.matchAll(/set\s+DZW\[(\d+)\]=([^\n]+)/g)) realms.push({index:+m[1],nameExpression:m[2]});
const thresholdBody=initBody;
const thresholds=[...thresholdBody.matchAll(/set\s+DZM\[(\d+)\]=([^\n]+)/g)].map(m=>({realm:+m[1],rawValue:m[2],value:m[2].startsWith('$')?parseInt(m[2].slice(1),16):+m[2]}));
function splitQuotedCsv(value='') {
 const out=[]; let part='', quoted=false;
 for(let i=0;i<value.length;i++) { const c=value[i]; if(c==='"') { if(quoted&&value[i+1]==='"'){part+='"';i++;} else quoted=!quoted; } else if(c===','&&!quoted){out.push(part.trim());part='';} else part+=c; }
 out.push(part.trim()); return out;
}
const abilityLevels=meridians.map(m=>{
 const a=abilities[m.rawcode]; if(!a) throw new Error(`No ability object ${m.rawcode}`);
 const names=splitQuotedCsv(a.tip), effects=splitQuotedCsv(a.ubertip), rawEffects=splitQuotedCsv(a.rawUbertip);
 if(names.length!==15) throw new Error(`${m.rawcode} expected 15 level labels, got ${names.length}`);
 return {meridianIndex:m.index,rawcode:m.rawcode,name:a.name,levels:names.map((name,i)=>({level:i+1,name,descriptionTemplate:effects[i]??'',rawDescriptionTemplate:rawEffects[i]??''}))};
});
const reqTip=splitQuotedCsv(abilities.R5vX.tip);
if(reqTip.length!==60) throw new Error(`R5vX expected 60 prerequisite rows, got ${reqTip.length}`);
const prerequisites=reqTip.map((packed,i)=>{
 const meridianIndex=Math.floor(i/15)+1, slot=(i%15)+1;
 const requires=[Number(packed.slice(0,2)),Number(packed.slice(2,4))].filter(Boolean).map(requiredSlot=>({meridianIndex,slot:requiredSlot}));
 if(requires.some(x=>x.slot>=slot)) throw new Error(`Invalid/non-previous prerequisite ${packed} for meridian ${meridianIndex} slot ${slot}`);
 return {meridianIndex,slot,encoded:packed,requires,sourceAbility:'R5vX',sourceLevel:i+1};
});
const literalConstant=name=>{
 const m=src.match(new RegExp(`^constant\\s+integer\\s+${name}\\s*=\\s*(.+)$`,'m'));
 return m?.[1]?.trim()??null;
};
const tableFunctions=['zqI','zqk','zqY','uBg9a','zqZ','zq3','huleh','cLzb9','htyh'];
const result={source:'data/_spike/war3map.deob.j + data/raw/abilities.json',meridianCount:meridians.length,meridians,abilityLevels,prerequisites,
 realmCount:realms.length,realms,qiThresholds:thresholds,qiThresholdMultiplier:'FZ (runtime variable)',
 pointCapExpression:literalConstant('C9'),pointCap:201,slotsPerMeridian:15,totalMeridianSlots:60,
 storage:{packedStateHashtable:'nb',packedStateKeys:['$86','$87','$88'],decodedAttributeArray:'w2',packedAttributeCount:24,decodeExpression:'S2I(SubString(I2S(LoadInteger(la,z7w(nb,lk),packedKey)),digitIndex,digitIndex+1))-1'},
 formulaSummary:{totalPoints:'CF[player]*8 + 3*sum(w2[player][1..24])',pointsMustEqual:'DZC[player]-FY',addPointGuard:'(DZA[player]-FD) <= (DZC[player]-FY)',pointAddCap:'min(requested, 201-(DZC[player]-FY))'},
 functions:tableFunctions.map(name=>{const x=bodies.get(name);return x?{name,params:x.params,returns:x.returns,startLine:x.startLine,endLine:x.endLine,source:x.source}:null}).filter(Boolean)};
fs.writeFileSync(path.join(OUT,'meridian-system-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({meridians:result.meridianCount,realms:result.realmCount,thresholds:thresholds.length,slotsPerMeridian:result.slotsPerMeridian,functions:result.functions.length}));
