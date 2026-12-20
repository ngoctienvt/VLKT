/** Aggregate every non-condition recipe requirement while retaining raw names and source slots. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const recipes=JSON.parse(fs.readFileSync(path.join(DIR,'shop-recipes-decoded.json'),'utf8'));
const normalize=s=>String(s).normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replace(/[^a-z0-9]/g,'');
const byName=new Map();
for(const recipe of recipes.recipes)for(const req of recipe.requirements){
 if(req.kind==='condition')continue;
 const name=req.name;
 const row=byName.get(name)??{name,normalizedName:normalize(name),descriptorType:req.descriptorType,
  resolution:req.itemResolution,occurrenceCount:0,recipeSlots:[],itemIds:[],candidateIds:[]};
 row.occurrenceCount++;
 row.recipeSlots.push({shopSlotId:recipe.shopSlotId,quantity:req.qty,source:req.source??`shop-recipes-decoded.json.recipes[shopSlotId=${recipe.shopSlotId}]`});
 const ids=[req.resolvedItemId,...(req.itemResolution?.candidateIds??[])].filter(Boolean).map(String);
 row.itemIds=[...new Set([...row.itemIds,...(req.kind==='item'?ids:[])])];
 row.candidateIds=[...new Set([...row.candidateIds,...ids])];
 byName.set(name,row);
}
const materials=[...byName.values()].sort((a,b)=>a.normalizedName.localeCompare(b.normalizedName)||a.name.localeCompare(b.name));
const result={source:'data/raw/sandbox-dump/shop-recipes-decoded.json',method:'aggregate every non-condition requirement by exact source name; no inferred item IDs',catalogsChecked:recipes.catalogsChecked,uniqueNames:materials.length,occurrences:materials.reduce((n,x)=>n+x.occurrenceCount,0),materials};
fs.writeFileSync(path.join(DIR,'crafting-materials-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({uniqueNames:result.uniqueNames,occurrences:result.occurrences,unresolved:materials.filter(x=>x.resolution?.status!=='resolved_exact_item').length}));
