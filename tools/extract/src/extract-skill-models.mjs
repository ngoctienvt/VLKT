/**
 * Trích mọi model .mdl/.mdx mà handler JASS của kỹ năng tham chiếu (data/raw/skill-sources.json)
 * sang data/raw/vfx/<tên>.glb + .vfx.json. Bỏ qua model hero. Không giới hạn số lượng.
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';
import { parseIniTxt } from './parsers/objects.mjs';

const RAW = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const VFX = path.join(RAW, 'vfx');
const src = JSON.parse(fs.readFileSync(path.join(RAW, 'skill-sources.json'), 'utf8'));
const force = process.argv.includes('--force');
const only = process.argv.slice(2).find(a => !a.startsWith('--')); // tiền tố phái, tuỳ chọn
const paths = new Map();
for (const s of src.sects) {
  if (only && s.prefix !== only) continue;
  for (const k of s.slots) for (const m of k.handler.models) if (!/hero|\\units\\/i.test(m)) paths.set(m.replace(/\\+/g, '\\'), `${s.prefix}#${k.slot}`);
}
// Bổ sung mọi model mang tiền tố của phái xuất hiện trong JASS (tracer có thể bỏ sót model dùng gián tiếp).
const jass = fs.readFileSync(path.join(RAW, 'war3map.readable.j'), 'utf8');
for (const s of src.sects) {
  if (only && s.prefix !== only) continue;
  for (const m of jass.matchAll(new RegExp(`(?:[A-Za-z]+\\\\+)?(${s.prefix}_\\w+\\.md[lx])`, 'gi')))
    paths.set(`war3mapImported\\${m[1]}`, `${s.prefix}#jass`);
}
// Không lọc theo phái: lấy thêm mọi chuỗi model hiệu ứng có trong JASS (hiệu ứng boss, vật phẩm, hiệu ứng chung của WC3).
if (!only)
  for (const m of jass.matchAll(/"([^"]+\.md[lx])"/gi)) {
    const mp = m[1].replace(/\\+/g, '\\');
    if (!/\\units\\|^units\\|hero_/i.test(mp) && !paths.has(mp)) paths.set(mp, 'jass');
  }
// Hiệu ứng buff mặc định của WC3 mà map dùng gián tiếp (không có chuỗi trong JASS):
// choáng (effect_choang 'CjLf' = Storm Bolt, buff B006 không đổi art) → ThunderclapTarget gắn "overhead".
const ENGINE_BUFF_ART = ['Abilities\\Spells\\Human\\Thunderclap\\ThunderclapTarget.mdl'];
if (!only) for (const mp of ENGINE_BUFF_ART) if (!paths.has(mp)) paths.set(mp, 'engine-buff');
// Model của đơn vị do kỹ năng tạo ra mà chỉ hiện như hiệu ứng (DMAK zBt: 18 trụ e003 Thiên La Địa Võng).
const SKILL_UNIT_ART = ['Abilities\\Spells\\Undead\\Web\\WebTarget.mdl'];
if (!only) for (const mp of SKILL_UNIT_ART) if (!paths.has(mp)) paths.set(mp, 'skill-unit');
const resolver = new AssetResolver();
await resolver.open();
// Art của object data (CampaignAbilityFunc/Strings…): buff kỹ năng phái là spellbook chứa aura AOae/AHad mà TargetArt là
// hiệu ứng gắn lên nhân vật suốt thời gian buff (Kim Chung Tráo → TLTG_kimchungbuff4…), không có AddSpecialEffect trong JASS.
// Lấy art của mọi ability/buff tên kiểu phái (PREFIX_…_Buff/_Abi hoặc PREFIXnn_…) và ghi bảng ability-art.json.
const ART_FIELDS = ['targetart', 'casterart', 'specialart', 'effectart', 'areaeffectart'];
const abilJson = JSON.parse(fs.readFileSync(path.join(RAW, 'abilities.json'), 'utf8'));
const objIni = {};
for (const race of ['Campaign', 'Common', 'Human', 'Item', 'Neutral', 'NightElf', 'Orc', 'Undead'])
  for (const k of ['Func', 'Strings']) {
    const res = resolver.read(`units\\${race}Ability${k}.txt`, { trackMissing: false });
    if (!res) continue;
    for (const [id, sec] of Object.entries(parseIniTxt(res.buffer))) objIni[id] = Object.assign(objIni[id] ?? {}, sec);
  }
const abilityArt = {};
const sectName = /^[A-Z]{2,5}\d\d_|^[A-Z]{2,5}_[A-Za-z]+_(Abi|Buff+\d*)$/;
for (const [id, a] of Object.entries(abilJson)) {
  if (!sectName.test(a.name ?? '')) continue;
  const sec = objIni[id] ?? {};
  const art = {};
  for (const [k, v] of Object.entries(sec)) if (ART_FIELDS.includes(k.toLowerCase()) && /\.md[lx]$/i.test(v) && !/^x\.mdl$/i.test(v)) art[k] = v;
  for (const [k, v] of Object.entries(sec)) if (/attach$/i.test(k) && Object.keys(art).length) art[k] = v;
  const buffs = [...new Set((a.levelData ?? []).map(l => l.buffId).filter(Boolean).flatMap(b => String(b).split(',')))];
  const buffArt = {};
  for (const b of buffs) { const t = objIni[b]?.TargetArt ?? objIni[b]?.Targetart; if (t && !/^x\.mdl$/i.test(t)) buffArt[b] = t; }
  const inner = a.code === 'Aspb' ? (a.levelData?.[0]?.dataA ?? '') : '';
  if (!Object.keys(art).length && !Object.keys(buffArt).length && !inner) continue;
  abilityArt[id] = { name: a.name, code: a.code, art, ...(Object.keys(buffArt).length ? { buffArt } : {}), ...(inner ? { spellbook: String(inner).split(',') } : {}) };
  if (!only) for (const mp of [...Object.entries(art).filter(([k]) => !/attach/i.test(k)).map(([, v]) => v), ...Object.values(buffArt)].flatMap(v => v.split(',')))
    if (!paths.has(mp)) paths.set(mp.replace(/\\+/g, '\\'), `object-art:${id}`);
}
if (!only) fs.writeFileSync(path.join(RAW, 'ability-art.json'), JSON.stringify(abilityArt, null, 1));
fs.mkdirSync(VFX, { recursive: true });
const report = { ok: [], missing: [], failed: [] };
for (const [mp, who] of paths) {
  const clean = path.basename(mp.replace(/\\/g, '/')).replace(/\.md[lx]$/i, '').replace(/[^a-zA-Z0-9._\-\[\]]/g, '_');
  const out = path.join(VFX, `${clean}.glb`);
  if (!force && fs.existsSync(out)) { report.ok.push(clean); continue; }
  const res = resolver.readModel(mp);
  if (!res) { report.missing.push(`${mp} (${who})`); continue; }
  try {
    const { glbBuffer, vfxSidecar, effectTextures } = convertMdxToGlb(res.buffer, resolver, { modelName: clean });
    fs.mkdirSync(path.join(VFX, 'tex'), { recursive: true });
    for (const t of effectTextures) fs.writeFileSync(path.join(VFX, 'tex', `${t.name}.png`), t.png);
    fs.writeFileSync(out, glbBuffer);
    fs.writeFileSync(path.join(VFX, `${clean}.vfx.json`), sidecarJson(vfxSidecar));
    report.ok.push(clean);
  } catch (e) { report.failed.push(`${mp}: ${e.message}`); }
}
resolver.close();
fs.writeFileSync(path.join(VFX, '_extract-report.json'), JSON.stringify(report, null, 1));
console.log(`ok ${report.ok.length}, missing ${report.missing.length}, failed ${report.failed.length}`);
console.log(JSON.stringify({ missing: report.missing, failed: report.failed }, null, 1));
