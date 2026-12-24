// Dựng game/Content/mob-skills.json từ tools/extract/data/mob-skill-overrides/<unitId>.json.
// Mỗi file mô tả bộ kỹ năng một boss theo hàm JASS gốc (z0X / z0K / z0C, đòn đánh tUknf).
// Một mục có thể trỏ tới hàm dùng chung `fn` trong mob-skill-functions/<lower>-<hex>.json (hình dạng + nguồn JASS ghi một lần),
// chỉ ghi riêng hệ số `feCoef` (k trong FE = công kích gốc × 0,051 × k). Phần chung của đạn z2L nằm ở MISSILE.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const DIR = path.join(ROOT, 'tools/extract/data/mob-skill-overrides');
import { loadMobSkillFunctions } from './mob-skill-functions-loader.mjs';
const FNS = loadMobSkillFunctions();
const OUT = path.join(ROOT, 'game/Content/mob-skills.json');
// Kỹ năng phái đã port (handler đối chiếu xong): hàm boss trùng handler dùng lại định nghĩa này, chỉ đổi sát thương.
const SECT_SKILLS = new Map(JSON.parse(fs.readFileSync(path.join(ROOT, 'game/Content/skills.json'), 'utf8')).map(s => [s.id, s]));
const WC3 = 1 / 64;
const FE_UNIT = 0.051; // nI0o8

// Đạn z2L: IU = R2I(1200/20) = 60 nhịp flaj tính cả 16 nhịp chờ (oDg91 chỉ bay khi IT > 16) → bay 44 × 20 = 880wc3,
// bán kính trúng 100wc3, phong bế 2s.
const MISSILE = {
  model: 'AvengerMissile.mdl', waitSeconds: 16 * 0.03125, distance: (60 - 16) * 20 * WC3,
  speed: (20 / 0.03125) * WC3, radius: 100 * WC3, sealSeconds: 2,
};

// Ba ability boss (abilities.json: hồi chiêu, tầm) và đòn đánh OikO; kH7x → z0o đặt model cảnh báo.
const SLOTS = {
  instant: { ability: 'EMDl Boss_Instant 15s', cooldown: 15, range: 500 * WC3, targeting: 'self', feCoef: 16,
    warning: { model: 'BossCastPoint.mdl', anchor: 'caster' } },
  line: { ability: 'Wk3J Boss_Line 8s', cooldown: 8, range: 2000 * WC3, targeting: 'point', feCoef: 16,
    warning: { model: 'BossCastLine.mdl', anchor: 'caster', face: true } },
  point: { ability: 'Ofcs Boss_Point 8s', cooldown: 8, range: 1400 * WC3, targeting: 'point', feCoef: 16,
    warning: { model: 'BossCastPoint.mdl', anchor: 'target' } },
  // tUknf: OV = 1 cố định (không Cuồng Bạo), không model cảnh báo, không hồi chiêu.
  attack: { ability: 'OikO CREEP_ATTACK_SKILL', cooldown: 0, range: 0, targeting: 'unit', template: 'area', ignoreRage: true },
};

function missileEffect(spec) {
  return {
    kind: 'Projectile', shape: 'Line', lineWidth: MISSILE.radius * 2, length: MISSILE.distance,
    // oDg91 quét GroupEnumUnitsInRange r100 quanh đạn ở từng nhịp, gồm cả người đứng sát sau điểm xuất phát.
    delay: MISSILE.waitSeconds, travelSpeed: MISSILE.speed, sampleMissileDisc: true,
    // z2L: đạn tạo tại vị trí boss lúc gọi, chờ 16 flaj mới bay.
    launchOriginLeadSeconds: MISSILE.waitSeconds,
    buff: { id: 'seal_boss_missile', name: 'Phong bế', isDebuff: true, duration: MISSILE.sealSeconds, control: 'Seal' },
  };
}

function sectSkill(spec) {
  const s = SECT_SKILLS.get(spec.sectSkill);
  if (!s) throw new Error(`Không thấy kỹ năng phái ${spec.sectSkill} trong skills.json`);
  return s;
}

/**
 * Một thành phần sát thương. `feMult` = phần của FE (ví dụ FE/5 → 0.2); statScale = 0.051 × k × feMult.
 * Hàm phái nhận DhY/FE > 0 thì thay sát thương theo cấp: template `sect` giữ hình dạng của kỹ năng phái.
 */
