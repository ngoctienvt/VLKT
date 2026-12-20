/**
 * Standard trace of one VLKT boss skill function (reached from z0X/z0K/z0C/tUknf, not a spell trigger)
 * and a compact summary of it. Used by the porting brief and by the Core parity fixtures, so both
 * describe the same scenario:
 *   boss (owner Player 12, the hostile side `cY`) at (0, 0), FE = 1000;
 *   3 hero targets (Player 0) 400 wc3 away at WC3 angles 0°, 120°, 240°;
 *   target point / direction = target1.
 */

export const BOSS_SCENARIO = { fe: 1000, distanceWc3: 400, anglesDeg: [0, 120, 240], seconds: 8, tick: 0.03125 };

/** Argument list for a boss function from its parameter names (see the dispatchers z0X/z0K/z0C). */
export function bossCallArgs(params) {
  const byName = { lA: 'caster', BL: 'target1', FE: String(BOSS_SCENARIO.fe), cS: '0', c7: 'target1.x', cZ: 'target1.y', f9: '0', fx: '0' };
  const unknown = [];
  const args = params.split(',').map(p => p.trim()).filter(Boolean).map(p => {
    const [type, name] = p.split(/\s+/);
    if (byName[name] !== undefined) return byName[name];
    unknown.push(p);
    return type === 'unit' ? 'target1' : '0';
  });
  return { args, unknown };
}

const r3 = v => Math.round(v * 1000) / 1000;

/** Hits per target, final positions of moved units, models, timers. */
export function summarizeBossTrace(trace) {
  const hits = {};
  const moves = {};
  const models = new Set();
  const timers = new Map();
  for (const e of trace.events) {
    if (/^UnitDamageTarget/.test(e.native) && e.args[0] === 'caster') {
      (hits[e.args[1]] ??= []).push({ t: r3(e.t), coef: r3(Number(e.args[2]) / BOSS_SCENARIO.fe) });
    } else if (/^SetUnit(X|Y|Position)$/.test(e.native) && /^(caster|target\d+)$/.test(e.args[0])) {
      const m = (moves[e.args[0]] ??= { x: null, y: null });
      if (e.native === 'SetUnitX') m.x = r3(e.args[1]);
      else if (e.native === 'SetUnitY') m.y = r3(e.args[1]);
      else { m.x = r3(e.args[1]); m.y = r3(e.args[2]); }
      m.lastAt = r3(e.t);
    } else if (/^AddSpecialEffect/.test(e.native)) {
      models.add(String(e.args[0]).replace(/^.*[\\/]/, ''));
    } else if (e.native === 'TimerStart') {
      const key = `${String(e.args[3]).replace(/^function /, '')} every ${e.args[1]}s${e.args[2] ? '' : ' once'}`;
      timers.set(key, (timers.get(key) || 0) + 1);
    }
  }
  return {
    hits,
    moves,
    models: [...models],
    timers: Object.fromEntries(timers),
    errors: trace.errors.slice(0, 5),
  };
}

/**
 * Trace one boss function with the standard scenario.
 * @param {(code, call, extra) => Promise<object>} trace from createTracer
 * @param {{fn: string, params: string, uses: {unitId: string}[]}} entry boss-skill-functions.json row
 */
export async function traceBossFunction(trace, entry, rename = n => n) {
  const { args, unknown } = bossCallArgs(entry.params);
  const result = await trace('', { fn: rename(entry.fn), args }, {
    casterType: entry.uses[0]?.unitId, casterPlayer: 12, targetPlayer: 0,
    targets: BOSS_SCENARIO.anglesDeg.length, distance: BOSS_SCENARIO.distanceWc3, seconds: BOSS_SCENARIO.seconds,
  });
  return { args, unknown, result, summary: summarizeBossTrace(result) };
}
