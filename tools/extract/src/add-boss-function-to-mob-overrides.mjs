// Gắn một hàm boss đã định nghĩa trong mob-skill-functions/<lower>-<hex>.json vào file override của mọi unit dùng nó
// (theo data/raw/boss-skill-functions.json). Mỗi unit chỉ ghi { fn, feCoef, feSource }; ô đã có cùng hàm (hoặc viết tay) thì giữ,
// ô đã có hàm khác thì báo lỗi.
// Dùng: node tools/extract/src/add-boss-function-to-mob-overrides.mjs <fn> [<fn> ...]
import fs from 'node:fs';
import { saveDefinition } from './save-definition.mjs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const DIR = path.join(ROOT, 'tools/extract/data/mob-skill-overrides');
import { loadMobSkillFunctions } from './mob-skill-functions-loader.mjs';
const FNS = loadMobSkillFunctions();
const INV = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/boss-skill-functions.json'), 'utf8'));
const CALLER = { instant: 'z0X', line: 'z0K', point: 'z0C', attack: 'tUknf' };
const OV = { instant: 'OV', line: 'OV', point: 'OV', attack: 'OV(=1)' };

const names = process.argv.slice(2);
if (!names.length) { console.error('Cần tên hàm, ví dụ: zHW'); process.exit(1); }
for (const name of names) {
  if (!FNS[name]) throw new Error(`Chưa có ${name} trong mob-skill-functions/`);
  // Nhánh không gọi hàm riêng (ví dụ tUknf gọi thẳng zq8) tự khai `uses` trong file hàm.
  const entry = FNS[name].uses ? { uses: FNS[name].uses } : INV.list.find(f => f.fn === name);
  if (!entry) throw new Error(`Không thấy ${name} trong boss-skill-functions.json`);
  let added = 0, kept = 0;
  for (const u of entry.uses) {
    if (!/^[A-Za-z0-9]{4}$/.test(u.unitId) || !Object.hasOwn(CALLER, u.slot)) throw new Error('Sai unit/slot');
    const file = path.join(DIR, u.unitId + '.json');
    const previous = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null;
    const o = previous !== null ? JSON.parse(previous) : { unitId: u.unitId, name: u.name, abilities: {} };
    if (o.unitId !== u.unitId) throw new Error('Sai unitId: ' + u.unitId);
    o.abilities ??= {};
    const cur = o.abilities[u.slot];
    if (cur && cur.fn && cur.fn !== name) throw new Error(`${u.unitId}.${u.slot} đã dùng ${cur.fn}, không ghép được ${name}: viết tay`);
    if (cur) { kept++; continue; }
    o.abilities[u.slot] = {
      fn: name, feCoef: u.feCoef,
      feSource: `jass:${CALLER[u.slot]} ${u.unitId}: FE = BaseDamage*${OV[u.slot]}*nI0o8*${u.feCoef} → ${name}(${name === 'zq8' ? u.args : ['lA', 'FE', u.args].filter(Boolean).join(',')})`,
    };
    saveDefinition(DIR, path.basename(file), 'unitId', u.unitId, o, previous);
    added++;
  }
  console.log(`${name}: thêm ${added}, giữ ${kept}`);
}
