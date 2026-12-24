/**
 * Tests for the map-agnostic JASS analyzer: renaming passes and cast tracing.
 * Run: node --test tools/jass-analyzer/jass-analyzer.test.mjs
 */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'fs';
import os from 'os';
import path from 'path';
import { fileURLToPath } from 'url';
import { analyzeJassSemantics } from './analyze-jass-semantics.mjs';
import { applyRenames, renameLine } from './jass-identifier-rename.mjs';
import { parseJass, stripComment, rawcodeOfLiteral } from './jass-source-model.mjs';
import { nameSlug } from './object-name-catalog.mjs';
import { createTimerScheduler } from './timer-scheduler.mjs';
import { traceSpellCast } from './cast-trace.mjs';
import { createCastWorld } from './cast-world-natives.mjs';
import { transpileJass } from '../script-analysis/jass-transpile.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const FIXTURE = fs.readFileSync(path.join(here, 'test-fixtures', 'obfuscated-spell-map.j'), 'utf8');
const CATALOG = new Map([['A001', { name: 'Fire Wave', kind: 'ability' }]]);
const analyzed = analyzeJassSemantics(FIXTURE, { catalog: CATALOG });
const renamed = old => analyzed.symbols.renames[old]?.name;

test('rawcode globals are named from object data, hex rawcodes included', () => {
  assert.equal(renamed('Qa'), 'ABIL_A001_FireWave');
  assert.equal(renamed('Zg'), 'RAW_A002');
  assert.equal(renamed('FA'), undefined, 'plain integer global keeps its name');
});

test('exact native wrappers and small helpers', () => {
  assert.equal(renamed('Wd'), 'w_UnitDamageTarget');
  assert.equal(renamed('Hx'), 'h_UnitAddAbility');
  assert.equal(renamed('main'), undefined, 'engine entry point is never renamed, even when it looks like a wrapper');
});

test('spell condition, handler, registrar and owned timer callback', () => {
  assert.equal(renamed('Cn'), 'sk_A001_FireWave_cond');
  assert.equal(renamed('Hc'), 'sk_A001_FireWave_onEffect');
  assert.equal(renamed('Qd'), 'sk_A001_FireWave_register');
  assert.equal(renamed('Tk'), 'sk_A001_FireWave_timer1');
  assert.deepEqual(Object.keys(analyzed.symbols.spells), ['A001']);
});

test('flattened struct is rebuilt with allocator, free list and typed fields', () => {
  assert.equal(renamed('Al'), 'sk_A001_FireWave_Data_alloc');
  assert.equal(renamed('Fr'), 'sk_A001_FireWave_Data_free');
  assert.equal(renamed('Kz'), 'sk_A001_FireWave_Data_freeHead');
  assert.equal(renamed('Kr'), 'sk_A001_FireWave_Data_recycle');
  assert.equal(renamed('Kc'), 'sk_A001_FireWave_Data_count');
  assert.equal(renamed('Ku'), 'sk_A001_FireWave_Data_f1_unit');
  assert.equal(renamed('Kt'), 'sk_A001_FireWave_Data_f2_unit');
  assert.equal(renamed('Kn'), 'sk_A001_FireWave_Data_f3_integer');
  assert.equal(renamed('Km'), 'sk_A001_FireWave_Data_f4_timer');
  assert.equal(renamed('Ix'), undefined, 'array indexed only by a literal is not a field');
});

