/** Preserve the complete JASS source for dynamic Dã Tẩu, sect and guild quest handlers. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT=path.join(ROOT,'data/raw/sandbox-dump');
const lines=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8').split(/\r?\n/);
const functions=[];let f=null;
for(let i=0;i<lines.length;i++){
 const m=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(m)f={name:m[1],params:m[2],returns:m[3],startLine:i+1,lines:[]};
 if(!f)continue;f.lines.push(lines[i]);
 if(lines[i].trim()==='endfunction'){f.endLine=i+1;f.source=f.lines.join('\n');functions.push(f);f=null;}
}
const selectors={
 da_tau:/\b(SiW|S8U|S8U|S8U|Sil|S8U)\b|Dã Tẩu|nhiệm vụ Dã Tẩu|EU\[16\]/i,
 sect:/\b(S8h|S8U|SSl|SFH|SFL)\b|nhiệm vụ sư môn|EU\[17\]/i,
 guild:/Nhiệm Vụ Bang Hội|EU\[19\]|Sứ Giả Bang Hội|nhiệm vụ bang hội/i,
 quest_common:/zof\(|z7w\(EY|z7w\(Nu|z7w\(lY/,
};
const groups={};
for(const [key,re] of Object.entries(selectors))groups[key]=functions.filter(x=>re.test(x.source)).map(({name,params,returns,startLine,endLine,source})=>({name,params,returns,startLine,endLine,source}));
const result={source:'data/_spike/war3map.deob.j',dynamicSystems:['Dã Tẩu','Sư Môn','Bang Hội'],groups,
 notes:{da_tau:'Task text and target are generated per player/runtime; source uses SiW and counters such as S8U.',sect:'Task text and target are generated per player/runtime; source uses S8h and sect quest counters.',guild:'Journal entry reads per-player EY/hashtable state; no fixed quest ability table in the initializer.'}};
fs.writeFileSync(path.join(OUT,'repeatable-quest-systems-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify(Object.fromEntries(Object.entries(groups).map(([k,v])=>[k,v.length]))));
