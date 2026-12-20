/** Export jewel tooltip/effect tables and exact lookup formulas from JASS and ability strings. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''), DIR=path.join(ROOT,'data/raw/sandbox-dump');
const src=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
const txt=fs.readFileSync(path.join(ROOT,'data/_spike/map/Units/CampaignAbilityStrings.txt'),'utf8');
const abilities=JSON.parse(fs.readFileSync(path.join(ROOT,'data/raw/abilities.json'),'utf8'));
function splitCsv(s='') {const a=[];let v='',q=false;for(let i=0;i<s.length;i++){const c=s[i];if(c==='"'){if(q&&s[i+1]==='"'){v+='"';i++;}else q=!q;}else if(c===','&&!q){a.push(v.trim());v='';}else v+=c;}a.push(v.trim());return a;}
function abilityString(rawcode,key){const i=txt.indexOf(`[${rawcode}]`);if(i<0)return[];const j=txt.indexOf('\n[',i+6);const b=txt.slice(i,j<0?undefined:j);const v=b.match(new RegExp(`^${key}=(.*)$`,'m'))?.[1];return v===undefined?[]:splitCsv(v);}
function body(name){return src.match(new RegExp(`^function ${name}\\b[\\s\\S]*?^endfunction`,'m'))?.[0]??'';}
function sourceRecord(name,role){const source=body(name);const offset=src.indexOf(source);if(!source||offset<0)throw new Error(`Missing source function ${name}`);return {name,role,startLine:src.slice(0,offset).split(/\r?\n/).length,source};}
const arrayBody=body('cI3q');
const tierRawcodes=[...arrayBody.matchAll(/set OZ\[(\d+)\]='(\w{4})'/g)].map(m=>({tier:+m[1],rawcode:m[2]})).sort((a,b)=>a.tier-b.tier);
const vnl=body('VNL'), vbj=body('Vbj'), dispatcher=body('bKn99'), effectApplication=body('oYz1');
if(tierRawcodes.length!==4||!vnl||!vbj||!dispatcher||!effectApplication)throw new Error('Missing gem ability or lookup formula source');
const effectLines=effectApplication.split(/\r?\n/), tierHeaders=[];
for(let i=0;i<effectLines.length;i++){const m=effectLines[i].match(/^(?:if|elseif) lu==(\d+) then$/);if(m)tierHeaders.push({tier:+m[1],index:i});}
const effectTiers=tierHeaders.map((entry,index)=>{
 const end=tierHeaders[index+1]?.index??effectLines.length-1;
 const block=effectLines.slice(entry.index,end), cats=[];
 for(let i=0;i<block.length;i++){
  const m=block[i].match(/^(?:if|elseif) OG==(\d+)(?: or OG==(\d+))? then$/);
  if(!m)continue;
  const bodyLines=[];
  for(let j=i+1;j<block.length&&!/^elseif OG==|^endif$/.test(block[j]);j++)bodyLines.push(block[j]);
  const statements=bodyLines.filter(line=>/^call /.test(line));
  cats.push({condition:block[i].replace(/ then$/,''),equipmentCategoryIds:[+m[1],...(m[2]?[+m[2]]:[])],statements});
 }
 return {tier:entry.tier,equipmentCategoryCases:cats};
});
const equipmentCategoryIds={'1':[1],'2':[2,3],'3':[4,5],'4':[6]};
const tiers=tierRawcodes.map(({tier,rawcode})=>{
 const a=abilities[rawcode]; if(!a)throw new Error(`Missing ability object ${rawcode}`);
 const labels=splitCsv(a.tip), values=splitCsv(a.rawUbertip||a.ubertip), suffixes=abilityString(rawcode,'Untip');
 const activatedExtended=abilityString(rawcode,'Unubertip');
 const applicationCases=effectTiers.find(x=>x.tier===tier)?.equipmentCategoryCases??[];
 return {tier,abilityRawcode:rawcode,abilityName:a.name,abilityLevelCount:a.levels,
  equipmentCategories:Array.from({length:4},(_,i)=>({category:i+1,label:labels[i]??null,baseValue:values[i]??null,suffix:suffixes[i]??null,activatedExtendedTooltip:activatedExtended[i]??null,
   hasTooltipData:labels[i]!==undefined||values[i]!==undefined||suffixes[i]!==undefined,
   hasTooltipBaseValue:values[i]!==undefined&&values[i]!=='',
   jassEffectStatements:applicationCases.find(c=>c.equipmentCategoryIds.some(id=>equipmentCategoryIds[String(i+1)].includes(id)))?.statements??[]}))};
});
const missingTooltipValueRows=tiers.flatMap(t=>t.equipmentCategories.filter(r=>!r.hasTooltipBaseValue).map(r=>{
 const statement=r.jassEffectStatements.find(s=>/\*Fg\*mH|mH\*Fg\*/.test(s))??'';
 const coeff=statement.match(/(?:\*Fg\*mH|mH\*Fg\*)\s*(\.[0-9]+|\d+(?:\.\d+)?)/)?.[1]??statement.match(/(\.[0-9]+|\d+(?:\.\d+)?)\*Fg\*mH/)?.[1]??null;
 const numeric=coeff===null?null:Number(coeff);
 const isRatio=numeric!==null&&numeric>0&&numeric<1&&/%/.test(t.equipmentCategories.find(x=>x.category===r.category-1)?.suffix??'');
 return {tier:t.tier,equipmentCategory:r.category,label:r.label,jassEffectStatements:r.jassEffectStatements,
  recoveredBaseValue:isRatio?String(Math.round(numeric*100)):null,recoveredSuffix:isRatio?'%':null,
  resolution:isRatio?'recovered_from_exact_jass_ratio':'source_value_missing'};
}));
const result={source:'data/_spike/war3map.deob.j + data/raw/abilities.json + Units/CampaignAbilityStrings.txt',
 method:'Literal tooltip tables; runtime formula retained verbatim; no extrapolation for undefined ability levels',
 auxiliaryLabelAbility:{rawcode:'NnHR',tipEntries:abilityString('NnHR','Tip'),uberTipEntries:abilityString('NnHR','Ubertip')},
 tierCount:tiers.length,gemRanksPerTier:8,tiers,
 runtimeIdMapping:{sourceFunction:'VNL',tiers:[{tier:1,firstId:1,lastId:8},{tier:2,firstId:9,lastId:16},{tier:3,firstId:17,lastId:24},{tier:4,firstId:25,lastId:32}],rankExpression:'id - (tier - 1) * 8',source:vnl},
 effectFormula:{sourceFunction:'Vbj',rankAndEquipmentCategoryFormula:'BlzGetAbilityTooltip(OZ[tier],equipmentCategory-1) + I2S(S2I(BlzGetAbilityExtendedTooltip(OZ[tier],equipmentCategory-1))*gemRank) + BlzGetAbilityActivatedTooltip(OZ[tier],equipmentCategory-1)',equipmentCategoryMapping:{'1':'item category leading digit 1','2':'item category leading digit 2 or 3','3':'item category leading digit 4 or 5','4':'item category leading digit 6'},source:vbj,dispatcherSource:dispatcher},
 effectApplication:{sourceFunction:'oYz1',tierCases:effectTiers,equipmentCategoryIds,rankVariable:'Fg',externalScaleVariable:'mH',source:effectApplication},
 socketSystem:{slotCount:2,itemHashtable:'cX',itemFields:[{slot:1,field:'Ov'},{slot:2,field:'OM'}],
  operations:[sourceRecord('zoJ','render socket values and equipment stats into item tooltip'),sourceRecord('zNP','select equipment and display existing gems'),sourceRecord('zph','insert selected gem into first available slot and decrement gem inventory'),sourceRecord('nZsc','socket UI dispatcher; clear socket field on removal and invoke gem return'),sourceRecord('zfD','transfer both socket values to unsocketed target and clear source equipment'),sourceRecord('oYz1','apply socket gem stat effects to unit')],
  transferTargetMustBeUnsocketed:true,sourceEvidence:'zoJ reads Ov/OM; zph writes Ov/OM; nZsc clears Ov/OM and calls zpk; zfD moves both values and clears original.'},
 missingTooltipValueRows,
 unresolvedEffectRows:tiers.flatMap(t=>t.equipmentCategories.filter(r=>!r.jassEffectStatements.length).map(r=>({tier:t.tier,equipmentCategory:r.category,label:r.label}))) };
fs.writeFileSync(path.join(DIR,'gem-system-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({tiers:result.tierCount,gemRanksPerTier:result.gemRanksPerTier,equipmentCategories:tiers.reduce((n,t)=>n+t.equipmentCategories.filter(r=>r.hasTooltipData).length,0),jassEffectRows:tiers.reduce((n,t)=>n+t.equipmentCategories.filter(r=>r.jassEffectStatements.length).length,0),missingTooltipValueRows:result.missingTooltipValueRows.length,unresolvedEffectRows:result.unresolvedEffectRows.length}));
