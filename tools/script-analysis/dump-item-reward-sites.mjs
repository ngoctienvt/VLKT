/** Index every JASS inventory-item grant and its exact/raw item-table resolution. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const source=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8');
const lines=source.split(/\r?\n/);
const itemRows=JSON.parse(fs.readFileSync(path.join(DIR,'item-catalog-decoded.json'),'utf8'));
const itemById=new Map(itemRows.map(row=>[Number(row.itemId),row]));
const functions=[];let current=null;
for(let i=0;i<lines.length;i++){
 const head=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(head)current={name:head[1],startLine:i+1,lines:[]};
 if(!current)continue;current.lines.push(lines[i]);
 if(lines[i].trim()==='endfunction'){current.source=current.lines.join('\n');functions.push(current);current=null;}
}
function callArgs(text,start){let depth=1,quoted=false;for(let i=start+1;i<text.length;i++){const c=text[i];if(c==='"'&&text[i-1]!=='\\')quoted=!quoted;if(quoted)continue;if(c==='(')depth++;else if(c===')'&&--depth===0)return {args:text.slice(start+1,i),end:i};}return null;}
function splitArgs(text){const result=[];let start=0,depth=0,quoted=false;for(let i=0;i<text.length;i++){const c=text[i];if(c==='"'&&text[i-1]!=='\\')quoted=!quoted;if(quoted)continue;if(c==='(')depth++;else if(c===')')depth--;else if(c===','&&depth===0){result.push(text.slice(start,i).trim());start=i+1;}}result.push(text.slice(start).trim());return result;}
function literalInt(value){const s=value.trim();if(/^\$[0-9a-f]+$/i.test(s))return Number.parseInt(s.slice(1),16);if(/^\d+$/.test(s))return Number(s);return null;}
const grants=[];
const worldItemCreations=[];
for(const fn of functions){
 for(const [lineOffset,line] of fn.lines.entries()){
  for(const match of line.matchAll(/\bVpm\s*\(/g)){
   const parsed=callArgs(line,match.index+match[0].lastIndexOf('('));if(!parsed)continue;
   const args=splitArgs(parsed.args);if(args.length<3)continue;
   const itemExpression=args[1],quantityExpression=args[2];
   const exactId=literalInt(itemExpression);
   const range=itemExpression.match(/^GetRandomInt\((\$[0-9a-f]+|\d+),(\$[0-9a-f]+|\d+)\)$/i);
   const candidateIds=range?Array.from({length:Math.max(0,Math.min(256,literalInt(range[2])-literalInt(range[1])+1))},(_,i)=>literalInt(range[1])+i):exactId===null?[]:[exactId];
   const candidates=candidateIds.map(id=>itemById.get(id)).filter(Boolean).map(row=>({itemId:row.itemId,name:row.name,baseItemCode:row.baseItemCode}));
   const status=exactId!==null?(candidates.length===1?'resolved_exact_map_item':'literal_item_id_missing_from_catalog'):range?(candidates.length===candidateIds.length?'resolved_random_map_item_range':'random_range_partially_unresolved'):'dynamic_item_expression';
   grants.push({function:fn.name,line:fn.startLine+lineOffset,playerExpression:args[0],itemIdExpression:itemExpression,quantityExpression,
    itemResolution:{status,candidateIds,candidates},source:line.trim()});
  }
  for(const match of line.matchAll(/\bCreateItem\s*\(/g)){
   const parsed=callArgs(line,match.index+match[0].lastIndexOf('('));if(!parsed)continue;
   const args=splitArgs(parsed.args);
   worldItemCreations.push({function:fn.name,line:fn.startLine+lineOffset,itemCodeExpression:args[0]??'',xExpression:args[1]??'',yExpression:args[2]??'',source:line.trim()});
  }
 }
}
const result={source:'data/_spike/war3map.deob.j::Vpm + data/raw/sandbox-dump/item-catalog-decoded.json',method:'static literal and literal GetRandomInt range only; dynamic expressions are retained without evaluation',count:grants.length,
 statusCounts:Object.fromEntries([...new Set(grants.map(x=>x.itemResolution.status))].map(status=>[status,grants.filter(x=>x.itemResolution.status===status).length])),grants,
 worldItemCreationSource:{method:'all JASS CreateItem callsites retained; dynamic item-code expressions not guessed',count:worldItemCreations.length,sites:worldItemCreations}};
fs.writeFileSync(path.join(DIR,'drop-item-grants-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({count:result.count,statusCounts:result.statusCounts}));
