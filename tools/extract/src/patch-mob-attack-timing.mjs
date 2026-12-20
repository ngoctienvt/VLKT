/**
 * Bổ sung nhịp đánh thường gốc vào data/raw/mob-catalog.json, đọc từ Units\UnitWeapons.slk của map:
 *   damagePoint = dmgpt1 (giây), backswing = backSw1 (giây), rangeBuffer = RngBuff1 / 64 (mét).
 * Chỉ thêm/ghi đè ba trường này, giữ nguyên mọi trường khác (catalog đã được làm giàu bởi các bước sau extract-map-spawns).
 * Chạy: node src/patch-mob-attack-timing.mjs  (trong tools/extract)
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { parseSLK } from './parsers/objects.mjs';

const CATALOG = path.join((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw', 'mob-catalog.json');
const DEFAULTS = { damagePoint: 0.3, backswing: 0.3, rangeBuffer: 250 / 64 };

const resolver = new AssetResolver();
await resolver.open();
const slk = resolver.read('Units\\UnitWeapons.slk', { trackMissing: false })?.buffer;
if (!slk) throw new Error('Units\\UnitWeapons.slk not found in map archive');
const weapons = Object.fromEntries(parseSLK(slk).map(r => [r.unitWeapID, r]));

const positive = (v, fallback) => (typeof v === 'number' && v > 0 ? v : fallback);
const catalog = JSON.parse(fs.readFileSync(CATALOG, 'utf8'));
let fromSlk = 0;
for (const [id, mob] of Object.entries(catalog)) {
  const w = weapons[id];
  const hasWeapon = w && typeof w.dmgpt1 === 'number' && w.dmgpt1 > 0;
  if (hasWeapon) fromSlk++;
  mob.damagePoint = hasWeapon ? w.dmgpt1 : DEFAULTS.damagePoint;
  mob.backswing = hasWeapon ? positive(w.backSw1, DEFAULTS.backswing) : DEFAULTS.backswing;
  mob.rangeBuffer = hasWeapon ? positive(w.RngBuff1, 250) / 64 : DEFAULTS.rangeBuffer;
}
fs.writeFileSync(CATALOG, JSON.stringify(catalog, null, 2), 'utf8');
console.log(`mob-catalog.json: ${Object.keys(catalog).length} mobs, ${fromSlk} timed from UnitWeapons.slk, rest default`);
