/**
 * Chân dung Cổ Mẫu (zFP: VLKT_Data\CoMau_*.blp) → data/raw/ui/comau/<tên>.png cho cửa sổ Cổ Mẫu.
 * Nguồn: VLKT23_Data_Pack/VLKT_Data trong repo (gói dữ liệu của map gốc).
 */
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { textureToPngBuffer } from './parsers/blp.mjs';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const src = path.join(repo, 'VLKT23_Data_Pack', 'VLKT_Data');
const out = path.join(repo, 'data', 'raw', 'ui', 'comau');
fs.mkdirSync(out, { recursive: true });
let n = 0;
for (const f of fs.readdirSync(src)) {
  if (!/^CoMau_.*\.blp$/i.test(f)) continue;
  const { pngBuffer } = textureToPngBuffer(fs.readFileSync(path.join(src, f)), '.blp');
  fs.writeFileSync(path.join(out, f.replace(/\.blp$/i, '.png')), pngBuffer);
  n++;
}
if (n < 25) throw new Error(`Cổ Mẫu: chỉ thấy ${n} ảnh`);
console.log(`comau portraits: ${n}`);
