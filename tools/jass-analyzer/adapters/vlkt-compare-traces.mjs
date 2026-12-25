/**
 * Compare cast traces with the ported skill data (game/Content/skills.json).
 * For each traced spell with damage: the traced per-hit coefficients at level L
 * against `statScale + statScalePerLevel * L` of the ported effects, and the hit
 * count on target1 against `waves`. Targets are non-boss creeps, so `nonBossDamageMult`
 * is applied as an alternative expected value.
 *
 *   node tools/jass-analyzer/adapters/vlkt-compare-traces.mjs [--levels 1,5] [--out <report.json>]
 * Needs traces from: cli.mjs trace --adapter vlkt --all-spells --level <L>
 */
import fs from 'fs';
import {STAT_BASE} from './vlkt-adapter.mjs';

const ROOT = 'E:/VoLamKyTruyen';
/** Hero Str + Agi + Int in the cast world (100 each) plus Thân pháp BH (unset, 0). */
const TRACE_POTENTIAL_SUM = 300;
const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => (a.startsWith('--') ? [...acc, [a.slice(2), all[i + 1]]] : acc), []));
const levels = String(args.levels || '1,5').split(',').map(Number);
const out = args.out || `${ROOT}/data/raw/cast-traces/compare-skills.json`;

/** abilityId -> Vietnamese skill name, from the sect roster dump. */
function abilityNames() {
  const map = new Map();
  (function walk(o) {
    if (Array.isArray(o)) o.forEach(walk);
    else if (o && typeof o === 'object') {
      if (o.abilityId && o.name) map.set(o.abilityId, o.name);
      else Object.values(o).forEach(walk);
    }
  })(JSON.parse(fs.readFileSync(`${ROOT}/data/raw/skill-sources.json`, 'utf8')));
  return map;
}

const near = (a, b) => Math.abs(a - b) <= 1e-3 * Math.max(1, Math.abs(b));

const names = abilityNames();
const skills = new Map(JSON.parse(fs.readFileSync(`${ROOT}/game/Content/skills.json`, 'utf8')).map(s => [s.name, s]));
const rows = [];
for (const L of levels) {
  const index = JSON.parse(fs.readFileSync(`${ROOT}/data/raw/cast-traces/index-L${L}.json`, 'utf8'));
  for (const entry of index.filter(i => i.damageTotal > 0)) {
    const trace = JSON.parse(fs.readFileSync(`${ROOT}/data/raw/cast-traces/${entry.code}-L${L}.json`, 'utf8'));
    const skill = skills.get(names.get(entry.code));
    const traced = entry.coefficients;
    const t1 = trace.damage.target1;
    const row = { level: L, code: entry.code, skillId: skill?.id ?? null, name: names.get(entry.code) ?? entry.name, traced, tracedHitsTarget1: t1?.hits ?? 0 };
    if (!skill) { rows.push({ ...row, status: 'not-ported' }); continue; }
    const effects = (skill.effects || []).filter(e => e.statScale != null);
    // Multipliers the trace setup also triggers: non-boss creep targets, the missile's
    // first victim, and the all-potential bonus (trace hero: Str/Agi/Int 100, BH 0 = 300).
    const round = v => Math.round(v * 10000) / 10000;
    const expected = [...new Set(effects.flatMap(e => {
      let values = [e.statScale + (e.statScalePerLevel || 0) * L];
      // The trace divides every raw hit by attack, including GetHeroInt-based poison.
      if (e.damageKind === 'Poison' && e.dotPotentialKind === 'NoiCong')
        values = values.map(v => v * 100 / STAT_BASE);
      if (e.allPotentialBonusDivisor) {
        const bonus = Math.min(e.allPotentialBonusCap || Infinity, (TRACE_POTENTIAL_SUM / e.allPotentialBonusDivisor) * 0.01);
        values = values.map(v => v * (1 + bonus));
      }
      for (const m of [e.nonBossDamageMult, e.firstTargetDamageMult]) if (m && m !== 1) values = [...values, ...values.map(v => v * m)];
      return values.map(round);
    }))];
    const waves = effects.map(e => e.waves || e.hits || 1);
    const coefOk = expected.length > 0 && traced.some(c => expected.some(x => near(c, x)));
    row.expected = expected;
    row.expectedWaves = waves;
    row.status = !expected.length ? 'no-statScale-in-port' : coefOk ? 'match' : 'mismatch';
    row.wavesMatch = waves.includes(row.tracedHitsTarget1);
    rows.push(row);
  }
}
fs.writeFileSync(out, JSON.stringify(rows, null, 1), 'utf8');
const count = s => rows.filter(r => r.status === s).length;
console.log(`rows ${rows.length}: match ${count('match')}, mismatch ${count('mismatch')}, no-statScale-in-port ${count('no-statScale-in-port')}, not-ported ${count('not-ported')}; waves match ${rows.filter(r => r.wavesMatch).length}`);
for (const r of rows.filter(r => r.status === 'mismatch')) console.log(`L${r.level} ${r.code} ${r.skillId} ${r.name}: traced ${r.traced.join('/')} vs port ${r.expected.join('/')}`);
console.log(`-> ${out}`);
