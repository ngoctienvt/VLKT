/** Merge the full raw unit catalog and decoded JASS combat stats without altering game content. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const RAW=path.join(ROOT,'data/raw');
const OUT=path.join(RAW,'sandbox-dump');
const catalog=JSON.parse(fs.readFileSync(path.join(RAW,'mob-catalog.json'),'utf8'));
const stats=JSON.parse(fs.readFileSync(path.join(OUT,'boss-mob-stats.json'),'utf8'));
const spawns=JSON.parse(fs.readFileSync(path.join(RAW,'world-spawns.json'),'utf8'));
const statsByCode=new Map(stats.map(x=>[x.code,x]));
const spawnCount=new Map();
for(const group of ['worldCreeps','worldBosses']) for(const row of spawns[group]??[]) if(row.unitId) spawnCount.set(row.unitId,(spawnCount.get(row.unitId)??0)+1);
const units=Object.values(catalog).map(unit=>({
 ...unit,
 ...(statsByCode.has(unit.unitId)?{jassCombatStats:statsByCode.get(unit.unitId)}:{}),
 worldSpawnCount:spawnCount.get(unit.unitId)??0,
})).sort((a,b)=>a.unitId.localeCompare(b.unitId));
const missingStats=stats.filter(x=>!catalog[x.code]).map(x=>x.code);
const mismatches=stats.filter(x=>catalog[x.code]&&(catalog[x.code].maxHp!==x.maxHp||catalog[x.code].attack!==x.baseDamage)).map(x=>x.code);
if(missingStats.length||mismatches.length) throw new Error(`Catalog mismatch missing=${missingStats.length} stats=${mismatches.length}`);
const result={source:['data/raw/mob-catalog.json','data/raw/sandbox-dump/boss-mob-stats.json','data/raw/world-spawns.json'],counts:{units:units.length,jassStatUnits:stats.length,spawnedUnitTypes:spawnCount.size,missingStats:missingStats.length,mismatches:mismatches.length},units};
fs.writeFileSync(path.join(OUT,'mob-catalog-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify(result.counts));
