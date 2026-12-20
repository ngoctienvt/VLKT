/**
 * Record the standard JASS trace of ported boss functions as fixtures for the Core parity test
 * (game/Core.Tests/BossTraceParityTests.cs), so a new port is checked by adding one entry.
 *
 *   node tools/jass-analyzer/adapters/vlkt-boss-trace-fixtures.mjs zOf zgw     (add or update)
 *   node tools/jass-analyzer/adapters/vlkt-boss-trace-fixtures.mjs --refresh   (re-trace every entry)
 *
 * Only functions with a definition in tools/extract/data/mob-skill-functions are accepted.
 * Functions that call GetRandom* are refused: the trace takes the upper bound, Core rolls dice.
 */
import fs from 'fs';
import { parseJass, buildCallGraph } from '../jass-source-model.mjs';
import { functionClosure } from '../function-closure-fingerprint.mjs';
import { createTracer } from '../cast-trace-cli.mjs';
import { traceBossFunction, BOSS_SCENARIO } from './vlkt-boss-trace-summary.mjs';
import { loadMobSkillFunctions } from '../../extract/src/mob-skill-functions-loader.mjs';

const ROOT = 'E:/VoLamKyTruyen';
const FIXTURE = `${ROOT}/game/Core.Tests/Fixtures/boss-trace-parity.json`;
const NAMED = `${ROOT}/data/raw/war3map.named.j`;
const INVENTORY = `${ROOT}/data/raw/boss-skill-functions.json`;

function usesRandom(fn, model, graph) {
  return functionClosure(fn, model, graph).own
    .some(n => [...(graph.natives.get(n) || [])].some(x => /^GetRandom/.test(x)));
}

async function main() {
  const argv = process.argv.slice(2);
  const fixture = fs.existsSync(FIXTURE) ? JSON.parse(fs.readFileSync(FIXTURE, 'utf8')) : { scenario: BOSS_SCENARIO, functions: [] };
  const names = argv.includes('--refresh') ? fixture.functions.map(f => f.fn) : argv.filter(a => !a.startsWith('--'));
  if (!names.length) throw new Error('give function names or --refresh');
  const specs = loadMobSkillFunctions();
  const inventory = JSON.parse(fs.readFileSync(INVENTORY, 'utf8')).list;
  const model = parseJass(fs.readFileSync(NAMED, 'utf8'));
  const graph = buildCallGraph(model);
  const { trace } = await createTracer({ adapter: 'vlkt' });
  for (const fn of names) {
    if (!Object.hasOwn(specs, fn)) throw new Error(`${fn}: no definition in mob-skill-functions yet`);
    if (usesRandom(fn, model, graph)) throw new Error(`${fn}: uses GetRandom*, write a dedicated test instead`);
    const entry = inventory.find(e => e.fn === fn);
    if (!entry) throw new Error(`${fn}: not in boss-skill-functions.json`);
    const { summary, result } = await traceBossFunction(trace, entry);
    if (result.errorCount) throw new Error(`${fn}: trace errors ${JSON.stringify(result.errors.slice(0, 2))}`);
    const use = entry.uses[0];
    const row = {
      fn, unitId: use.unitId, slot: use.slot, feCoef: use.feCoef,
      hits: Object.fromEntries(Object.entries(summary.hits).map(([u, hs]) => [u, hs.map(h => [h.t, h.coef])])),
      moves: Object.fromEntries(Object.entries(summary.moves).map(([u, m]) => [u, [m.x, m.y]])),
    };
    fixture.functions = [...fixture.functions.filter(f => f.fn !== fn), row].sort((a, b) => a.fn.localeCompare(b.fn));
    const total = Object.values(row.hits).reduce((n, h) => n + h.length, 0);
    console.log(`${fn}: ${total} hits on ${Object.keys(row.hits).length} targets, moves ${Object.keys(row.moves).join(',') || '-'}`);
  }
  fixture.scenario = BOSS_SCENARIO;
  fs.writeFileSync(FIXTURE, `${JSON.stringify(fixture, null, 1)}\n`, 'utf8');
  console.log(`-> ${FIXTURE}`);
}

main().catch(e => { console.error(e.message); process.exit(1); });
