// Trang bị zpa(...) trong JASS mà sandbox.json chưa có (craftedGear/tierGear/assassinWeapons):
// chỉ số theo zoJ (công thức theo bậc g = B7 và cấp c2), tên theo tooltip Q0EK/AEds (vũ khí) và RYb9 (trang bị),
// icon icons/shop/<oF>_<dq>.png (chạy extract-gear-icons.mjs trước; thiếu file thì báo lỗi). Ghi game/Content/jass-gear.json.
// Chạy: VLKT_ROOT=<repo> node tools/extract/src/extract-jass-gear.mjs
import fs from 'node:fs';
import { readGearSets } from './gear-set-bonuses.mjs';
import path from 'node:path';
import { gearIconName, gearIconPrefixes, gearSlotConstants, jassNumber } from './gear-icon-names.mjs';

const root = process.env.VLKT_ROOT || process.cwd();
const jassPath = [path.join(root, 'data/raw/war3map.readable.j'), path.join(root, 'VLKT v2.396_decoded.j')].find(p => fs.existsSync(p));
if (!jassPath) throw new Error('missing JASS');
const J = fs.readFileSync(jassPath, 'utf8');
const abilities = JSON.parse(fs.readFileSync(path.join(root, 'data/raw/abilities.json'), 'utf8'));
const sandbox = JSON.parse(fs.readFileSync(path.join(root, 'game/Content/sandbox.json'), 'utf8'));

const slotConst = gearSlotConstants(J);
const num = x => jassNumber(x, slotConst);

// zoJ: giá trị theo g (c8) và l (c2).
const F = {
  Ei: (g, l) => 40 * g + 20 * l, Bi: (g, l) => 40 * g + 20 * l, EF: (g, l) => 40 * g + 20 * l,
  E6: (g, l) => 50 * g + 25 * l, ED: (g, l) => 50 * g + 25 * l, ES: (g, l) => 5 * g + 3 * l + 6, E8: (g, l) => 5 * g + 3 * l + 6,
  E7: (g, l) => 2 * g + l + 5, EV: (g, l) => 3 * g + l + 6, cn: g => 5 + 3 * g, co: g => 5 + 3 * g,
  Bf: (g, l) => 8 * g + 2 * l, oh: (g, l) => 8 * g + 2 * l + 30, EL: (g, l) => 600 * g + 400 * l, B1: (g, l) => 300 * g + 150 * l,
  BU: (g, l) => 2 * g + l + 3, BA: (g, l) => 2 * g + l + 3, XH: (g, l) => 2 * g + l + 2, Ot: (g, l) => 400 * g + 200 * l,
  OO: (g, l) => 2 * g + l + 8, Bu: (g, l) => 2 * g + l + 8, os: (g, l) => 2 * g + l + 8, oj: g => 4 * g,
  Bt: (g, l) => 5 * g + l + 8, oe: (g, l) => 5 * g + l + 8, X6: (g, l) => 5 * g + l + 8,
  EE: (g, l) => 2 * g + l + 8, Em: (g, l) => 2 * g + l + 8, Ed: (g, l) => 2 * g + l + 8, EB: (g, l) => 2 * g + l + 8,
  Oz: (g, l) => 6 * g + l + 8, OL: (g, l) => 6 * g + l + 8, Xz: (g, l) => g + l + 3, OH: (g, l) => 2 * g + l + 3,
  oT: (g, l) => 10 * g + 4 * l + 6, BH: (g, l) => 10 * g + 4 * l + 6, o5: (g, l) => 10 * g + 4 * l + 6, oW: (g, l) => 10 * g + 4 * l + 6,
  XD: (g, l) => 7 * g + 2 * l + 3, E2: (g, l) => 2 * g + l + 2, EH: (g, l) => 2 * g + l + 2, oQ: (g, l) => 2 * g + l + 3,
  Bc: (g, l) => 2 * g + l + 6, Bw: (g, l) => 2 * g + l + 6, XV: (g, l) => 2 * g + l + 6, X8: (g, l) => 2 * g + l + 6,
  XS: () => 25, XL: (g, l) => 2 * g + l + 2, BJ: (g, l) => g + l + 2, X2: g => 2 + 2 * g, Xi: g => 2 + 2 * g, X7: () => 33,
  Xl: g => 5 * g + 2, Xg: () => 1, XF: () => 0.15,
};
// zoY: chỉ số nhân vật nhận được.
const S = {
  Ei: ['NgoaiCong', 'NoiKich'], Bi: ['NgoaiCong'], EF: ['NoiKich'], E6: ['ChinhXac'], ED: ['NeTranh'], ES: ['BaoKich'],
  E8: ['PhongThuBaoKich'], E7: ['StBaoKichPct'], EV: ['GiamStBaoKichPct'], cn: ['PhaDichPct'], co: ['VoCuPct'], Bf: ['TocDanh'],
  oh: ['TocChay'], EL: ['MaxHp'], B1: ['MaxMp'], BU: ['MaxHpPct'], BA: ['MaxMpPct'], XH: ['NgoaiPhong', 'NoiPhong'], Ot: ['DocSat'],
  OO: ['TiLeDocSatPct'], Bu: ['TocDoXuatChieuPct'], os: ['TrapSpeedPct'], oj: ['TiLePhatDongPhuPct'], Bt: ['HieuLucThuocPct'],
  oe: ['AttackBuffDurationPct'], X6: ['DefenseBuffDurationPct'], EE: ['WoundDurationReducePct'], Em: ['RootDurationReducePct'],
  Ed: ['SlowDurationReducePct'], EB: ['StunDurationReducePct'], Oz: ['HpRegenPct'], OL: ['MpRegenPct'], Xz: ['ControlRateReducePct'],
  OH: ['ControlDurationReducePct'], oT: ['SucManh'], BH: ['ThanPhap'], o5: ['NoiCong'], oW: ['GanCot'],
  XD: ['SucManh', 'ThanPhap', 'NoiCong', 'GanCot'], E2: ['NoiPhong'], EH: ['NgoaiPhong'], oQ: ['KhangDocPct'],
  Bc: ['TangStNgoaiPct'], Bw: ['TangStNoiPct'], XV: ['TangStNoiPct'], X8: ['TangStNgoaiPct'], XS: ['ExpBonusPct'],
  XL: ['TangStNgoaiPct', 'TangStNoiPct'], BJ: ['GiamStPhaiChiuPct'], X2: ['TrietTieuNgoaiPct'], Xi: ['TrietTieuNoiPct'], X7: ['MayMan'],
  Xl: ['ProcDamageBonusPct'], Xg: ['SectGearSpecial'], XF: ['SectGearSkillBoost'],
};
const SLOT = { 1: 'Helm', 2: 'Armor', 3: 'Pants', 4: 'Ring1', 5: 'Ring2', 6: 'Weapon' };
const RARITY = { 1: 'Green', 2: 'Green', 3: 'Purple', 4: 'Gold', 5: 'Platinum', 6: 'Platinum' };
const ICON = gearIconPrefixes(J);

