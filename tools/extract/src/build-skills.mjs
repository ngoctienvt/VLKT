/**
 * Sinh game/Content/skills.json + sects.json tá»« data/raw/skill-sources.json (trÃ­ch tá»« JASS gá»‘c)
 * káº¿t há»£p tools/extract/data/skill-overrides/<PREFIX>.json (cÃ´ng thá»©c Ä‘Ã£ truy váº¿t tá»«ng chiÃªu).
 * Thá»© tá»± Æ°u tiÃªn: override > JASS (levelUp/rq) > objectData > mÃ´ táº£ > placeholder.
 * Chá»‰ thay ká»¹ nÄƒng cá»§a cÃ¡c phÃ¡i cÃ³ file override; phÃ¡i cÃ²n láº¡i giá»¯ nguyÃªn. Cháº¡y láº¡i cho káº¿t quáº£ giá»‘ng há»‡t.
 */
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import { applyDescriptionFix } from './jass/description-levels.mjs';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OVR_DIR = path.join(ROOT, 'tools/extract/data/skill-overrides');
const CONTENT = path.join(ROOT, 'game/Content');
const SRC = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/skill-sources.json'), 'utf8'));
const pad = n => String(n).padStart(2, '0');
const clean = s => String(s || '').replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '').replace(/\|n/g, '\n').trim();

let skills = JSON.parse(fs.readFileSync(path.join(CONTENT, 'skills.json'), 'utf8'));
const sects = JSON.parse(fs.readFileSync(path.join(CONTENT, 'sects.json'), 'utf8'));
const report = [];
const placeholders = [];

