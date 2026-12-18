/**
 * Dựng bản nháp override cho một phái từ dữ liệu JASS (znr, levelUp, statCalls, digest) + mô tả gốc.
 * Không ghi đè file override đã có trừ khi --force. Mỗi con số đều gắn nguồn ("jass:znr" khi khớp bảng cấp của map,
 * "description" khi chỉ lấy được từ chữ mô tả). Chạy: node draft-sect-overrides.mjs <PREFIX> <sectId> [--force]
 */
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const [prefix, sectId, force] = [process.argv[2], process.argv[3], process.argv[4] === '--force'];
const outFile = path.join(ROOT, 'tools/extract/data/skill-overrides', `${prefix}.json`);
if (fs.existsSync(outFile) && !force) { console.log('đã có', outFile); process.exit(0); }
const src = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/skill-sources.json'), 'utf8'));
const sect = src.sects.find(s => s.prefix === prefix);
const sects = JSON.parse(fs.readFileSync(path.join(ROOT, 'game/Content/sects.json'), 'utf8'));
const sectDef = sects.find(s => s.id === sectId);
const ELEMENT = { Kim: 'Kim', Moc: 'Moc', Thuy: 'Thuy', Hoa: 'Hoa', Tho: 'Tho' }[sectDef.element] ?? 'Kim';

const STAT = { z8W: 'MaxHp', z8v: 'MaxMp', z8X: 'TocDanh', z8Y: 'NoiKich',
  'z8m:Bu': 'TocDoXuatChieuPct', 'z8m:Bc': 'TangStNgoaiPct', 'z8m:Bw': 'TangStNoiPct', 'z8m:ED': 'NeTranh', 'z8m:E6': 'ChinhXac' };
const r2 = v => Math.round(v * 100) / 100;
const num = s => parseFloat(String(s).replace(',', '.'));

function passiveMods(slot) {
  const g = {};
  for (const c of slot.levelUp?.statCalls ?? []) {
    const key = c.fn === 'z8m' ? `z8m:${c.args[0]}` : c.fn;
    const perLv = /mH/.test(c.args[c.args.length - 1]);
    (g[key] ??= { base: 0, per: 0 })[perLv ? 'per' : 'base'] += c.perLevel[0];
  }
  const mods = [], unmodeled = [];
  for (const [k, v] of Object.entries(g)) {
    if (STAT[k]) mods.push({ stat: STAT[k], base: r2(v.base), perLevel: r2(v.per) });
    else unmodeled.push(`${k}(${r2(v.base)}+${r2(v.per)}L)`);
  }
  return { mods, unmodeled };
}

/** Tìm hàng znr có giá trị cấp 1 = v, trả về {base, step} theo cấp (v(L) = base + step*L). */
function fitZnr(slot, v) {
  for (const z of slot.levelUp?.znr ?? []) {
    const p = z.perLevel;
    if (p && Math.abs(p[0] - v) < 1e-6) { const step = p[1] - p[0]; return { base: p[0] - step, step }; }
  }
  return null;
}

