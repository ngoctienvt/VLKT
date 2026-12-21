/** Decode the two 19-branch martial mastery ability tables initialized by mu9c. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT = path.join(ROOT, 'data/raw/sandbox-dump');
const jass = fs.readFileSync(path.join(ROOT, 'data/_spike/war3map.deob.j'), 'utf8');
const abilities = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/abilities.json'), 'utf8'));
const body = jass.match(/function mu9c\b[\s\S]*?endfunction/)?.[0];
if (!body) throw new Error('mu9c initializer not found');
const tables = {};
for (const m of body.matchAll(/set\s+(qO|qK)\[(\d+)\]\s*='(\w{4})'(?:\/\*([^*]*)\*\/)?/g)) {
  const [, table, ix, rawcode, label] = m;
  const sourceName = (label ?? '').replace(/^yeuquyet(?:caocap)?\d+_/, '');
  (tables[table] ??= []).push({ branchIndex: +ix, rawcode, sourceLabel: label ?? '', branchKey: sourceName,
    ability: abilities[rawcode] ?? null, sourceFunction: 'mu9c' });
}
for (const [name, rows] of Object.entries(tables)) rows.sort((a,b)=>a.branchIndex-b.branchIndex);
const result = { source: 'data/_spike/war3map.deob.j::mu9c + data/raw/abilities.json', classification: 'Mật tịch/yếu quyết môn phái; không phải kinh mạch',
  counts: Object.fromEntries(Object.entries(tables).map(([k,v])=>[k,v.length])), tables };
for (const [key, rows] of Object.entries(tables)) if (rows.length !== 19 || rows.some(x=>!x.ability)) throw new Error(`${key}: expected 19 mapped abilities, got ${rows.length}`);
fs.writeFileSync(path.join(OUT,'sect-mastery-abilities-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify(result.counts));
