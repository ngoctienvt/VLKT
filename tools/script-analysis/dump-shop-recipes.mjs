/** Export map shop recipes and resolve names only against source-derived item definitions. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const read=(name,base=DIR)=>JSON.parse(fs.readFileSync(path.join(base,name),'utf8'));
const catalog=read('npc-catalog-decoded.json');
const shopItems=read('npc-shop-items-decoded.json');
const mapItems=read('item-catalog-decoded.json');
const mapObjectItems=Object.values(read('items.json',path.join(ROOT,'data/raw')));
const sects=read('skill-sources.json',path.join(ROOT,'data/raw')).sects;
const normalize=s=>String(s).replace(/\|c[0-9a-f]{8}|\|r|\|n/gi,'').normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replace(/[^a-z0-9]/g,'');
const sectNames=new Set(sects.map(s=>normalize(s.displayName)));
const isCondition=s=>/^(cấp độ|chuyển sinh|đã nhận|tiêu hao|điểm danh vọng|vật phẩm:|yêu cầu|thu thập đủ|đã hoàn thành|hoặc tiêu diệt|đổi\s|nhân vật đạt|hoàn thành|lực chiến đạt|giới hạn\s|vip có thể|yếu quyết kỹ năng|vũ khí\s|trang sức\s|cống hiến\s)/i.test(s.trim())||sectNames.has(normalize(s));

const catalogs=[
 ['item-catalog-decoded.json',mapItems,'map_item_catalog_id'],
 ['data/raw/items.json',mapObjectItems,'warcraft_map_object_rawcode'],
];
const itemByName=new Map();
for(const [source,items,idType] of catalogs)for(const item of items){
 const name=item.name??'';const key=normalize(name);if(!key)continue;
 const rows=itemByName.get(key)??[];
 rows.push({id:item.id??item.itemId??'',name,source,idType});itemByName.set(key,rows);
}
const inferredShopByName=new Map();
for(const item of shopItems){
 const key=normalize(item.name);if(!key)continue;
 const rows=inferredShopByName.get(key)??[];
 rows.push({itemId:item.id,sourceShopSlotId:item.sourceShopSlotId??Number(String(item.id).match(/^orig_(\d+)_/)?.[1]??0),sourceKind:item.sourceKind??'inferred_shop_slot_id'});
 inferredShopByName.set(key,rows);
}

const recipes=Object.values(catalog.shopSlots).filter(x=>x.actionKind==='craft_upgrade').map(slot=>({
 shopSlotId:slot.id,title:slot.title,targetId:slot.targetId,outputItemId:slot.outputItemId,
 outputItemIdType:slot.outputItemIdType??(String(slot.outputItemId).startsWith('orig_')?'inferred_shop_slot_id':'unknown'),
 rarity:slot.rarity,priceGold:slot.priceGold,priceSilver:slot.priceSilver,pointType:slot.pointType,pointCost:slot.pointCost,
 reqLevel:slot.reqLevel,reqChuyenSinh:slot.reqChuyenSinh,reqEquipmentName:slot.reqEquipmentName,reqMaterials:slot.reqMaterials,
 requirements:slot.reqMaterials.map(material=>{
  const name=material.name,key=normalize(name),condition=isCondition(name);
  const definitions=itemByName.get(key)??[];
  const unique=[...new Map(definitions.filter(x=>x.id!=='').map(x=>[`${x.source}:${x.id}`,x])).values()];
  const inferredShopLabels=inferredShopByName.get(key)??[];
  const related=condition?[]:mapItems.filter(item=>{const candidate=normalize(item.name);return candidate!==key&&(candidate.startsWith(key)||key.startsWith(candidate));}).map(item=>({itemId:item.itemId,name:item.name}));
  const descriptorType=/[\/]|\s(?:và|hoặc)\s/i.test(name)?'composite_alternative':/tương ứng|cấp\s*\d|cấp độ/i.test(name)?'level_scaled':'material_name';
  const itemResolution=condition?{status:'not_an_item_requirement'}:unique.length===1?{status:'resolved_exact_item',itemId:unique[0].id,idType:unique[0].idType,source:unique[0].source}:unique.length>1?{status:'ambiguous_exact_matches',candidateIds:unique.map(x=>x.id),sources:unique.map(x=>x.source)}:related.length?{status:'ambiguous_name_variants',candidateIds:related.map(x=>x.itemId),matchMethod:'normalized_name_substring'}:{status:'no_exact_item_definition',catalogsChecked:catalogs.map(([source])=>source)};
  return {...material,kind:condition?'condition':unique.length===1?'item':'unresolved_item',resolvedItemId:unique.length===1?unique[0].id:'',descriptorType,itemResolution,
   resolvedCandidates:unique.length>1?unique:undefined,relatedItemCandidates:!unique.length&&related.length?related:undefined,
   inferredShopLabelCandidates:!condition&&inferredShopLabels.length?inferredShopLabels:undefined};
 }),
 setBonusLines:slot.setBonusLines,tooltipBbcode:slot.tooltipBbcode,
 source:`npc-catalog-decoded.json.shopSlots.${slot.id}`
})).sort((a,b)=>a.shopSlotId-b.shopSlotId);
const unresolvedMaterials=recipes.flatMap(recipe=>recipe.requirements.filter(x=>x.kind==='unresolved_item').map(material=>({shopSlotId:recipe.shopSlotId,material:material.name,qty:material.qty,descriptorType:material.descriptorType,itemResolution:material.itemResolution})));
const result={source:'map-derived npc catalog, item catalog and Warcraft map object definitions; game/Content excluded',catalogsChecked:catalogs.map(([source])=>source),count:recipes.length,
 requirementCounts:{items:recipes.flatMap(x=>x.requirements).filter(x=>x.kind==='item').length,conditions:recipes.flatMap(x=>x.requirements).filter(x=>x.kind==='condition').length,unresolvedItemNames:unresolvedMaterials.length},
 unresolvedUniqueNames:new Set(unresolvedMaterials.map(x=>x.material)).size,unresolvedMaterials,recipes};
fs.writeFileSync(path.join(DIR,'shop-recipes-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({recipes:result.count,requirements:result.requirementCounts,unresolvedUniqueNames:result.unresolvedUniqueNames}));
