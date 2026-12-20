/**
 * VoLamKyTruyen preset: input/output paths and name sources for this map.
 * Other maps need no adapter; pass --in/--out/--map-dir/--names directly.
 */
import fs from 'fs';

const ROOT = 'E:/VoLamKyTruyen';

export function renameDefaults() {
  return {
    in: `${ROOT}/data/raw/war3map.readable.j`,
    out: `${ROOT}/data/raw/war3map.named.j`,
    symbols: `${ROOT}/data/raw/war3map.named.symbols.json`,
    'map-dir': `${ROOT}/data/_spike/map`,
    names: [`${ROOT}/data/raw/abilities.json:ability`],
  };
}

/** Attack stat given to the caster; damage / STAT_BASE = the skill's coefficient. */
export const STAT_BASE = 1000;

/**
 * Prepare the caster as if a hero had been picked (names are original JASS names,
 * keys from docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md §3.8-3.9):
 * - `cO[handle][EF]` internal attack read by `z8y`; external attack comes from
 *   BlzGetUnitBaseDamage, which the cast world sets to STAT_BASE (`z8U`).
 * - Skill levels live in `la[z7w(WG, lk)][slot]`. Only the traced skill's slot gets `level`,
 *   so passives in other slots stay off and do not scale the result. A skill with no
 *   known slot (boss/item spells) gets every slot.
 */
export function prepareCast({ caster, level, ability, native, fn, global }) {
  const handle = native('GetHandleId')(caster);
  native('SaveReal')(global('cO'), handle, global('EF'), STAT_BASE);
  const lk = fn('VvB')(caster);
  const skillTable = fn('z7w')(global('WG'), lk);
  const slot = skillSlots().get(ability);
  const slots = slot ? [slot] : Array.from({ length: 14 }, (_, i) => i + 1);
  for (const s of slots) native('SaveInteger')(global('la'), skillTable, s, level);
}

let slotCache = null;
/** abilityId -> roster slot, from data/raw/skill-sources.json (dump-skill-sources.mjs). */
function skillSlots() {
  if (slotCache) return slotCache;
  slotCache = new Map();
  const file = `${ROOT}/data/raw/skill-sources.json`;
  if (!fs.existsSync(file)) return slotCache;
  (function walk(o) {
    if (Array.isArray(o)) o.forEach(walk);
    else if (o && typeof o === 'object') {
      if (o.abilityId && Number.isInteger(o.slot)) slotCache.set(o.abilityId, o.slot);
      else Object.values(o).forEach(walk);
    }
  })(JSON.parse(fs.readFileSync(file, 'utf8')));
  return slotCache;
}

export function traceDefaults() {
  return {
    jass: `${ROOT}/data/raw/war3map.readable.j`,
    transpiled: `${ROOT}/data/_spike/war3map.transpiled.mjs`,
    symbols: `${ROOT}/data/raw/war3map.named.symbols.json`,
    'map-dir': `${ROOT}/data/_spike/map`,
    names: [`${ROOT}/data/raw/abilities.json:ability`],
    'out-dir': `${ROOT}/data/raw/cast-traces`,
  };
}
