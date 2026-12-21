/** Decode quest journal metadata arrays from the JASS initializer. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT=path.join(ROOT,'data/raw/sandbox-dump');
const src=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
const abilities=JSON.parse(fs.readFileSync(path.join(ROOT,'data/raw/abilities.json'),'utf8'));
const questPath=path.join(OUT,'quests-decoded.json');
const body=src.match(/function aK0uc\b[\s\S]*?endfunction/)?.[0];
if(!body) throw new Error('Quest journal initializer aK0uc not found');
function splitQuotedCsv(value=''){
 const out=[];let part='',quoted=false;
 for(let i=0;i<value.length;i++){const c=value[i];if(c==='"'){if(quoted&&value[i+1]==='"'){part+='"';i++;}else quoted=!quoted;}else if(c===','&&!quoted){out.push(part.trim());part='';}else part+=c;}
 out.push(part.trim());return out;
}
const arrays={};
for(const m of body.matchAll(/set\s+(lZ|EU|E4|Et)\[(\d+)\]\s*=\s*(.+)$/gm)){
 const [,name,index,rhs]=m; (arrays[name]??={})[index]=rhs.trim();
}
const ids=[...new Set(Object.values(arrays).flatMap(o=>Object.keys(o).map(Number)))].sort((a,b)=>a-b);
const quests=ids.map(id=>{
 const raw=(arrays.E4??{})[id]?.match(/'([A-Za-z0-9]{4})'/)?.[1]??null;
 const titleRaw=(arrays.EU??{})[id]??'';
 const updateTitleRaw=(arrays.Et??{})[id]??null;
 const updateText=updateTitleRaw?.match(/"([^"]*)"/)?.[1]??'';
 const title=titleRaw.match(/^"([^"]*)"$/)?.[1]??(updateText.replace(/^Cập nhật nhiệm vụ\s*/i,'')||titleRaw);
 const ability=raw?abilities[raw]??null:null;
 const stepTexts=ability?splitQuotedCsv(ability.rawUbertip||ability.ubertip||''):[];
 const displaySteps=ability?splitQuotedCsv(ability.tip||''):[];
 return {questId:id,title,titleExpression:titleRaw,stepCountExpression:(arrays.lZ??{})[id]??null,
   updateTitleExpression:updateTitleRaw,questAbilityRawcode:raw,
   questAbility:ability,
   steps:stepTexts.map((description,i)=>({step:i+1,title:displaySteps[i]??'',description})),
   stepsMatchDeclaredCount:arrays.lZ?.[id]?stepTexts.length===Number(arrays.lZ[id]):null,
   source:{function:'aK0uc',arrays:Object.fromEntries(['EU','lZ','E4','Et'].filter(k=>arrays[k]?.[id]).map(k=>[k,arrays[k][id]]))}};
});
const questCatalog=JSON.parse(fs.readFileSync(questPath,'utf8'));
const journalById=new Map(quests.map(q=>[q.questId,q]));
for(const quest of questCatalog){
 const journal=journalById.get(quest.questId);
 quest.journal=journal??null;
}
const missingCatalogIds=quests.filter(q=>!questCatalog.some(c=>c.questId===q.questId)).map(q=>q.questId);
if(missingCatalogIds.length) throw new Error(`Journal entries missing from quest catalog: ${missingCatalogIds.join(',')}`);
fs.writeFileSync(questPath,JSON.stringify(questCatalog,null,2)+'\n');
const result={source:'data/_spike/war3map.deob.j::aK0uc + data/raw/abilities.json',questJournalEntryCount:quests.length,
 entries:quests};
const mismatches=quests.filter(q=>q.stepsMatchDeclaredCount===false);
if(mismatches.length) throw new Error(`Quest step count mismatch: ${mismatches.map(q=>q.questId).join(',')}`);
fs.writeFileSync(path.join(OUT,'quest-journal-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({entries:quests.length,withQuestAbility:quests.filter(q=>q.questAbilityRawcode).length,withStepCount:quests.filter(q=>q.stepCountExpression).length}));