const tip = id => abilities[id].tip.split(',');
const W1 = tip('Q0EK'), W2 = tip('AEds'), A = tip('RYb9');

export function buildGear(r) {
  const od = num(r[0]), om = num(r[1]), oB = num(r[2]), req = num(r[4]), g = num(r[5]);
  const OG = Math.floor(oB / 100), cl = oB % 100;
  const l = g + (req <= 100 ? Math.floor(req / 10) : 10 + (req - 100) * 3);
  const mods = [];
  const add = (stat, v, source = 'equip') => {
    const isPercent = stat.endsWith('Pct');
    mods.push({ source, stat, value: isPercent ? v / 100 : v, isPercent });
  };
  if (OG === 6) for (const k of ['NgoaiCong', 'NoiKich']) add(k, 100 * g + 50 * l, 'weapon-base');
  else if (OG <= 3) for (const k of ['NgoaiPhong', 'NoiPhong']) add(k, 2 * g + l + 3, 'armor-base');
  const unmodeled = [];
  for (const k of new Set(r.slice(6, 11))) {
    if (k === '0') continue;
    if (!F[k]) { unmodeled.push(k); continue; }
    const v = F[k](g, l);
    for (const st of S[k]) add(st, v);
    if (k === 'XV' || k === 'X8') add(k === 'XV' ? 'TakeExtraNoiPct' : 'TakeExtraNgoaiPct', Math.floor(v / 2));
  }
  const ni = num(r[12]);
  const name = OG === 6 ? (ni > 400 ? W2[ni - 401] : W1[ni - 1]) : A[ni - 1];
  const icon = `icons/shop/${gearIconName(r, ICON, slotConst)}.png`;
  const item = {
    id: `map_equip_${od * 100 + om}`, name, slot: SLOT[OG], rarity: RARITY[g], maxSockets: 2,
    reqLevel: req <= 100 ? req : 1, reqChuyenSinh: Math.max(0, req - 100), baseModifiers: mods,
  };
  if (!fs.existsSync(path.join(root, 'data/raw', icon))) throw new Error(`Missing gear icon ${icon} for ${item.id}`);
  item.iconPath = icon;
  if (num(r[3]) !== 0) item.jassSect = num(r[3]);
  if (r[11] !== '0') item.jassSet = num(r[11]);
  if (unmodeled.length) item.unmodeled = unmodeled;
  return item;
}