test('output keeps literals and comments intact and renames ExecuteFunc targets', () => {
  const out = analyzed.output;
  assert.match(out, /set Ix\[\$FA\]=FA/);
  assert.match(out, /'A001'\/\*Fire Wave\*\//);
  assert.match(out, /call ExecuteFunc\("sk_A001_FireWave_register"\)/);
  assert.match(out, /function sk_A001_FireWave_cond takes nothing returns boolean \/\/ was Cn/);
});

test('renamed output parses to the same shape', () => {
  const before = parseJass(FIXTURE);
  const after = parseJass(analyzed.output);
  assert.equal(after.functions.size, before.functions.size);
  assert.equal(after.globals.size, before.globals.size);
});

test('rename helpers', () => {
  const r = new Map([['ab', 'X'], ['F', 'G']]);
  assert.equal(renameLine('set ab=$F+ab+"ab"//ab', r), 'set X=$F+X+"ab"//ab');
  assert.equal(renameLine('call ExecuteFunc("ab")', r, new Set(['ab'])), 'call ExecuteFunc("X")');
  assert.equal(applyRenames('function ab takes nothing returns nothing', r), 'function X takes nothing returns nothing // was ab');
  assert.equal(stripComment("set a='b/*c'/*d*/+1//e"), "set a='b/*c'+1");
  assert.equal(rawcodeOfLiteral('$41303032'), 'A002');
  assert.equal(rawcodeOfLiteral('$00000010'), null);
  assert.equal(nameSlug('NDTH08_Âm Tà Hấp Hồn Khí đ'), 'NDTH08AmTaHapHonKhiD');
});

test('timer scheduler fires periodic timers in time order', () => {
  const s = createTimerScheduler();
  const fired = [];
  const a = { _id: 1 };
  const b = { _id: 2 };
  s.natives.TimerStart(a, 1, true, function ta() { fired.push(`a@${s.now()}`); });
  s.natives.TimerStart(b, 1.5, false, function tb() { fired.push(`b@${s.now()}`); });
  s.advanceTo(3, (tm, cb) => cb());
  assert.deepEqual(fired, ['a@1', 'b@1.5', 'a@2', 'a@3']);
  s.natives.PauseTimer(a);
  s.advanceTo(5, (tm, cb) => cb());
  assert.equal(fired.length, 4);
});

test('cast trace: 3 ticks of 50 x level damage, one per second', async () => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'jass-analyzer-'));
  const file = path.join(dir, 'fixture.transpiled.mjs');
  const source = analyzed.output.split(/\r?\n/).map(stripComment).join('\n');
  fs.writeFileSync(file, transpileJass(source).code, 'utf8');
  for (const level of [1, 2]) {
    const trace = await traceSpellCast({ transpiledPath: file, ability: 'A001', level, seconds: 5, catalog: CATALOG });
    assert.equal(trace.errorCount, 0, JSON.stringify(trace.errors));
    const d = trace.damage.target1;
    assert.equal(d.hits, 3);
    assert.equal(d.total, 150 * level);
    assert.deepEqual(d.amounts, [50 * level]);
    assert.equal(d.firstAt, 1);
    assert.equal(d.lastAt, 3);
    assert.equal(d.damageType, 'DAMAGE_TYPE_NORMAL');
    const hit = trace.events.find(e => e.native === 'UnitDamageTarget');
    assert.equal(hit.fn, 'w_UnitDamageTarget');
    assert.deepEqual(hit.args.slice(0, 2), ['caster', 'target1']);
  }

  // Adapter hook: original names resolve onto the renamed source; coefficients use statBase.
  const renames = new Map(Object.entries(analyzed.symbols.renames).map(([old, r]) => [old, r.name]));
  let seen = null;
  const trace = await traceSpellCast({
    transpiledPath: file, ability: 'A001', level: 1, seconds: 5, catalog: CATALOG, renames, statBase: 25,
    prepare: ctx => { seen = { qa: ctx.global('Qa'), wrapper: typeof ctx.fn('Wd'), ability: ctx.ability, level: ctx.level }; },
  });
  assert.deepEqual(seen, { qa: 0x41303031, wrapper: 'function', ability: 'A001', level: 1 });
  assert.deepEqual(trace.damage.target1.coefficients, [2]);
  assert.equal(trace.lifeLost.target1, 150);
  const failing = await traceSpellCast({ transpiledPath: file, ability: 'A001', seconds: 1, prepare: ctx => ctx.global('NoSuchGlobal') });
  assert.match(failing.errors[0].error, /no JASS global NoSuchGlobal/);

  // Direct call (boss skills reached from AI code): original name, unit and number arguments.
  const called = await traceSpellCast({
    transpiledPath: file, seconds: 1, renames, call: { fn: 'Wd', args: ['caster', 'target1', '75'] },
    casterPlayer: 12, targetPlayer: 0,
  });
  assert.equal(called.errorCount, 0, JSON.stringify(called.errors));
  assert.deepEqual(called.firedPhases, [{ phase: 'CALL', fn: 'Wd' }]);
  assert.deepEqual(called.damage.target1.amounts, [75]);
  assert.equal(called.damage.target1.firstAt, 0);
  const badArg = await traceSpellCast({ transpiledPath: file, seconds: 1, renames, call: { fn: 'Wd', args: ['caster', 'target9', '1'] } });
  assert.match(badArg.errors[0].error, /no target9/);
  // JASS literals pass through as values, not as names of globals.
  const literals = await traceSpellCast({ transpiledPath: file, seconds: 1, renames, call: { fn: 'Wd', args: ['caster', 'null', 'true'] } });
  assert.ok(literals.errors.every(e => !/no JASS global/.test(e.error)), JSON.stringify(literals.errors));
  fs.rmSync(dir, { recursive: true, force: true });
});

