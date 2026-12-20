/**
 * Trích model vũ khí của các phái từ map WC3 và dựng bảng data/raw/sect-weapons.json.
 *
 * Bản gốc không vẽ vũ khí trong model hero: mỗi phái có các ability gắn model vũ khí riêng
 * (TargetArt + Targetattach) vào điểm gắn của hero. Script map gán cho mỗi hero:
 *   DMF[lk]       = vũ khí mặc định (VK_*.mdx)
 *   DMc[lk*3+1..3] = 3 cấp vũ khí nâng cấp (vukhi_*.mdx)
 *   DMl[lk]       = hiệu ứng phát sáng vũ khí (hieuungvukhi_*.mdx)
 * Khối gán bắt đầu bằng `set DMV[lk]="war3mapImported\\hero_*.mdl"`.
 *
 * Chạy: node tools/extract/src/extract-weapon-models.mjs
 */
import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

const RAW_DIR = path.resolve(import.meta.dirname, '../../../data/raw');
const MODEL_DIR = path.join(RAW_DIR, 'models');
/** Số dòng sau dòng DMV còn thuộc khối khởi tạo của cùng một hero. */
const HERO_BLOCK_LINES = 40;
const HERO_BLOCK_LEAD = 10;

/** Đọc CampaignAbilityStrings.txt thành { abilityId: { key: value } }. */
function parseAbilityStrings(text) {
  const out = {};
  let cur = null;
  for (const raw of text.split(/\r?\n/)) {
    const line = raw.trim();
    if (line.startsWith('[') && line.endsWith(']')) { cur = line.slice(1, -1); out[cur] = {}; continue; }
    const eq = line.indexOf('=');
    if (cur && eq > 0) out[cur][line.slice(0, eq)] = line.slice(eq + 1);
  }
  return out;
}

/** "$5A554573" -> "ZUEs" (rawcode JASS dạng hex). */
function rawcode(hex) {
  const n = parseInt(hex, 16);
  return String.fromCharCode((n >>> 24) & 255, (n >>> 16) & 255, (n >>> 8) & 255, n & 255);
}

/** "hand,right" -> "hand right" (cùng quy ước với anchor VFX trong game). */
const normAttach = a => (a || 'origin').replace(/,/g, ' ').trim().toLowerCase();

/**
 * Một ability -> danh sách { model, attach }.
 * WC3 ghép TargetArt thứ i với Targetattach thứ i (Targetattach, Targetattach1, ...);
 * thiếu điểm gắn thứ i thì dùng điểm gắn đầu tiên.
 */
function abilityArt(abilities, id) {
  const a = abilities[id];
  if (!a?.TargetArt) return null;
  const arts = a.TargetArt.split(',').map(s => s.trim()).filter(Boolean);
  const attaches = [a.Targetattach, a.Targetattach1, a.Targetattach2].filter(Boolean).map(normAttach);
  const parts = arts
    .filter(art => /^war3mapImported\\/i.test(art))
    .map((art, i) => ({ mdx: art, attach: attaches[i] ?? attaches[0] ?? 'origin' }));
  return parts.length ? { ability: id, name: a.Name ?? id, parts } : null;
}

function collectHeroWeapons(jass, abilities) {
  const lines = jass.split(/\r?\n/);
  const heroes = {};
  for (let i = 0; i < lines.length; i++) {
    const m = lines[i].match(/set DMV\[lk\]="war3mapImported\\\\(hero_[^"]+)\.md[lx]"/i);
    if (!m) continue;
    const block = lines.slice(Math.max(0, i - HERO_BLOCK_LEAD), i + HERO_BLOCK_LINES).join('\n');
    const pick = re => { const x = block.match(re); return x ? abilityArt(abilities, rawcode(x[1])) : null; };
    heroes[m[1]] = {
      default: pick(/set DMF\[lk\]=\$([0-9A-F]{8})/),
      tiers: [1, 2, 3].map(t => pick(new RegExp(`set DMc\\[lk\\*3\\+${t}\\]=\\$([0-9A-F]{8})`))),
      glow: pick(/set DMl\[lk\]=\$([0-9A-F]{8})/)
    };
  }
  return heroes;
}

const resolver = new AssetResolver();
await resolver.open();
const jass = resolver.read('war3map.j')?.buffer.toString('latin1');
const abilityText = resolver.read('Units\\CampaignAbilityStrings.txt')?.buffer.toString('utf8');
if (!jass || !abilityText) throw new Error('Không đọc được war3map.j hoặc Units\\CampaignAbilityStrings.txt từ map');

const heroes = collectHeroWeapons(jass, parseAbilityStrings(abilityText));
const report = { heroes: Object.keys(heroes).length, converted: 0, missing: [], failed: [] };
const done = new Map();

/** Chuyển một model vũ khí sang GLB, trả về đường dẫn tương đối (dạng game dùng) hoặc null. */
function convert(mdxPath) {
  if (done.has(mdxPath)) return done.get(mdxPath);
  const rel = mdxPath.replace(/\.md[lx]$/i, '');
  const res = resolver.readModel(rel);
  let out = null;
  if (!res) report.missing.push(mdxPath);
  else {
    try {
      const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: path.basename(rel.replace(/\\/g, '/')) });
      const file = path.join(MODEL_DIR, ...rel.split('\\')) + '.glb';
      fs.mkdirSync(path.dirname(file), { recursive: true });
      fs.writeFileSync(file, glbBuffer);
      fs.writeFileSync(file.replace(/\.glb$/, '.vfx.json'), sidecarJson(vfxSidecar));
      out = rel.replace(/\\/g, '/') + '.glb';
      report.converted++;
    } catch (e) { report.failed.push(`${mdxPath}: ${e.message}`); }
  }
  done.set(mdxPath, out);
  return out;
}

const toEntry = art => {
  if (!art) return null;
  const parts = art.parts.map(p => ({ model: convert(p.mdx), attach: p.attach })).filter(p => p.model);
  return parts.length ? { ability: art.ability, name: art.name, parts } : null;
};

const table = {};
for (const [hero, w] of Object.entries(heroes)) {
  table[`war3mapImported/${hero}.glb`] = { default: toEntry(w.default), tiers: w.tiers.map(toEntry), glow: toEntry(w.glow) };
}
resolver.close();

fs.writeFileSync(path.join(RAW_DIR, 'sect-weapons.json'), JSON.stringify(table, null, 2));
console.log(JSON.stringify(report, null, 1));
