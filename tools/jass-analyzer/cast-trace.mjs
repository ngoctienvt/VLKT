/**
 * Dynamic trace of one spell cast: run the map's init in the JASS sandbox, spawn a
 * caster and targets, fire the spell event triggers, advance the game clock and log
 * every side-effecting native (damage, state, buffs, dummies, movement, effects).
 */
import { pathToFileURL } from 'url';
import { createWC3Runtime } from '../script-analysis/jass-sandbox.mjs';
import { createTimerScheduler } from './timer-scheduler.mjs';
import { createCastWorld } from './cast-world-natives.mjs';
import { fourCCFromInt } from './jass-source-model.mjs';

export const EFFECT_NATIVE = /^(UnitDamage\w*|SetUnitState|SetWidgetLife|UnitAddAbility|UnitRemoveAbility|SetUnitAbilityLevel|UnitMakeAbilityPermanent|Issue\w*Order\w*|CreateUnit\w*|KillUnit|RemoveUnit|SetUnitX|SetUnitY|SetUnitPosition\w*|SetUnitMoveSpeed|SetUnitTimeScale|SetUnitAnimation\w*|PauseUnit|SetUnitInvulnerable|SetUnitPathing|AddSpecialEffect\w*|DestroyEffect|TimerStart|UnitApplyTimedLife|BlzSetUnit\w+|SetUnitScale|SetUnitVertexColor|SetUnitFlyHeight|UnitAddItem\w*|SetHero(Str|Agi|Int)|ShowUnit|SetUnitOwner|AddLightning\w*|MoveLightning\w*|DestroyLightning|UnitRemoveBuffs\w*|BlzUnitHideAbility|BlzStartUnitAbilityCooldown|BlzEndUnitAbilityCooldown)$/;

const SPELL_PHASES = ['CHANNEL', 'CAST', 'EFFECT', 'FINISH', 'ENDCAST'];
/** Obfuscated maps register these events by number: ConvertPlayerUnitEvent(272..276) in the order above. */
const SPELL_EVENT_BASE = 272;
const SANDBOX_FILE = /jass-sandbox\.mjs|jass-analyzer[\\/]/;

const moduleCache = new Map();
async function loadRunnerModule(transpiledPath) {
  if (!moduleCache.has(transpiledPath)) moduleCache.set(transpiledPath, await import(pathToFileURL(transpiledPath).href));
  return moduleCache.get(transpiledPath);
}

/** JASS function that issued the current native call (first transpiled frame on the stack). */
function jassCaller(transpiledPath) {
  const limit = Error.stackTraceLimit;
  Error.stackTraceLimit = 40;
  const stack = new Error().stack;
  Error.stackTraceLimit = limit;
  const base = transpiledPath.replace(/\\/g, '/').split('/').pop();
  for (const line of stack.split('\n').slice(2)) {
    if (SANDBOX_FILE.test(line) || !line.includes(base)) continue;
    const m = line.match(/at\s+([\w$]+)\s/);
    if (m) return m[1].replace(/^_j_/, '');
  }
  return null;
}

/**
 * API given to a map adapter's `prepareCast` hook, run after spawning and before the cast.
 * Names are the original (pre-rename) JASS names; `renames` maps them to the traced source.
 */
function prepareContext(rt, runner, world, level, ability, renames = new Map()) {
  const resolve = name => renames.get(name) ?? name;
  const globals = () => runner.getGlobals();
  return {
    caster: world.caster,
    targets: world.targets,
    level,
    ability,
    native: name => rt._fn(name),
    fn: name => {
      const f = runner.funcs[resolve(name)];
      if (!f) throw new Error(`prepare: no JASS function ${name}`);
      return f;
    },
    global: name => {
      const g = globals();
      const key = resolve(name);
      if (!(key in g)) throw new Error(`prepare: no JASS global ${name}`);
      return g[key];
    },
  };
}

/**
 * Argument of a direct call: a number, `caster`, `targetN`, `targetN.x`/`.y`, or a JASS global name.
 */
function resolveCallArg(arg, world, ctx) {
  if (typeof arg === 'number') return arg;
  const s = String(arg).trim();
  if (/^-?(\d+\.?\d*|\.\d+)$/.test(s)) return Number(s);
  if (s === 'null') return null;
  if (s === 'true' || s === 'false') return s === 'true';
  if (s === 'caster') return world.caster;
  const m = /^target(\d+)(?:\.(x|y))?$/.exec(s);
  if (m) {
    const u = world.targets[Number(m[1]) - 1];
    if (!u) throw new Error(`call: no ${s}`);
    return m[2] ? u[m[2]] : u;
  }
  return ctx.global(s);
}

