/**
 * Trích icon gốc còn thiếu ra data/raw: mọi trang bị zpa(...) (icons/shop), nguyên liệu/đá quý,
 * nội tại môn phái (STIButton_*) và chân dung Cổ Mẫu (ui/comau).
 * Chỉ ghi file chưa có. Chạy trước extract-jass-gear.mjs: node tools/extract/src/extract-gear-icons.mjs
 */
import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';
import { gearIconName, gearIconPrefixes, gearSlotConstants } from './gear-icon-names.mjs';

const ROOT = process.env.VLKT_ROOT || path.resolve(import.meta.dirname, '../../..');
const RAW = path.join(ROOT, 'data/raw');
const jass = fs.readFileSync(path.join(RAW, 'war3map.readable.j'), 'utf8');
const prefixes = gearIconPrefixes(jass), constants = gearSlotConstants(jass);

const wanted = new Map(); // file đích trong data/raw -> texture trong map (không đuôi)
for (const [, text] of jass.matchAll(/^call zpa\(([^)]*)\)/gm)) {
  const name = gearIconName(text.split(','), prefixes, constants);
  wanted.set(`icons/shop/${name}.png`, `war3mapImported\\${name}`);
}
for (let kind = 1; kind <= 4; kind++)
  for (let rank = 1; rank <= 8; rank++) wanted.set(`icons/shop/daquy${kind}_${rank}.png`, `war3mapImported\\daquy${kind}_${rank}`);
for (const id of [18, 164, 176]) wanted.set(`icons/shop/BTNvatpham_${id}.png`, `war3mapImported\\BTNvatpham_${id}`);
for (const n of [1, 2, 3]) wanted.set(`icons/shop/thienthach${n}.png`, `VLKT_Data\\thienthach${n}`);
for (const [, name] of jass.matchAll(/VLKT_Data\\\\(STIButton_\w+)\.blp/g)) wanted.set(`icons/shop/${name}.png`, `VLKT_Data\\${name}`);
for (const [, name] of jass.matchAll(/VLKT_Data\\\\(CoMau_\w+)\.blp/g)) wanted.set(`ui/comau/${name}.png`, `VLKT_Data\\${name}`);
wanted.set('icons/skills/BTNSpell_NMD1.png', 'war3mapImported\\BTNSpell_NMD1');

const resolver = new AssetResolver();
await resolver.open();
let written = 0, reused = 0;
const missing = [];
for (const [target, source] of wanted) {
  const out = path.join(RAW, target);
  if (fs.existsSync(out)) { reused++; continue; }
  // Map hay ghi .tga trong khi chỉ đóng gói .blp (và ngược lại).
  const res = resolver.read(`${source}.tga`, { trackMissing: false }) ?? resolver.read(`${source}.blp`, { trackMissing: false });
  if (!res) { missing.push(target); continue; }
  fs.mkdirSync(path.dirname(out), { recursive: true });
  fs.writeFileSync(out, textureToPngBuffer(res.buffer, path.extname(res.resolvedPath).toLowerCase()).pngBuffer);
  written++;
}
resolver.close();
console.log(`[GearIcon] written=${written} reused=${reused} missing=${missing.length}`);
if (missing.length) { console.error('[GearIcon] missing:', missing.join(', ')); process.exitCode = 1; }
