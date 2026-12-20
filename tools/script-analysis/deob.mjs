// Spike 3: giải mã rawcode ($6E303553 -> 'n05S' /*Tên*/) trong war3map.j
// usage: node deob.mjs <mapdir> <out.j>
import fs from 'fs'; import path from 'path'; import {loadTips} from './tips.mjs';
const [,, mapDir=(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map', outFile=(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.deob.j'] = process.argv;
const strip = s => s.replace(/\|c[0-9a-fA-F]{8}/g,'').replace(/\|r/g,'').replace(/\|n/g,' ');
// ---- name table from [ID] sections of .txt (unit/ability/item strings)
const names = new Map();
function loadTxt(file){
  const p=path.join(mapDir,file); if(!fs.existsSync(p)) return;
  let id=null; for(const line of fs.readFileSync(p,'utf8').split(/\r?\n/)){
    const m=line.match(/^\[(\w{4})\]/); if(m){id=m[1];continue}
    if(id){const n=line.match(/^Name=(.*)/); if(n&&n[1].trim()&&!names.has(id)) names.set(id,strip(n[1]).trim());
      const t=line.match(/^Tip=(.*)/); if(t&&!names.has(id)) names.set(id,strip(t[1]).trim());}
  }
}
['Units/CampaignUnitStrings.txt','Units/CampaignAbilityStrings.txt','Units/ItemStrings.txt','Units/CommonAbilityStrings.txt'].forEach(loadTxt);
// ---- SLK name columns as fallback
function loadSlk(file){
  const p=path.join(mapDir,file); if(!fs.existsSync(p)) return;
  const rows=new Map(); let y=0, x=0;
  for(const line of fs.readFileSync(p,'latin1').split(/\r?\n/)){
    if(!line.startsWith('C;')) continue; let v=null;
    for(const part of line.split(';').slice(1)){ if(part[0]==='Y') y=+part.slice(1); else if(part[0]==='X') x=+part.slice(1); else if(part[0]==='K') v=part.slice(1).replace(/^"|"$/g,''); }
    if(v===null) continue; if(!rows.has(y)) rows.set(y,[]); rows.get(y)[x]=v;
  }
  const hdr=rows.get(1)||[]; const ci=hdr.findIndex(h=>/^(name|comments)$/i.test(h));
  for(const [r,arr] of rows){ if(r<2) continue; const id=arr[1]; if(id&&id.length===4&&!names.has(id)){ const nm=ci>0?arr[ci]:null; if(nm) names.set(id,strip(nm)); } }
}
['Units/UnitUI.slk','Units/UnitData.slk','Units/ItemData.slk','Units/AbilityData.slk','Units/DestructableData.slk','Doodads/Doodads.slk'].forEach(loadSlk);
console.error('names',names.size);
let src=fs.readFileSync(path.join(mapDir,'war3map.j'),'utf8');
let hit=0, miss=0;
src=src.replace(/\$([0-9A-F]{8})\b/g,(all,h)=>{
  const b=[0,2,4,6].map(i=>parseInt(h.substr(i,2),16));
  if(!b.every(c=>(c>=48&&c<=57)||(c>=65&&c<=90)||(c>=97&&c<=122))) return all;
  const id=String.fromCharCode(...b); const nm=names.get(id);
  nm?hit++:miss++;
  return `'${id}'`+(nm?`/*${nm.replace(/\*\//g,'')}*/`:'');
});
const tips=loadTips(path.join(mapDir,'Units/CampaignAbilityStrings.txt'));let th=0;
src=src.replace(/BlzGetAbilityExtendedTooltip\(\s*'(\w{4})\'(?:\/\*.*?\*\/)?\s*,\s*(\d+)\s*\)/g,(a,id,l)=>{const t=tips.get(id)?.[+l];if(t===undefined)return a;th++;return JSON.stringify(strip(t));});
console.error('tooltip strings inlined',th);
// ký tự tiếng Việt giấu trong hashtable: SaveStr(h,KEY,0,"c") / LoadStr(h,KEY,0)
const chars=new Map();
for(const m of src.matchAll(/SaveStr\((\w+),\s*(StringHash\("[^"]*"\)|-?\d+)\s*,\s*0,\s*"([^"]*)"\)/g))chars.set(m[1]+"|"+m[2],m[3]);
let ls=0;src=src.replace(/LoadStr\((\w+),\s*(StringHash\("[^"]*"\)|-?\d+)\s*,\s*0\)/g,(a,h,k)=>{const c=chars.get(h+"|"+k);if(c===undefined)return a;ls++;return JSON.stringify(c)});
console.error("LoadStr inlined",ls,"of",chars.size);
fs.writeFileSync(outFile,src,'utf8');
console.error('rawcodes named',hit,'unnamed',miss);