/**
 * @param {object} opts
 * @param {string} opts.transpiledPath module from jass-transpile.mjs (renamed source gives readable traces)
 * @param {string} opts.ability 4-char rawcode
 * @param {number} [opts.level=1] [opts.seconds=10] [opts.targets=1] [opts.distance=200] [opts.warmup=5] seconds of init timers before the cast
 * @param {Array<[number, number]>} [opts.targetPositions] wc3 coordinates per target instead of a circle of radius `distance`
 * @param {Map} [opts.catalog] rawcode -> {name}
 * @param {(ctx) => void} [opts.prepare] map-specific setup (hero stats, skill levels), see prepareContext
 * @param {Map<string,string>} [opts.renames] original -> traced name, for `prepare`
 * @param {object} [opts.world] createCastWorld config (rng, baseDamage, life)
 * @param {number} [opts.casterPlayer=0] [opts.targetPlayer=12] owners; a boss skill needs the boss on the hostile player
 * @param {{fn: string, args: Array<string|number>}} [opts.call] call this JASS function directly instead of
 *   firing spell events (for skills reached from AI code, such as boss skills); see resolveCallArg
 */
export async function traceSpellCast(opts) {
  const { transpiledPath, ability, level = 1, seconds = 10, targets = 1, distance = 200, warmup = 5, catalog = new Map() } = opts;
  const abilityId = [...(ability || '')].reduce((n, c) => (n << 8) | c.charCodeAt(0), 0) >>> 0;
  const scheduler = createTimerScheduler();
  const events = [];
  let castStart = null;
  let cast = null;
  let castRooted = false;
  const rootedTimers = new Set();

  const label = v => {
    if (v && typeof v === 'object' && '_id' in v) {
      if (v._kind === 'unit') {
        if (cast?.world.caster === v) return 'caster';
        const ti = cast?.world.targets.indexOf(v);
        if (ti >= 0) return `target${ti + 1}`;
        return `unit#${v._id}(${v.code || v.typeId})`;
      }
      if (v._kind === 'effect') return `effect(${v.model ?? ''})`;
      return `${v._kind}#${v._id}`;
    }
    if (typeof v === 'function') return `function ${v.name.replace(/^_j_/, '')}`;
    if (typeof v === 'number') {
      const code = Number.isInteger(v) ? fourCCFromInt(v) : null;
      if (code) return `'${code}'${catalog.get(code) ? `(${catalog.get(code).name})` : ''}`;
      const cn = Number.isInteger(v) && Math.abs(v) > 100000 ? cast?.world.constName(v) : null;
      return cn || Math.round(v * 1000) / 1000;
    }
    return v;
  };
  const involvesTracked = args => args.some(a => a && typeof a === 'object' && (cast?.world.trackedUnits.has(a) || a === cast?.world.caster || cast?.world.targets.includes(a)));

  const rt = createWC3Runtime({
    extend: api => {
      cast = createCastWorld(api, opts.world);
      return { ...cast.natives, ...scheduler.natives };
    },
    onNativeCall: (name, args, result) => {
      if (castRooted && /^CreateUnit/.test(name) && result) cast.world.trackedUnits.add(result);
      if (castRooted && name === 'TimerStart' && args[0]) rootedTimers.add(args[0]._id);
      if (castStart === null || !EFFECT_NATIVE.test(name)) return;
      if (!castRooted && !involvesTracked(args)) return;
      events.push({ t: Math.round((scheduler.now() - castStart) * 1000) / 1000, fn: jassCaller(transpiledPath), native: name, args: args.map(label) });
    },
  });
  const mod = await loadRunnerModule(transpiledPath);
  const runner = mod.createMapRunner(rt);
  rt.attachRunner(runner);
  const st = rt.getState();
  const errors = [];
  const run = (tag, fn) => {
    try { runner.resetOps(); fn(); } catch (e) { errors.push({ at: tag, error: e.message }); }
  };

  run('main', () => runner.funcs.main());
  scheduler.advanceTo(warmup, (tm, cb) => run(`init-timer:${cb.name}`, cb));

  // Spawn caster and targets, then fire the spell events.
  const w = cast.world;
  const N = rt._fn('Player');
  w.caster = rt._fn('CreateUnit')(N(opts.casterPlayer ?? 0), opts.casterType ? [...opts.casterType].reduce((n, c) => (n << 8) | c.charCodeAt(0), 0) : 0x48303030, 0, 0, 0);
  w.caster.hero = true;
  w.caster.abilities.set(abilityId | 0, level);
  for (let i = 0; i < targets; i++) {
    const ang = (i / Math.max(targets, 1)) * Math.PI * 2;
    const [x, y] = opts.targetPositions?.[i] ?? [Math.cos(ang) * distance, Math.sin(ang) * distance];
    w.targets.push(rt._fn('CreateUnit')(N(opts.targetPlayer ?? 12), 0x6E303030, x, y, 180));
  }
  w.spell = { abilityId: abilityId | 0, x: w.targets[0]?.x ?? distance, y: w.targets[0]?.y ?? 0, eventId: 0, orderId: 0 };
  if (opts.attackEvent) w.attackTarget = w.targets[0];
  if (opts.prepare) run('prepare', () => opts.prepare(prepareContext(rt, runner, w, level, ability, opts.renames)));
  castStart = scheduler.now();
  castRooted = true;

  const fired = [];
  if (opts.call) {
    const ctx = prepareContext(rt, runner, w, level, ability, opts.renames);
    run(`call:${opts.call.fn}`, () => ctx.fn(opts.call.fn)(...opts.call.args.map(a => resolveCallArg(a, w, ctx))));
    fired.push({ phase: 'CALL', fn: opts.call.fn });
  }
  for (const phase of opts.call ? [] : SPELL_PHASES) {
    const ev = rt._g(`EVENT_PLAYER_UNIT_SPELL_${phase}`);
    const evUnit = rt._g(`EVENT_UNIT_SPELL_${phase}`);
    const evNumber = SPELL_EVENT_BASE + SPELL_PHASES.indexOf(phase);
    w.spell.eventId = ev;
    const matching = st.triggers.filter(tr => tr.events.some(e => e.event === ev || e.event === evUnit || e.event === evNumber));
    for (const tr of matching) {
      run(`trigger:${phase}`, () => {
        if (rt._fn('TriggerEvaluate')(tr)) rt._fn('TriggerExecute')(tr);
      });
    }
    if (matching.length) fired.push({ phase, triggers: matching.length });
  }

  // Timers started from cast code stay cast-rooted; global loops are logged only when they touch tracked units.
  scheduler.advanceTo(castStart + seconds, (tm, cb) => {
    castRooted = rootedTimers.has(tm._id);
    run(`timer:${cb.name}`, cb);
    castRooted = false;
  });

  return {
    ability,
    abilityName: catalog.get(ability)?.name ?? null,
    level,
    seconds,
    firedPhases: fired,
    events,
    statBase: opts.statBase ?? null,
    rng: opts.world?.rng ?? 'max',
    damage: summarizeDamage(events, opts.statBase),
    lifeLost: Object.fromEntries([['caster', w.caster], ...w.targets.map((t, i) => [`target${i + 1}`, t])].map(([k, u]) => [k, Math.round((u.state[1] - u.state[0]) * 1000) / 1000])),
    sleeps: w.sleeps || 0,
    errors: errors.slice(0, 50),
    errorCount: errors.length,
    missingNatives: Object.fromEntries([...st.missingNatives].sort((a, b) => b[1] - a[1]).slice(0, 30)),
  };
}