test('cast world: rng modes and base damage', () => {
  const api = { natives: { GetRandomReal: () => 0.5, GetRandomInt: () => 7, CreateUnit: () => ({ _id: 1, _kind: 'unit' }) }, extGlobals: new Map(), units: [], players: [] };
  const max = createCastWorld(api, { baseDamage: 1000 });
  assert.equal(max.natives.GetRandomReal(0, 100), 100, 'default max: `GetRandomReal(0,100)<=chance` never procs');
  assert.equal(max.natives.GetRandomInt(1, 6), 6);
  assert.equal(max.natives.BlzGetUnitBaseDamage(max.natives.CreateUnit()), 1000);
  assert.equal(createCastWorld(api, { rng: 'min' }).natives.GetRandomReal(0, 100), 0);
  assert.equal(createCastWorld(api, { rng: 'seeded' }).natives.GetRandomReal(0, 100), 0.5);
  // A function supplies the randomness itself.
  const own = createCastWorld(api, { rng: () => 0.25 }).natives;
  assert.equal(own.GetRandomReal(-100, 100), -50);
  assert.equal(own.GetRandomInt(1, 8), 3);
  // Open flat field: item pathing probes land where placed and every point is walkable.
  const item = { x: 0, y: 0 };
  max.natives.SetItemPosition(item, 350, -20);
  assert.deepEqual([max.natives.GetItemX(item), max.natives.GetItemY(item)], [350, -20]);
  assert.equal(max.natives.IsTerrainPathable(350, -20, 0), false);
});

test('function closure follows timer callbacks; fingerprint similarity', async () => {
  const { functionClosure, closureFingerprint, closureSource, similarity } = await import('./function-closure-fingerprint.mjs');
  const { buildCallGraph } = await import('./jass-source-model.mjs');
  const model = parseJass(FIXTURE);
  const graph = buildCallGraph(model);
  const c = functionClosure('Hc', model, graph, { sharedCallers: 4 });
  assert.equal(c.own[0], 'Hc');
  assert.ok(c.own.includes('Tk'), 'timer callback passed as `function Tk` belongs to the closure');
  assert.ok(c.own.includes('Wd') && c.own.includes('Al') && c.own.includes('Fr'));
  const capped = functionClosure('Hc', model, graph, { sharedCallers: 0 });
  assert.deepEqual(capped.own, ['Hc'], 'helpers with more callers than allowed are listed as shared');
  assert.ok(capped.shared.includes('Tk'));
  const fp = closureFingerprint(c, model, graph);
  assert.ok(fp.has('n:TimerStart') && fp.has('#:50') && fp.has('#:3'));
  assert.equal(similarity(fp, fp), 1);
  assert.equal(similarity(fp, new Set(['n:Other'])), 0);
  const src = closureSource(c, model, FIXTURE.split(/\r?\n/));
  assert.match(src.own, /^function Hc takes nothing returns boolean/);
  assert.match(src.own, /function Tk takes nothing returns nothing[\s\S]*endfunction/);
});

test('boss call arguments come from the dispatcher parameter names', async () => {
  const { bossCallArgs, summarizeBossTrace } = await import('./adapters/vlkt-boss-trace-summary.mjs');
  assert.deepEqual(bossCallArgs('unit lA,real FE,real c7,real cZ'), { args: ['caster', '1000', 'target1.x', 'target1.y'], unknown: [] });
  assert.deepEqual(bossCallArgs('unit lA,real FE,unit BL,real cS'), { args: ['caster', '1000', 'target1', '0'], unknown: [] });
  assert.deepEqual(bossCallArgs('unit lA,real FE,integer kk'), { args: ['caster', '1000', '0'], unknown: ['integer kk'] });
  const s = summarizeBossTrace({ errors: [], events: [
    { t: 0.25, native: 'UnitDamageTarget', args: ['caster', 'target1', 500] },
    { t: 0.3, native: 'SetUnitX', args: ['target1', 550] },
    { t: 0.3, native: 'SetUnitY', args: ['target1', 0] },
    { t: 0, native: 'TimerStart', args: ['timer#1', 0.3, true, 'function eBo57'] },
  ] });
  assert.deepEqual(s.hits, { target1: [{ t: 0.25, coef: 0.5 }] });
  assert.deepEqual(s.moves.target1, { x: 550, y: 0, lastAt: 0.3 });
  assert.deepEqual(s.timers, { 'eBo57 every 0.3s': 1 });
});