function parse(slot) {
  const desc = slot.descriptionL1;
  const [mainRaw, ...rest] = desc.split(/\n\s*\n/);
  const main = mainRaw, procTxt = rest.join('\n');
  const lines = main.split('\n').slice(1).join(' ');
  const out = { src: {} };
  const dm = lines.match(/(\d+(?:[.,]\d+)?)\s*%\s*(?:công kích|sát thương|lực tấn công)[^.]{0,30}?(nội công|ngoại công|độc sát)?/i)
    || lines.match(/(?:công kích|lực tấn công|sát thương)[^%]{0,40}?(\d+(?:[.,]\d+)?)\s*%/i);
  if (dm) {
    const pct = num(dm[1]);
    const kindTxt = /nội công/i.test(lines.slice(dm.index, dm.index + 90)) ? 'Internal' : /độc sát/i.test(lines.slice(dm.index, dm.index + 90)) ? 'Poison' : 'Physical';
    const fit = fitZnr(slot, pct);
    out.damage = { kind: kindTxt, base: fit ? fit.base / 100 : pct / 100, step: fit ? fit.step / 100 : 0 };
    out.src.damage = fit ? 'jass:znr' : 'description';
  }
  const dur0 = lines.match(/(?:duy trì|kéo dài|trong)\s*(\d+(?:[.,]\d+)?)\s*giây/i);
  if (dur0) out.duration0 = num(dur0[1]);
  const n = lines.match(/(\d+)\s*(?:luồng|lạc lôi|đạo|đợt|mũi|tia|quả|viên|thanh|lần sát thương|lần)/i);
  if (n) out.count = +n[1];
  out.perSecond = /mỗi giây|mỗi 1 giây/i.test(lines);
  const dur = lines.match(/duy trì\s*(\d+(?:[.,]\d+)?)\s*giây/i); if (dur) out.duration = num(dur[1]);
  const stun = lines.match(/(?:choáng|tê liệt)[^.]{0,30}?(\d+(?:[.,]\d+)?)\s*giây/i); if (stun && !/tỉ lệ|xác suất/i.test(lines.slice(Math.max(0, stun.index - 20), stun.index))) out.stun = num(stun[1]);
  const pm = procTxt.match(/(.+?):\s*(\d+)\s*%\s*phát động/);
  if (pm) {
    const l1 = +pm[2];
    const z = (slot.levelUp?.znr ?? []).find(zz => zz.perLevel && zz.perLevel[0] === l1);
    const step = z ? z.perLevel[1] - z.perLevel[0] : 1;
    const atk = procTxt.match(/(?:lực tấn công|sát thương)[^%]{0,12}?tăng\s*(\d+)\s*%/i);
    const ps = procTxt.match(/(?:choáng|tê liệt)[^.]{0,20}?(\d+(?:[.,]\d+)?)\s*giây/i);
    const ex = procTxt.match(/(?:thêm|tăng)\s*(\d+)\s*(?:luồng|lạc lôi|đạo|đợt|mũi|tia|quả|viên|thanh)/i);
    const ed = procTxt.match(/(?:thời gian duy trì|duy trì)[^.]{0,12}?tăng\s*(?:thêm\s*)?(\d+)\s*giây/i);
    out.proc = { name: pm[1].trim().replace(/^[-\s]+/, ''), chanceBase: l1 - step, chancePerLevel: step, chanceCap: 80,
      damageMultiplier: atk ? 1 + +atk[1] / 100 : 1, stunSeconds: ps ? num(ps[1]) : 0, extraWaves: ex ? +ex[1] : 0, extraDuration: ed ? +ed[1] : 0 };
  }
  out.text = lines;
  return out;
}

function shapeOf(text, slot, hasDamage) {
  if (/xung quanh|quanh bản thân|bao quanh|quanh người|toàn thân/i.test(text)) return 'SelfCircle';
  if (/hình quạt|phía trước|trước mặt|tấn công nhiều mục tiêu phía trước/i.test(text) && !/tầm xa/i.test(text)) return 'Cone';
  if (/tầm xa phía trước|đường thẳng|bắn|phóng/i.test(text)) return 'Line';
  return 'TargetCircle';
}

