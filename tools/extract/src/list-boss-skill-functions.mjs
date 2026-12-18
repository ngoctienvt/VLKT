/**
 * Kiểm kê kỹ năng boss của map gốc → data/raw/boss-skill-functions.json.
 * Nguồn: bốn hàm rẽ nhánh theo mã unit:
 * - z0X (Boss_Instant), z0K (Boss_Line), z0C (Boss_Point): hệ số FE = BaseDamage × OV × 0.051 × k.
 * - tUknf: đòn đánh của boss có ability 'OikO' CREEP_ATTACK_SKILL, mỗi lần vung đòn.
 * Mỗi hàm ghi: các unit dùng, dispatcher, hệ số k theo unit, và kỹ năng phái người chơi trùng handler (nếu có).
 * Hàm trùng handler phái thì port phái trước, boss dùng lại định nghĩa đó với sát thương ghi đè.
 * Chạy: node tools/extract/src/list-boss-skill-functions.mjs
 */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadJass } from './jass/jass-functions.mjs';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const RAW = path.join(ROOT, 'data/raw');
const jass = loadJass(path.join(RAW, 'war3map.readable.j'));
const src = JSON.parse(fs.readFileSync(path.join(RAW, 'skill-sources.json'), 'utf8'));
const catalog = JSON.parse(fs.readFileSync(path.join(RAW, 'mob-catalog.json'), 'utf8'));
const names = new Map((Array.isArray(catalog) ? catalog : Object.values(catalog)).map(m => [m.unitId, m.name]));

const owner = new Map();
for (const s of src.sects) for (const k of s.slots) for (const f of k.handler.fns)
  if (!owner.has(f)) owner.set(f, { prefix: s.prefix, slot: k.slot, name: k.name });

const SLOT = { z0X: 'instant', z0K: 'line', z0C: 'point', tUknf: 'attack' };
const fns = new Map();
for (const disp of Object.keys(SLOT)) {
  let units = [], k = null;
  for (const line of jass.functions.get(disp).body.split('\n')) {
    const u = [...line.matchAll(/lw=='(\w{4})'/g)].map(m => m[1]);
    if (u.length) { units = u; k = null; }
    const fe = line.match(/^set FE=fw\*OV\*nI0o8\*([\d.]+)/);
    if (fe) k = +fe[1];
    const c = line.match(/^call (\w+)\(lA,FE(.*)\)$/);
    if (!c) continue;
    const row = fns.get(c[1]) ?? { fn: c[1], params: jass.functions.get(c[1])?.params ?? '', startLine: jass.functions.get(c[1])?.startLine ?? 0,
      sectSkill: owner.get(c[1]) ?? null, uses: [] };
    for (const unitId of units) row.uses.push({ unitId, name: names.get(unitId) ?? '', slot: SLOT[disp], feCoef: k, args: c[2].replace(/^,/, '') });
    fns.set(c[1], row);
  }
}
const list = [...fns.values()].sort((a, b) => new Set(b.uses.map(u => u.unitId)).size - new Set(a.uses.map(u => u.unitId)).size);
const units = new Set(list.flatMap(r => r.uses.map(u => u.unitId)));
const out = { generatedFrom: 'war3map.readable.j z0X/z0K/z0C/tUknf', functions: list.length, units: units.size,
  sharedWithSectSkills: list.filter(r => r.sectSkill).length, list };
fs.writeFileSync(path.join(RAW, 'boss-skill-functions.json'), JSON.stringify(out, null, 1), 'utf8');
console.log(`boss-skill-functions.json: ${out.functions} hàm, ${out.units} unit, ${out.sharedWithSectSkills} hàm trùng kỹ năng phái`);
