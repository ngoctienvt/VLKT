/**
 * Bổ sung icon kỹ năng (icons/skills) còn thiếu: đọc art của ability trong abilities.json và chuyển BLP → PNG.
 * Chỉ ghi file chưa có, không đụng real-sect-skills.json. Chạy: node tools/extract/src/recover-missing-skill-icons.mjs
 */
import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const RAW = path.resolve(import.meta.dirname, '../../../data/raw');
const OUT = path.join(RAW, 'icons', 'skills');
const abils = JSON.parse(fs.readFileSync(path.join(RAW, 'abilities.json'), 'utf8'));
const resolver = new AssetResolver();
await resolver.open();
const done = [], failed = [];
for (const a of Object.values(abils)) {
  // Cùng bộ lọc với extract-real-skills-vfx.mjs: chỉ icon kỹ năng của map.
  if (!a.art || !/\.blp$/i.test(a.art) || !/BTNSpell_|BTN_?Skill|BTN[A-Z]{2,5}\d/i.test(a.art)) continue;
  const out = path.join(OUT, path.basename(a.art.replace(/\\/g, '/')).replace(/\.blp$/i, '.png'));
  if (fs.existsSync(out)) continue;
  const res = resolver.read(a.art, { trackMissing: false });
  if (!res) continue;
  try { fs.writeFileSync(out, textureToPngBuffer(res.buffer, '.blp').pngBuffer); done.push(path.basename(out)); }
  catch (e) { failed.push(`${a.art}: ${e.message}`); }
}
resolver.close();
console.log(JSON.stringify({ written: done.length, sample: done.slice(0, 10), failed }, null, 1));