const sets = readGearSets(J, tip('N7Sb'), S);
const setMembers = {};
const existing = new Map();
const mismatches = [];

for (const k of ['craftedGear', 'tierGear', 'assassinWeapons', 'thaiHu', 'rings', 'additions'])
  for (const x of sandbox[k] ?? []) {
    existing.set(x.id, x);
  }

const out = [];
// Keep grade and requirement even for gear already supplied by sandbox.
const ranks = new Map();
// zpg/zoU: loại vũ khí (mã loại 6xx) và nhánh B2 (tham số 4) mà món đó đòi khi mặc.
const wear = new Map();
// Icon gốc của món đã có ở sandbox nhưng sandbox đang mượn icon của bộ khác.
const icons = {};
for (const [, text] of J.matchAll(/^call zpa\(([^)]*)\)/gm)) {
  const row = text.split(',');
  const it = buildGear(row);
  const code = Number(it.id.slice(10));
  const previous = existing.get(it.id);
  if (previous) {
    const summary = x => x.baseModifiers.map(m => m.stat + '=' + Number(m.value.toFixed(8))).sort().join(',');
    if (summary(it) !== summary(previous) || it.slot !== previous.slot)
      mismatches.push({code, slot: it.slot, old: summary(previous), expected: summary(it)});
  }
  if (previous && !(code in icons) && path.basename(previous.iconPath || '') !== path.basename(it.iconPath)) icons[code] = it.iconPath;
  if (it.jassSet) {
    if (!sets.some(s => s.setId === 'zpa_' + it.jassSet)) throw new Error('Missing set ' + it.jassSet);
    setMembers[code] = 'zpa_' + it.jassSet;
  }
  if (!ranks.has(code)) ranks.set(code, { grade: num(row[5]), requirement: num(row[4]) });
  const kind = num(row[2]);
  wear.set(code, { weaponType: Math.floor(kind / 100) === 6 ? kind % 100 : 0, branch: num(row[3]) });
  if (!existing.has(it.id) && !out.some(x => x.id === it.id)) out.push(it);
}
out.sort((a, b) => Number(a.id.slice(10)) - Number(b.id.slice(10)));
const ranges = [];
for (const [code, rank] of [...ranks].sort(([a], [b]) => a - b)) {
  const last = ranges.at(-1);
  if (last && last.last + 1 === code && last.grade === rank.grade && last.requirement === rank.requirement)
    last.last = code;
  else ranges.push({ first: code, last: code, ...rank });
}
const wearRules = [];
for (const [code, rule] of [...wear].sort(([a], [b]) => a - b)) {
  if (!rule.weaponType && !rule.branch) continue;
  const last = wearRules.at(-1);
  if (last && last.last + 1 === code && last.weaponType === rule.weaponType && last.branch === rule.branch) last.last = code;
  else wearRules.push({ first: code, last: code, ...rule });
}
// Fixed shop outputs. The two Tử Kim pairs have identical names, different affixes.
const shopGear = {};
const variants = {
  176: 4251, 192: 4715, 208: 4731, 212: 4735, 221: 4744, 301: 5559,
  358: 5804, 359: 5805, 362: 5903, 433: 4770, 615: 5580,
};
for (const slot of Object.values(sandbox.npc.shopSlots)) {
  if (!slot.outputItemId?.startsWith('orig_')) continue;
  const id = slot.id;
  const code = id >= 336 && id <= 347 ? 5401 + id - 336 :
    id >= 642 && id <= 657 ? 8301 + id - 642 : variants[id];
  const matches = out.filter(x => code ? x.id === 'map_equip_' + code : x.name === slot.title);
  if (code && matches.length !== 1) throw new Error('Missing zpa for shop ' + id);
  if (matches.length === 1) shopGear[id] = Number(matches[0].id.slice(10));
}
if (mismatches.length) throw new Error('Sandbox gear differs from zpa: ' + JSON.stringify(mismatches.slice(0, 3)));
fs.writeFileSync(path.join(root, 'game/Content/jass-gear.json'), JSON.stringify({ items: out, icons, ranges, wearRules, shopGear, sets, setMembers }, null, 1) + '\n');
console.log('Checked sandbox gear against zpa, sets:', sets.length, 'members:', Object.keys(setMembers).length);
console.log('Fixed zpa shop outputs:', Object.keys(shopGear).length);
console.log(`jass-gear: ${out.length} items, ${out.filter(x => x.iconPath).length} with icons, ${out.filter(x => x.unmodeled).length} with unmodeled affixes`);