for (const file of fs.readdirSync(OVR_DIR).filter(f => f.endsWith('.json')).sort()) {
  const ovr = JSON.parse(fs.readFileSync(path.join(OVR_DIR, file), 'utf8'));
  if (file !== ovr.prefix + '.json') throw new Error('Sai prefix: ' + file);
  const sect = SRC.sects.find(s => s.prefix === ovr.prefix);
  // Phái nhiều bộ kỹ năng (vd. Minh Giáo: MGTC / MGTB): override ghi idPrefix + branchIds để không đè nhau.
  const idPrefix = ovr.idPrefix ?? ovr.sectId;
  const idOf = n => `${idPrefix}_${pad(n)}`;
  const ownId = id => new RegExp(`^${idPrefix}_\\d\\d$`).test(id);
  const oldCong = skills.find(s => s.id === `${ovr.sectId}_c`); // Khinh CÃ´ng giá»¯ nguyÃªn
  const prevAudio = Object.fromEntries(skills.filter(s => s.sectId === ovr.sectId && s.audio).map(s => [s.id, s.audio]));
  skills = skills.filter(s => !(s.sectId === ovr.sectId && (ownId(s.id) || s.id === `${ovr.sectId}_c`)));
  const out = [];
  for (const slot of sect.slots) {
    const o = ovr.slots[String(slot.slot)];
    if (!o) { placeholders.push(`${ovr.prefix} slot ${slot.slot} ${slot.name}: chÆ°a cÃ³ override`); continue; }
    if (o.unlearnable) { placeholders.push(`${ovr.prefix} slot ${slot.slot} ${slot.name}: khÃ´ng cÃ³ RQ/nhÃ¡nh há»c trong map gá»‘c â€” bá» qua`); continue; }
    const rq = slot.rq || {};
    const mana = slot.levelUp?.mana?.perLevel;
    const cd = slot.levelUp?.cooldown?.perLevel;
    const passive = !!o.passive;
    // Chữ mô tả là của map; số nào lệch JASS thì override ghi descriptionFix (xem applyDescriptionFix).
    const desc = o.descriptionFix
      ? applyDescriptionFix(o.description ?? clean(slot.descriptionL1), o.description == null ? slot.descriptionLevels : null, o.descriptionFix)
      : { description: o.description ?? clean(slot.descriptionL1), levels: o.description == null ? slot.descriptionLevels : null };
    const def = {
      id: idOf(slot.slot), name: slot.name, sectId: ovr.sectId, branch: ovr.branchId,
      hotkey: passive ? '' : slot.hotkey, slot: slot.slot, maxLevel: 10,
      isTranPhai: slot.slot === 13, isMatTich: slot.slot === 14, isPassive: passive,
      ...(o.caoCapCooldown ? { caoCapCooldown: o.caoCapCooldown } : {}),
      ...(o.passiveThanPhapCritDiv18MinusL ? { passiveThanPhapCritDiv18MinusL: true } : {}),
      ...(o.passiveCaoCapThanPhapToNgoaiCong ? { passiveCaoCapThanPhapToNgoaiCong: true } : {}),
      prereqSkillId: o.prereqSkillId !== undefined ? o.prereqSkillId : (rq.prereqSlot && sect.slots.some(x => x.slot === rq.prereqSlot) ? idOf(rq.prereqSlot) : null), prereqLevel: 3,
      requiredChuyenSinh: rq.requiredChuyenSinh ?? 0, requiredLevelBase: rq.baseLevel ?? 0,
      requiredLevelStep: rq.levelStep ?? 0, skillPointCost: rq.skillPointCost ?? 1,
      castTime: 0, cooldown: passive ? 0 : (o.cooldown ?? cd?.[0] ?? slot.objectData.cooldown ?? 0),
      // levelUp đặt giãn cách theo cấp (VDB Tàn Ảnh Quyết 52-2L): giữ bước tăng mỗi cấp.
      ...(!passive && (o.cooldownPerLevel ?? (cd?.[1] != null && cd[0] != null ? cd[1] - cd[0] : 0)) ? { cooldownPerLevel: o.cooldownPerLevel ?? cd[1] - cd[0] } : {}),
      ...(o.noKhiCost ? { noKhiCost: o.noKhiCost } : {}),
      ...(o.noKhiGain ? { noKhiGain: o.noKhiGain } : {}),
      ...(o.basicAttackNoKhiGain ? { basicAttackNoKhiGain: o.basicAttackNoKhiGain } : {}),
      manaCost: o.manaCost ?? mana?.[0] ?? slot.objectData.manaCost ?? 0,
      manaCostPerLevel: o.manaCostPerLevel ?? (mana ? (mana[1] ?? mana[0]) - mana[0] : 0),
      range: o.range ?? (slot.objectData.range > 0 ? +(slot.objectData.range / 64).toFixed(2) : 5),
      description: desc.description,
      // Số trong mô tả đổi theo cấp: UI điền phần tử thứ cấp của values[i] vào {i} (như hàm znr của map).
      ...(desc.levels ? { descriptionLevels: desc.levels } : {}),
      iconPath: `icons/skills/${path.win32.basename(slot.icon).replace(/\.blp$/i, '.png')}`,
      vfxModelPath: '', branchIndex: 0,
      vfx: o.vfx ?? { archetype: passive ? '' : 'ElementalBurst', element: '' },
      ...(o.cast ? { cast: o.cast } : {}),
      tags: o.tags ?? [], passiveMods: o.passiveMods ?? [], tagDamageBonus: o.tagDamageBonus ?? null,
      ...(o.aura ? { aura: o.aura } : {}),
      ...(o.reactiveBuff ? { reactiveBuff: o.reactiveBuff } : {}),
      ...(o.basicAttackProc ? { basicAttackProc: o.basicAttackProc } : {}),
      ...(o.attackedNoKhi ? { attackedNoKhi: o.attackedNoKhi } : {}),
      ...(o.periodicSelfHeal ? { periodicSelfHeal: o.periodicSelfHeal } : {}),
      ...(o.passiveCycle ? { passiveCycle: o.passiveCycle } : {}),
      ...(o.dance ? { dance: o.dance } : {}),
      ...(o.comboOpenSeconds ? { comboOpenSeconds: o.comboOpenSeconds, comboOpenDelay: o.comboOpenDelay ?? 0 } : {}),
      ...(o.requiresComboFrom ? { requiresComboFrom: o.requiresComboFrom, requiresComboMessage: o.requiresComboMessage ?? '' } : {}),
      ...(o.castBlockedWhileDancing ? { castBlockedWhileDancing: true } : {}),
      ...(o.endsDance ? { endsDance: true } : {}),
      ...(o.toggleBuff ? { toggleBuff: true } : {}),
      ...(o.itemCost ? { itemCost: o.itemCost } : {}),
      ...(o.coCost ? { coCost: o.coCost } : {}),
      ...(o.controlImmuneIfCasterBuff ? { controlImmuneIfCasterBuff: o.controlImmuneIfCasterBuff } : {}),
      ...(o.controlImmuneSeconds ? { controlImmuneSeconds: o.controlImmuneSeconds } : {}),
      ...(o.matTich ? { matTich: o.matTich } : {}),
      ...(o.castImmunity ? { castImmunity: o.castImmunity } : {}),
      ...(o.passiveOnlyWhileChanneling ? { passiveOnlyWhileChanneling: true } : {}),
      ...(o.coMauBreeder ? { coMauBreeder: o.coMauBreeder } : {}),
      ...(o.taLinh ? { taLinh: o.taLinh } : {}),
      ...(o.petMods ? { petMods: o.petMods } : {}),
      ...(o.commandsPet ? { commandsPet: o.commandsPet } : {}),
      ...(o.requiresPet ? { requiresPet: o.requiresPet } : {}),
      ...(o.targetRequirements ? { targetRequirements: o.targetRequirements } : {}),
      ...(o.danceHitHeal ? { danceHitHeal: o.danceHitHeal } : {}),
      effects: o.effects ?? [],
      ...(o.audio ? { audio: o.audio } : prevAudio[idOf(slot.slot)] ? { audio: prevAudio[idOf(slot.slot)] } : {}),
      sources: { requirements: 'jass:SKILL_RQ', manaCooldown: 'jass:level-up fn', ...(o.sources ?? {}) }
    };
    if (!passive && !def.effects.length) { placeholders.push(`${ovr.prefix} slot ${slot.slot} ${slot.name}: thiáº¿u effects`); }
    out.push(def);
  }
  if (oldCong && !skills.some(s => s.id === oldCong.id)) {
    // Khinh Công theo JASS map gốc (T4SH/zxl/wbyx0/zxF/eep1): nhảy tối đa 600 wc3 (9.375m), tốc 48/flaj (24m/s), cung 1280*u*(1-u) (đỉnh 5m), cd 0.5s, tốn 1 thể lực.
    Object.assign(oldCong, {
      hotkey: 'C', isPassive: false, cooldown: 0.5, staminaCost: 1, manaCost: 0, manaCostPerLevel: 0, range: 9.38, maxLevel: 1,
      cast: { targeting: 'point', pointRange: 9.375, anim: 'Walk' },
      vfx: { archetype: 'DashTrail', element: 'Phong', attach: 'origin' }, tags: ['khinh_cong'],
      effects: [{ kind: 'Dash', damageKind: 'Internal', shape: 'Line', dashDistance: 9.375, dashSpeed: 24.0, dashJumpHeight: 5.0, dashDamages: false, statScale: 0, flatBase: 0,
        sources: { dash: 'jass:T4SH/zxl/wbyx0/zxF/eep1 cự li 600wc3 (9.375m), tốc V_G=48/flaj (24m/s), cung nhảy 1280*u*(1-u) wc3 (đỉnh 5.0m), cd 0.5s (t5YW)', stamina: 'description: 1 thể lực mỗi lần, hồi 1 mỗi 3s, tối đa 3' } }],
      sources: { all: 'jass:T4SH/zxl/wbyx0 + description Khinh Công' }
    });
    out.push(oldCong);
  }
  skills.push(...out);
  const ids = out.map(s => s.id);
  const sectDef = sects.find(s => s.id === ovr.sectId);
  if (ovr.branchIds) {
    // Bộ kỹ năng riêng của nhánh: chỉ gán cho các nhánh liệt kê; luật tiềm năng theo mã B2 của nhánh.
    for (const b of sectDef.branches.filter(b => ovr.branchIds.includes(b.id))) {
      b.skillIds = ids;
      b.potentialRules = ovr.potentialRules ?? [];
    }
  } else {
    sectDef.potentialRules = ovr.potentialRules ?? []; // luật tiềm năng riêng của phái (JASS B2[lk]==mã)
    for (const b of sectDef.branches) b.skillIds = ids; // các nhánh phụ dùng chung 14 ô như map gốc
  }
  report.push(`${ovr.prefix}: ${out.length} ká»¹ nÄƒng`);
}
fs.writeFileSync(path.join(CONTENT, 'skills.json'), JSON.stringify(skills, null, 2), 'utf8');
fs.writeFileSync(path.join(CONTENT, 'sects.json'), JSON.stringify(sects, null, 2), 'utf8');
console.log(report.join('\n'), '\nPlaceholders:', placeholders);