/**
 * Damage per target: total, hits, and the distinct per-hit amounts.
 * With `statBase` (the attack stat the adapter gave the caster), each amount is also
 * shown as a coefficient: amount / statBase.
 */
export function summarizeDamage(events, statBase = null) {
  const out = {};
  for (const e of events) {
    if (!/^UnitDamage(Target|Point)/.test(e.native)) continue;
    const tgt = e.native === 'UnitDamageTarget' ? e.args[1] : 'area';
    const amount = e.native === 'UnitDamageTarget' ? Number(e.args[2]) : Number(e.args[3]);
    const s = (out[tgt] ||= { total: 0, hits: 0, amounts: [], firstAt: e.t, lastAt: e.t, damageType: e.args[6] ?? null });
    s.total = Math.round((s.total + (amount || 0)) * 1000) / 1000;
    s.hits++;
    if (!s.amounts.includes(amount)) s.amounts.push(amount);
    s.lastAt = e.t;
  }
  if (statBase) for (const s of Object.values(out)) s.coefficients = s.amounts.map(a => Math.round((a / statBase) * 10000) / 10000);
  return out;
}

/** Plain-text timeline. */
export function formatTrace(trace) {
  const lines = [`# ${trace.ability} ${trace.abilityName ?? ''} level ${trace.level}, ${trace.seconds}s`];
  lines.push(`phases: ${trace.firedPhases.map(p => `${p.phase}x${p.triggers}`).join(', ') || 'none matched'}`);
  for (const e of trace.events) lines.push(`[${e.t.toFixed(3)}] ${e.fn ?? '?'}: ${e.native}(${e.args.join(', ')})`);
  lines.push('', `damage: ${JSON.stringify(trace.damage)}`, `life lost: ${JSON.stringify(trace.lifeLost)}`);
  if (trace.statBase) lines.push(`caster attack stat = ${trace.statBase}; coefficient = amount / ${trace.statBase}; rng = ${trace.rng}`);
  if (trace.sleeps) lines.push(`warning: ${trace.sleeps} TriggerSleepAction/PolledWait calls were not suspended`);
  if (trace.errorCount) lines.push(`errors: ${trace.errorCount} (first: ${trace.errors[0].at}: ${trace.errors[0].error})`);
  return lines.join('\n');
}
