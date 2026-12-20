/**
 * Trích art UI gốc (BLP/TGA) từ VLKT23_Data_Pack/VLKT_Data sang PNG.
 * Ra: data/raw/ui/<nhóm>/<tên>.png và data/raw/ui/ui-manifest.json (kích thước từng ảnh).
 * Chạy: node src/extract-ui-frames.mjs
 */
import fs from 'fs';
import path from 'path';
import { textureToPngBuffer } from './parsers/blp.mjs';

const SRC = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/VLKT23_Data_Pack/VLKT_Data';
const OUT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/ui';

// Mẫu tên file -> nhóm thư mục
const GROUPS = [
  ['frames', /^FrameUI_/i],
  ['buttons', /^FrameButton_/i],
  ['castbar', /^VLKT_CASTINGBAR/i],
  ['portraits', /^CharImg/i],
  ['items', /^(vatpham|daquy|mattich)/i],
  ['npc', /^NPC_text/i],
  ['meridian', /^KM[01]_/i],
];

// Lề nine-patch gợi ý cho các khung co giãn (px trong ảnh gốc)
const NINE_PATCH = {};

const manifest = {};
let ok = 0, fail = 0;
for (const file of fs.readdirSync(SRC)) {
  const ext = path.extname(file).toLowerCase();
  if (!['.blp', '.tga'].includes(ext)) continue;
  const grp = GROUPS.find(([, re]) => re.test(file));
  if (!grp) continue;
  const name = path.basename(file, path.extname(file));
  try {
    const { pngBuffer, width, height } = textureToPngBuffer(fs.readFileSync(path.join(SRC, file)), ext);
    const dir = path.join(OUT, grp[0]);
    fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, `${name}.png`), pngBuffer);
    manifest[`${grp[0]}/${name}.png`] = { width, height, ...(NINE_PATCH[name] ? { margin: NINE_PATCH[name] } : {}) };
    ok++;
  } catch (e) {
    console.error(`FAIL ${file}: ${e.message}`);
    fail++;
  }
}
fs.writeFileSync(path.join(OUT, 'ui-manifest.json'), JSON.stringify(manifest, null, 1));
console.log(`UI extract: ${ok} ok, ${fail} fail`);

// ---- Cắt phần "chrome" dùng chung từ khung gốc ----
import { createRequire } from 'module';
const requireCjs = createRequire(import.meta.url);
const { PNG } = requireCjs('pngjs');

function crop(srcRel, dstRel, x, y, w, h) {
  const s = PNG.sync.read(fs.readFileSync(path.join(OUT, srcRel)));
  const o = new PNG({ width: w, height: h });
  PNG.bitblt(s, o, x, y, w, h, 0, 0);
  fs.mkdirSync(path.dirname(path.join(OUT, dstRel)), { recursive: true });
  fs.writeFileSync(path.join(OUT, dstRel), PNG.sync.write(o));
  manifest[dstRel] = { width: w, height: h };
}
// Thanh tiêu đề cửa sổ (có sẵn nút ? và X ở mép phải: ? cách mép phải 45px, X cách 24px, cỡ ~20px)
crop('frames/FrameUI_NPCMenu2.png', 'chrome/window-header.png', 0, 0, 480, 32);
// Mẫu màu thân khung để dựng StyleBoxFlat khớp art
const body = PNG.sync.read(fs.readFileSync(path.join(OUT, 'frames/FrameUI_NPCMenu2.png')));
const px = (x, y) => { const i = (y * body.width + x) * 4; return [body.data[i], body.data[i + 1], body.data[i + 2]]; };
manifest['_palette'] = { body: px(240, 200), bodyDark: px(240, 55), border: px(2, 200), titleMid: px(240, 12) };
fs.writeFileSync(path.join(OUT, 'ui-manifest.json'), JSON.stringify(manifest, null, 1));
console.log('palette', JSON.stringify(manifest['_palette']));
