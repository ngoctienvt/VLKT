// Records what the original JASS does for hero skills, as the fixture of HeroTraceParityTests.
// Usage: node tools/jass-analyzer/adapters/vlkt-hero-trace-fixtures.mjs [<skill id> ...]
// Without ids it re-records every skill already in the fixture. Other skills in the file are kept.
//
// Scenario (the C# test repeats it): caster at the origin with 1000 attack and all four stats 100, aim point
// (320, 240) wc3, no random proc or crit. "single": one enemy on the aim point. "grid": 187 more enemies around it.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createTracer} from '../cast-trace-cli.mjs';
import {prepareCast} from './vlkt-adapter.mjs';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
process.chdir(ROOT);
const OUT = 'game/Core.Tests/Fixtures/hero-trace-parity.json';
const AIM = [320, 240];
const ATTACK = 1000;
const SECONDS = 24;

// Skills whose spell event only opens a combo or a dash: call the function that deals the damage.
const DIRECT = {FkxC: 'znm', Cq5z: 'zdE', DAzq: 'zFO', A02B: 'zoi', AADK: 'zm2', NH8v: 'zOa', A01S: 'zm3',
  JdVU: 'zd0', IIKf: 'zBx', LpGp: 'zo9', LJWI: 'zm4', A02Z: 'zEN'};

export function gridPositions() {
  const grid = [AIM];
  for (const [row, y] of [-300, -100, 0, 45, 95, 150, 210, 280, 360, 450, 560].entries())
    for (let x = -600; x <= 1000; x += 100) grid.push([x + 7 * row - 31, y + 3]);
  return grid;
}

function abilityCodes() {
  const sects = JSON.parse(fs.readFileSync('data/raw/skill-sources.json', 'utf8')).sects;
  const dir = 'tools/extract/data/skill-overrides', codes = {};
  for (const file of fs.readdirSync(dir).filter(f => f.endsWith('.json'))) {
    const o = JSON.parse(fs.readFileSync(path.join(dir, file), 'utf8'));
    for (const slot of sects.find(s => s.prefix === o.prefix)?.slots ?? [])
      codes[`${o.idPrefix ?? o.sectId}_${String(slot.slot).padStart(2, '0')}`] = slot.abilityId;
  }
  return codes;
}

function prepare(ctx, id) {
  prepareCast(ctx);
  // z8c checks the creep's âm ability. The two Võ Tông procs start on an attack event.
  if (id === 'nga_my_03')
    for (const t of ctx.targets) t.abilities.set(Buffer.from('ZNqk').readInt32BE(), 1);
  const lk = ctx.fn('VvB')(ctx.caster);
  ctx.global('SdB')[lk - 1] = AIM[0]; ctx.global('SdO')[lk - 1] = AIM[1];
  ctx.caster.face = Math.atan2(AIM[1], AIM[0]) * 180 / Math.PI;
  ctx.global('cE')[lk] = ctx.caster;
  ctx.global('Sne')[lk] = 10;                                               // rage orbs
  for (const flag of ['SqV', 'VzQ', 'SvK', 'Sod']) ctx.global(flag)[lk] = true;   // combo windows
  for (const ammo of ['bI', 'br', 'bv', 'bM']) ctx.global(ammo)[lk] = 1000;
  ctx.global('KW')[lk - 1] = id.startsWith('duong_gia');                    // mounted
}

async function record(tracer, positions, id, code) {
  const swing = {BRDy: 'jV7hs', A01O: 'yWt4a'}[code];
  const call = swing ? {fn: swing, args: []} : DIRECT[code] ? {fn: DIRECT[code], args: ['caster', code === 'JdVU' ? 1 : 0, 'target1']} : null;
  const r = await tracer.trace(code, call, {attackEvent: !!swing, targetPositions: positions, prepare: ctx => prepare(ctx, id)});
  if (r.errors.length) throw new Error(`${id}: ${r.errors[0].error}`);
  const hits = {};
  for (const e of r.events) {
    const target = e.native === 'UnitDamageTarget' && /^target(\d+)$/.exec(String(e.args[1]));
    if (!target) continue;
    const list = hits[target[1] - 1] ??= [], share = Number(e.args[2]) / ATTACK, last = list.at(-1);
    if (last && Math.abs(last[0] - e.t) < 0.004) last[1] = +(last[1] + share).toFixed(5);
    else list.push([e.t, +share.toFixed(5)]);
  }
  return hits;
}

async function main() {
  const fixture = fs.existsSync(OUT) ? JSON.parse(fs.readFileSync(OUT, 'utf8')) : {skills: {}};
  const ids = process.argv.length > 2 ? process.argv.slice(2) : Object.keys(fixture.skills);
  const codes = abilityCodes(), grid = gridPositions();
  const tracer = (level, positions) => createTracer({adapter: 'vlkt', level, seconds: SECONDS, targets: positions.length, distance: 400});
  const [low, high, wide] = [await tracer(1, [AIM]), await tracer(10, [AIM]), await tracer(1, grid)];
  for (const id of ids) {
    if (!codes[id]) throw new Error(`Unknown skill ${id}`);
    const all = await record(wide, grid, id, codes[id]);
    fixture.skills[id] = {
      code: codes[id],
      l1: (await record(low, [AIM], id, codes[id]))[0] ?? [],
      l10: (await record(high, [AIM], id, codes[id]))[0] ?? [],
      // These three trap echoes have no victim at the aim point. Check the poison clock on the grid.
      ...(['A3CL', 'LoJm', 'H5Ex'].includes(codes[id])
        ? {gridFirst: Math.min(...Object.values(all).map(h => h[0][0]))} : {}),
      gridEnd: Math.max(0, ...Object.values(all).flat().map(h => h[0])),
      gridStruck: Object.keys(all).map(Number).sort((a, b) => a - b),
    };
  }
  fixture.aim = AIM;
  fixture.grid = grid;
  fixture.skills = Object.fromEntries(Object.entries(fixture.skills).sort(([a], [b]) => a < b ? -1 : 1));
  const rows = Object.entries(fixture.skills).map(([id, s]) => `    ${JSON.stringify(id)}: ${JSON.stringify(s)}`);
  fs.writeFileSync(OUT, `{\n  "aim": ${JSON.stringify(fixture.aim)},\n  "grid": ${JSON.stringify(grid)},\n  "skills": {\n${rows.join(',\n')}\n  }\n}\n`);
  console.log(`${ids.length} recorded, ${rows.length} in ${OUT}`);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) await main();
