/**
 * Minimal combat world for tracing one spell cast in the JASS sandbox:
 * unit life/mana/hero stats, ownership & enemy checks, area enumeration,
 * spell event context, movement and damage. Map-agnostic WC3 semantics.
 */

const UNIT_STATE = { LIFE: 0, MAX_LIFE: 1, MANA: 2, MAX_MANA: 3 };

/**
 * @param {object} api sandbox extension api (natives, allocHandle, players, units, extGlobals)
 * @param {object} cfg { heroStats: {str, agi, int}, life, mana, baseDamage, rng: 'max'|'min'|'seeded' }
 *   rng 'max' (default) makes every `GetRandom*(lo,hi) <= chance` roll fail, so procs and
 *   crits stay off and the trace shows base numbers. 'seeded' keeps the sandbox's PRNG.
 *   A function `() => [0,1)` supplies the randomness itself (repeatable statistics over many casts).
 *   `casterUnitTypes` lists the UNIT_TYPE_* names the caster has (VLKT marks bosses with UNIT_TYPE_TAUREN).
 * @returns {{ natives: object, world: object }}
 */
export function createCastWorld(api, cfg = {}) {
  const base = { ...api.natives };
  const rng = cfg.rng ?? 'max';
  const pick = (lo, hi, seeded) => (rng === 'max' ? hi : rng === 'min' ? lo : seeded(lo, hi));
  const constCache = new Map();
  /** Name of a sandbox enum constant (values come from hashing the constant name). */
  const constName = v => {
    if (constCache.has(v)) return constCache.get(v);
    for (const [k, val] of api.extGlobals) if (val === v && /^[A-Z_0-9]+$/.test(k)) { constCache.set(v, k); return k; }
    return null;
  };
  const world = {
    caster: null,
    targets: [],
    spell: { abilityId: 0, x: 0, y: 0, eventId: 0, orderId: 0 },
    filterUnit: null,
    trackedUnits: new Set(),
    constName,
  };

  // Large pools so multi-hit spells are not cut short by a target dying.
  function initUnit(u, { hero = false, life = cfg.life ?? 1e9, mana = cfg.mana ?? 1e9 } = {}) {
    if (!u) return u;
    u.state = { [UNIT_STATE.LIFE]: life, [UNIT_STATE.MAX_LIFE]: life, [UNIT_STATE.MANA]: mana, [UNIT_STATE.MAX_MANA]: mana };
    u.hero = hero;
    u.level = cfg.heroLevel ?? 1;
    u.stats = { str: cfg.heroStats?.str ?? 100, agi: cfg.heroStats?.agi ?? 100, int: cfg.heroStats?.int ?? 100 };
    u.moveSpeed = 300;
    u.baseDamage = cfg.baseDamage ?? 1000;
    return u;
  }
  const alive = u => Boolean(u && u.alive !== false && (u.state?.[UNIT_STATE.LIFE] ?? 1) > 0.405);
  const dist = (u, x, y) => Math.hypot((u.x ?? 0) - x, (u.y ?? 0) - y);
  const isEnemyOf = (u, p) => {
    const a = u?.owner ?? 0;
    const b = p?.index ?? 0;
    if (a === b) return false;
    const side = i => (i >= 12 ? 1 : 0); // players 0-11 vs neutral/hostile slots
    return side(a) !== side(b);
  };

  function enumInRange(g, x, y, r, filter) {
    if (!g) return;
    // Only the trace's own units: map-init units (dummies, NPCs) would add noise.
    const candidates = [world.caster, ...world.targets, ...world.trackedUnits].filter(Boolean);
    for (const u of candidates) {
      if (!alive(u) || dist(u, x, y) > r) continue;
      world.filterUnit = u;
      const ok = filter?.fn ? Boolean(filter.fn()) : true;
      world.filterUnit = null;
      if (ok) g.members.add(u);
    }
  }

  const natives = {
    // The cast world is an open, flat field: every point is walkable and an item placed
    // anywhere stays there (maps probe pathing with SetItemPosition + GetItemX/Y).
    IsTerrainPathable: () => false,
    SetItemPosition: (it, x, y) => { if (it) { it.x = Number(x); it.y = Number(y); } },
    GetItemX: it => it?.x ?? 0,
    GetItemY: it => it?.y ?? 0,
    SetItemVisible: () => {},
    CreateUnit: (...args) => {
      const u = initUnit(base.CreateUnit(...args));
      return u;
    },
    GetUnitState: (u, st) => u?.state?.[st] ?? 0,
    SetUnitState: (u, st, v) => { if (u?.state) u.state[st] = Number(v); },
    GetWidgetLife: u => u?.state?.[UNIT_STATE.LIFE] ?? 0,
    SetWidgetLife: (u, v) => { if (u?.state) u.state[UNIT_STATE.LIFE] = Number(v); },
    UnitDamageTarget: (src, tgt, amount) => {
      if (!alive(tgt)) return false;
      tgt.state[UNIT_STATE.LIFE] -= Number(amount) || 0;
      return true;
    },
    UnitDamagePoint: () => true,
    UnitAlive: u => alive(u),
    IsUnitDeadBJ: u => !alive(u),
    IsUnitAliveBJ: u => alive(u),
    IsUnitType: (u, t) => {
      const n = constName(t) || '';
      if (n === 'UNIT_TYPE_DEAD') return !alive(u);
      if (n === 'UNIT_TYPE_HERO') return Boolean(u?.hero);
      if (n === 'UNIT_TYPE_GROUND') return true;
      if (u && u === world.caster && cfg.casterUnitTypes?.includes(n)) return true;
      return false;
    },
    IsUnitEnemy: (u, p) => isEnemyOf(u, p),
    IsUnitAlly: (u, p) => !isEnemyOf(u, p),
    IsPlayerEnemy: (a, b) => isEnemyOf({ owner: a?.index }, b),
    IsPlayerAlly: (a, b) => !isEnemyOf({ owner: a?.index }, b),
    IsUnitVisible: () => true,
    IsUnitInRange: (a, b, r) => Boolean(a && b) && dist(a, b.x, b.y) <= r,
    IsUnitInRangeXY: (u, x, y, r) => Boolean(u) && dist(u, x, y) <= r,
    GetHeroStr: u => u?.stats?.str ?? 0,
    GetHeroAgi: u => u?.stats?.agi ?? 0,
    GetHeroInt: u => u?.stats?.int ?? 0,
    SetHeroStr: (u, v) => { if (u?.stats) u.stats.str = v; },
    SetHeroAgi: (u, v) => { if (u?.stats) u.stats.agi = v; },
    SetHeroInt: (u, v) => { if (u?.stats) u.stats.int = v; },
    BlzGetUnitBaseDamage: u => u?.baseDamage ?? 0,
    BlzSetUnitBaseDamage: (u, v) => { if (u) u.baseDamage = Number(v); },
    GetRandomReal: (lo, hi) => pick(Number(lo), Number(hi), typeof rng === 'function' ? (a, b) => a + rng() * (b - a) : base.GetRandomReal),
    GetRandomInt: (lo, hi) => pick(lo | 0, hi | 0, typeof rng === 'function' ? (a, b) => a + Math.floor(rng() * (b - a + 1)) : base.GetRandomInt),
    GetHeroLevel: u => u?.level ?? 1,
    GetUnitLevel: u => u?.level ?? 1,
    GetUnitMoveSpeed: u => u?.moveSpeed ?? 300,
    GetUnitDefaultMoveSpeed: () => 300,
    SetUnitMoveSpeed: (u, v) => { if (u) u.moveSpeed = v; },
    SetUnitX: (u, x) => { if (u) u.x = Number(x); },
    SetUnitY: (u, y) => { if (u) u.y = Number(y); },
    SetUnitPosition: (u, x, y) => { if (u) { u.x = Number(x); u.y = Number(y); } },
    SetUnitFacing: (u, f) => { if (u) u.face = Number(f); },
    GroupEnumUnitsInRange: (g, x, y, r, filter) => enumInRange(g, x, y, r, filter),
    GroupEnumUnitsInRangeOfLoc: (g, loc, r, filter) => enumInRange(g, loc?.x ?? 0, loc?.y ?? 0, r, filter),
    GroupEnumUnitsInRect: (g, rect, filter) => enumInRange(g, 0, 0, 1e9, filter),
    GetFilterUnit: () => world.filterUnit,
    CountUnitsInGroup: g => g?.members?.size ?? 0,
    GetAttacker: () => world.attackTarget ? world.caster : null,
    GetTriggerUnit: () => world.attackTarget ?? world.caster,
    GetSpellAbilityUnit: () => world.caster,
    GetSpellTargetUnit: () => world.targets[0] ?? null,
    GetSpellAbilityId: () => world.spell.abilityId,
    GetSpellTargetX: () => world.spell.x,
    GetSpellTargetY: () => world.spell.y,
    GetSpellTargetLoc: () => base.Location(world.spell.x, world.spell.y),
    GetTriggerEventId: () => world.spell.eventId,
    GetTriggerPlayer: () => api.players[world.caster?.owner ?? 0],
    GetIssuedOrderId: () => world.spell.orderId,
    GetUnitCurrentOrder: () => world.spell.orderId,
    // The caster never gets another order, so a channel's GetUnitCurrentOrder(u) != OrderId("x") check keeps it going.
    OrderId: () => world.spell.orderId,
    TriggerSleepAction: () => { world.sleeps = (world.sleeps || 0) + 1; },
    PolledWait: () => { world.sleeps = (world.sleeps || 0) + 1; },
  };
  return { natives, world, initUnit, alive };
}