function effectPart(spec, part, i) {
  const { sources: _s, ...sectEff } = spec.template === 'sect' ? (sectSkill(spec).effects[i] ?? {}) : {};
  const { feMult = 1, ...rest } = part;
  return {
    // VrK(…, WV=true, …) → ATTACK_TYPE_MAGIC → zqz: phòng thủ theo khóa E2 (nội phòng). Sát thương tính trên công kích gốc.
    kind: 'AoE', damageKind: 'Internal', ...sectEff,
    // WG của chủ boss bằng 0; cấp 1 ở Core chỉ để đăng ký chiêu.
    ...(spec.template === 'sect' ? { statScalePerLevel: 0,
      procs: (sectEff.procs ?? []).map(p => ({ ...p, chancePerLevel: 0 })) } : {}),
    scaleOnBaseAttack: true, statScale: FE_UNIT * spec.feCoef * feMult,
    ...(spec.template === 'z2L' ? missileEffect(spec) : {}),
    ...(spec.ignoreRage ? { ignoreRage: true } : {}),
    // SetUnitState (trừ % HP/MP) của hàm boss đứng ngoài VrK: áp cả khi bị né.
    lossIgnoresDodge: true,
    ...rest,
    ...childEffects(part, spec),
  };
}

// zHh → kGuqn → zHy: a zero-damage area can start independent FE-scaled timers.
function childEffects(part, spec) {
  const children = {};
  for (const key of ['onHit', 'onEnd', 'onWave']) {
    if (!part[key]) continue;
    children[key] = part[key].map(({ feMult, ...kid }) => ({
      lossIgnoresDodge: true,
      ...kid,
      ...(feMult === undefined ? {} : {
        scaleOnBaseAttack: true, statScale: FE_UNIT * spec.feCoef * feMult,
        ...(spec.ignoreRage ? { ignoreRage: true } : {}),
      }),
      ...childEffects(kid, spec),
    }));
  }
  return children;
}

function effects(spec) {
  const parts = spec.effects ?? [spec.effect ?? {}];
  return parts.map((part, i) => effectPart(spec, part, i));
}

function missileVfx(spec) {
  // kH7x → z0o: model cảnh báo tại chỗ (Instant), theo hướng (Line, yaw = cS) hoặc tại mục tiêu (Point).
  const steps = [{ kind: 'point', model: spec.warning.model, anchor: spec.warning.anchor, face: !!spec.warning.face, at: 0 }];
  const flight = { model: MISSILE.model, speed: MISSILE.speed, distance: MISSILE.distance };
  if (spec.sweep) steps.push({
    kind: 'sweep', ...flight, from: 'caster', anglesRelative: true, at: MISSILE.waitSeconds,
    angles: spec.sweep.angles, offsets: spec.sweep.offsets ?? [],
  });
  if (spec.converge) steps.push({
    kind: 'converge', ...flight, radius: spec.effect.ringRadius, startDeg: spec.effect.ringStartDeg,
    stepDeg: spec.effect.ringStepDeg, repeat: spec.effect.waves, every: spec.effect.waveInterval, at: spec.effect.delay,
  });
  // oDg91: AddSpecialEffectTarget(AvengerMissile, nạn nhân, "chest") mỗi lần trúng.
  steps.push({ kind: 'hit', model: MISSILE.model, count: 1, at: 0 });
  return { archetype: 'LinearProjectile', steps };
}

function vfx(spec) {
  if (spec.noVisual) return { archetype: 'NoVisual', steps: [] };
  if (spec.template === 'z2L') return missileVfx(spec);
  const shared = spec.template === 'sect' ? sectSkill(spec).vfx : null;
  const steps = [];
  if (spec.warning) steps.push({ kind: 'point', model: spec.warning.model, anchor: spec.warning.anchor, face: !!spec.warning.face, at: 0 });
  if (spec.advanceModel) {
    for (const [effectIndex, e] of effects(spec).entries()) {
      if (!(e.waveAdvance > 0 && e.waves > 0 && e.waveInterval > 0)) throw new Error(`Thiếu bước nổ ${spec.advanceModel}`);
      steps.push({ kind: 'advance', model: spec.advanceModel, effectIndex, repeat: e.waves, every: e.waveInterval, at: e.delay });
    }
  }
  if (shared && spec.vfx) {
    spec = { ...spec, vfx: spec.vfx.map(step => step.kind === 'sweep' && !step.angles && spec.effect?.branchAnglesDeg?.length
      ? { ...step, angles: spec.effect.branchAnglesDeg } : step) };
  }
  if (shared) return { ...shared, ...(spec.skipChannel ? { channel: null, castModel: "" } : {}), steps: [...steps, ...(spec.vfx ?? shared.steps ?? [])] };
  steps.push(...(spec.vfx ?? []));
  return { archetype: 'AoE', steps };
}