const slots = {};
for (const slot of sect.slots) {
  if (slot.slot === 14 && !slot.rq?.baseLevel && !slot.rq?.skillPointCost) { slots[slot.slot] = { unlearnable: true }; continue; }
  const passive = !slot.hotkey;
  const o = { tags: [], sources: {} };
  const radiusM = (slot.digest?.radiusWc3 ?? []).map(s => +(s.split(':')[1].split('→')[0])).filter(v => v > 0);
  const txtRange = slot.descriptionL1.match(/phạm vi\s*(\d{3,4})/i);
  const radius = txtRange ? Math.min(14, r2(+txtRange[1] / 64))
    : radiusM.length ? Math.min(14, Math.max(1.5, r2(radiusM[0] / 64)))
    : /phạm vi lớn|diện rộng/i.test(slot.descriptionL1) ? 6 : 3;
  if (passive) {
    const { mods, unmodeled } = passiveMods(slot);
    o.passive = true; o.tags = ['passive']; o.passiveMods = mods;
    o.sources.passiveMods = 'jass:z8* stat calls';
    if (unmodeled.length) o.sources.unmodeled = unmodeled.join(', ');
    if (!mods.length) o.sources.note = 'passive không có chỉ số mô hình hoá (chỉ hiệu ứng đặc biệt)';
    slots[slot.slot] = o; continue;
  }
  const p = parse(slot);
  const range = slot.objectData.range > 0 ? r2(slot.objectData.range / 64) : 7.8;
  const text = slot.descriptionL1;
  const isDash = /lao vào|lao tới|xông tới|phi thân|lướt tới|nhảy tới/i.test(text);
  const isBuff = !p.damage && /^Hỗ trợ/.test(text);
  const isTrap = /^Cạm Bẫy/i.test(text);
  const isSummon = /triệu hồi|tạo ra (?:tà linh|cương thi|\d+ )/i.test(text) && !p.damage;
  const shape = shapeOf(p.text, slot, !!p.damage);
  const eff = { kind: 'AoE', damageKind: p.damage?.kind ?? 'Physical', shape, radius, sources: {} };
  if (p.damage) {
    Object.assign(eff, { statScale: r2(p.damage.base), statScalePerLevel: r2(p.damage.step) });
    eff.sources.damage = p.src.damage; eff.sources.radius = txtRange ? 'description: phạm vi wc3/64' : slot.digest?.radiusWc3?.length ? 'jass:GroupEnumUnitsInRange wc3/64' : 'default';
  }
  if (p.perSecond && (p.duration ?? p.duration0)) {
    eff.waves = Math.min(20, Math.max(2, Math.round(p.duration ?? p.duration0))); eff.waveInterval = 1; eff.sources.waves = 'description: mỗi giây × thời gian';
    if (eff.shape === 'SelfCircle') eff.radius = Math.max(eff.radius, 5);
  } else if (p.count && p.count > 1 && p.count <= 40) { eff.waves = p.count; eff.waveInterval = shape === 'TargetCircle' ? 0.12 : 0.1; eff.sources.waves = 'description'; }
  if (p.stun) { eff.stunSeconds = p.stun; eff.sources.stun = 'description'; }
  if (p.proc) { eff.procs = [p.proc]; eff.sources.proc = 'description+jass:znr'; }
  if (/ngũ hành kim|thuộc tính kim/i.test(text)) o.tags.push('kim');
  let vfxArch = 'GroundSlam';
  if (isDash) { eff.kind = 'Dash'; eff.dashDamages = !!p.damage; eff.dashDistance = Math.min(14, range); eff.sources.dashDistance = 'objectData range/64'; vfxArch = 'DashTrail'; }
  else if (isBuff) {
    const { mods, unmodeled } = passiveMods(slot);
    Object.assign(eff, { kind: 'ApplyBuff', shape: 'SelfCircle', targetTeam: 'Self', radius: 0.1,
      buff: { id: `buff_${sectId}_${slot.slot}`, name: slot.name, isDebuff: false, duration: p.duration ?? 30, modifiers: [] },
      buffMods: mods.map(m => ({ stat: m.stat, base: m.base, perLevel: m.perLevel })), buffDurationBase: p.duration ?? 30 });
    eff.sources.duration = p.duration ? 'description' : 'default'; eff.sources.buffMods = 'jass:z8* stat calls';
    if (unmodeled.length) eff.sources.unmodeled = unmodeled.join(', ');
    vfxArch = 'AuraBuff'; o.range = 0;
  } else if (isTrap) {
    const life = text.match(/bẫy duy trì\s*(\d+)\s*giây/i);
    Object.assign(eff, { kind: 'Trap', trap: { lifetime: life ? +life[1] : 60, triggerRadius: Math.max(2, radius) } });
    eff.sources.trap = 'description'; vfxArch = 'Trap';
    if (!p.damage) { const dd = text.match(/(?:nội công|ngoại công)\s*x\s*(\d+)/i); if (dd) { eff.statScale = +dd[1]; eff.damageKind = 'Poison'; eff.waves = Math.min(10, p.duration ?? p.duration0 ?? 5); eff.waveInterval = 1; eff.sources.damage = 'description'; } }
  } else if (isSummon) {
    Object.assign(eff, { kind: 'Summon', summon: { unitId: slot.name, count: p.count ?? 1, lifetime: p.duration ?? 30 } });
    eff.sources.summon = 'description (đơn vị gần đúng)'; vfxArch = 'Summon';
  } else if (!p.damage) { eff.sources.note = 'không tìm thấy hệ số sát thương trong mô tả'; }
  else if (shape === 'Cone') vfxArch = 'ConeSlash';
  else if (shape === 'Line') { eff.kind = 'Projectile'; eff.lineWidth = Math.max(1, radius); eff.length = Math.min(14, range); vfxArch = 'LinearProjectile'; }
  else if (shape === 'SelfCircle') vfxArch = 'Whirl360';
  else if ((eff.waves ?? 1) > 2) vfxArch = 'MultiWaveAoE';
  if (slot.slot === 13) vfxArch = 'TranPhaiUltimate';
  const models = (slot.handler?.models ?? []).map(m => m.split(/\\+/).pop()).filter(m => !/hero|BTN/i.test(m));
  o.range = o.range ?? range;
  o.vfx = { archetype: vfxArch, element: ELEMENT, attach: vfxArch === 'AuraBuff' ? 'origin' : 'ground' };
  if (models[0]) o.vfx.missileModel = models[0];
  if (models.length > 1) o.vfx.impactModel = models[models.length - 1];
  else if (models[0]) o.vfx.impactModel = models[0];
  o.effects = [eff];
  o.sources.draft = 'tự động từ JASS znr + mô tả; chưa đối chiếu từng handler';
  slots[slot.slot] = o;
}
fs.writeFileSync(outFile, JSON.stringify({ sectId, prefix, branchId: sectDef.branches[0].id, autoDrafted: true, slots }, null, 2), 'utf8');
console.log('ghi', outFile, Object.keys(slots).length, 'ô');