/**
 * Gộp: mặc định của ô ← định nghĩa hàm dùng chung ← biến thể theo unit (`perUnit["<unitId>.<slot>"]` hoặc `perUnit["<unitId>"]`,
 * cho unit gọi hàm nhiều lần / với tham số khác) ← mục riêng trong file unit. Ô boss chưa ghi template thì dùng đạn z2L.
 */
function resolve(unitId, slot, raw) {
  const fn = raw.fn ? FNS[raw.fn] : null;
  if (raw.fn && !fn) throw new Error(`${unitId}.${slot}: chưa có hàm ${raw.fn} trong mob-skill-functions/`);
  const { perUnit, ...fnBase } = fn ?? {};
  const pu = perUnit?.[`${unitId}.${slot}`] ?? perUnit?.[unitId] ?? {};
  const merged = { ...SLOTS[slot], ...fnBase, ...pu, ...raw };
  if (fnBase.effect || pu.effect || raw.effect) merged.effect = { ...(fnBase.effect ?? {}), ...(pu.effect ?? {}), ...(raw.effect ?? {}) };
  merged.effects = raw.effects ?? pu.effects ?? fnBase.effects;
  if (!merged.effects) delete merged.effects;
  merged.template ??= 'z2L';
  merged.sources = {
    ...(fnBase.sources ?? {}), ...(pu.sources ?? {}), ...(raw.sources ?? {}),
    ...(raw.fn ? { fn: `jass:${raw.fn} (${fn.jass})`, feCoef: raw.feSource ?? `FE = công kích gốc × 0.051 × ${merged.feCoef}` } : {}),
  };
  return merged;
}

function skill(unitId, slot, raw) {
  const spec = resolve(unitId, slot, raw);
  const sect = spec.template === 'sect' ? sectSkill(spec) : null;
  return {
    id: `boss_${unitId}_${slot}`, name: spec.name ?? spec.ability, sectId: '', maxLevel: 1, cooldown: spec.cooldown,
    manaCost: 0, range: spec.range, description: spec.jass,
    cast: { targeting: spec.targeting, anim: slot === 'attack' ? '' : 'Spell', ...(spec.castExtra ?? {}) },
    effects: effects(spec), vfx: vfx(spec), sources: spec.sources,
    ...(spec.audio ? { audio: spec.audio } : sect ? { audio: sect.audio } : {}),
    ...(sect ? { tags: sect.tags } : {}),
    ...(spec.castImmunity ?? sect?.castImmunity ? { castImmunity: spec.castImmunity ?? sect.castImmunity } : {}),
  };
}

// Xem trước một hàm cho mọi unit dùng nó (theo inventory hoặc `uses` của file hàm), không ghi file:
//   node tools/extract/src/build-mob-skills.mjs --preview <fn>
const previewAt = process.argv.indexOf('--preview');
if (previewAt > 0) {
  const name = process.argv[previewAt + 1];
  const inv = JSON.parse(fs.readFileSync(path.join(ROOT, 'data/raw/boss-skill-functions.json'), 'utf8'));
  const uses = FNS[name]?.uses ?? inv.list.find(f => f.fn === name)?.uses;
  if (!FNS[name] || !uses) throw new Error(`Không có hàm ${name} hoặc không có unit dùng nó`);
  const seen = new Set();
  const out = uses.filter(u => !seen.has(u.unitId + u.slot) && seen.add(u.unitId + u.slot))
    .map(u => skill(u.unitId, u.slot, { fn: name, feCoef: u.feCoef }));
  console.log(JSON.stringify(out, null, 2));
  process.exit(0);
}

const kits = fs.readdirSync(DIR).filter(f => f.endsWith('.json')).sort().map(f => {
  const o = JSON.parse(fs.readFileSync(path.join(DIR, f), 'utf8'));
  if (!/^[a-z0-9]{4}$/i.test(o.unitId) || f !== o.unitId + '.json') throw new Error('Sai unitId: ' + f);
  const a = o.abilities ?? {};
  const kit = {
    unitId: o.unitId, name: o.name, reactDelay: o.reactDelay ?? 0.5, lineAfterPointSeconds: o.lineAfterPointSeconds ?? 2,
    lineAfterPointMaxRange: o.lineAfterPointMaxRange ?? 1000 * WC3, sources: o.sources ?? {},
  };
  for (const slot of Object.keys(SLOTS)) kit[slot] = a[slot] ? skill(o.unitId, slot, a[slot]) : null;
  return kit;
});
fs.writeFileSync(OUT, JSON.stringify(kits, null, 2) + '\n', 'utf8');
const count = s => kits.filter(k => k[s]).length;
console.log(`mob-skills: ${kits.length} bộ; instant ${count('instant')}, line ${count('line')}, point ${count('point')}, attack ${count('attack')}`);
