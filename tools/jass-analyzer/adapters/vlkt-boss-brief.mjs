/**
 * Porting brief for VLKT boss skill functions that have no definition yet.
 *
 *   node tools/jass-analyzer/adapters/vlkt-boss-brief.mjs zlu zgX      (named functions)
 *   node tools/jass-analyzer/adapters/vlkt-boss-brief.mjs --all        (every unported function)
 *
 * Each brief (data/raw/boss-briefs/<fn>-<hex>.md) holds what an agent needs to write the definition:
 * who uses the function, its own code with timer callbacks (renamed source), control calls, the
 * standard trace summary (vlkt-boss-trace-summary.mjs) and the most similar ported functions with
 * their definitions. index.json groups the functions by shared helper so a family is ported once.
 */
import fs from 'fs';
import path from 'path';
import { parseJass, buildCallGraph } from '../jass-source-model.mjs';
import { functionClosure, closureFingerprint, closureSource, similarity } from '../function-closure-fingerprint.mjs';
import { createTracer } from '../cast-trace-cli.mjs';
import { traceBossFunction, BOSS_SCENARIO } from './vlkt-boss-trace-summary.mjs';
import { loadMobSkillFunctions, encodedName } from '../../extract/src/mob-skill-functions-loader.mjs';

const ROOT = 'E:/VoLamKyTruyen';
const NAMED = `${ROOT}/data/raw/war3map.named.j`;
const SYMBOLS = `${ROOT}/data/raw/war3map.named.symbols.json`;
const INVENTORY = `${ROOT}/data/raw/boss-skill-functions.json`;
const FUNCTION_DIR = `${ROOT}/tools/extract/data/mob-skill-functions`;
const OUT_DIR = `${ROOT}/data/raw/boss-briefs`;
const FAMILY_MAX_CALLERS = 12;
const CONTROL = /\b(VrK|zzQ|zzj|zz5|zzT|zzh|zzs|zzy|zL6|zzk|Ven)\s*\(/;

function loadContext() {
  const text = fs.readFileSync(NAMED, 'utf8');
  const rawLines = text.split(/\r?\n/);
  const model = parseJass(text);
  const graph = buildCallGraph(model);
  const renames = JSON.parse(fs.readFileSync(SYMBOLS, 'utf8')).renames;
  const named = n => renames[n]?.name ?? n;
  const inventory = JSON.parse(fs.readFileSync(INVENTORY, 'utf8')).list;
  const specs = loadMobSkillFunctions();
  return { rawLines, model, graph, named, inventory, specs };
}

function describe(ctx, entry) {
  const root = ctx.named(entry.fn);
  const closure = functionClosure(root, ctx.model, ctx.graph);
  return { entry, closure, fingerprint: closureFingerprint(closure, ctx.model, ctx.graph) };
}

function mostSimilar(target, ported, n = 3) {
  return ported
    .filter(p => p.entry.fn !== target.entry.fn)
    .map(p => ({ fn: p.entry.fn, score: Math.round(similarity(target.fingerprint, p.fingerprint) * 100) / 100 }))
    .sort((a, b) => b.score - a.score)
    .slice(0, n);
}

function definitionText(fn) {
  const file = path.join(FUNCTION_DIR, encodedName(fn));
  const text = fs.existsSync(file) ? JSON.stringify(JSON.parse(fs.readFileSync(file, 'utf8'))) : '(missing)';
  return text.length > 2500 ? `${text.slice(0, 2500)} …(cut)` : text;
}

/** Scalar globals with an initial value that the closure reads (step sizes, models, timer periods). */
function constantsUsed(ctx, source) {
  const names = new Set(source.replace(/"(?:\\.|[^"\\])*"/g, ' ').match(/\b[A-Za-z_]\w*\b/g) || []);
  const out = [];
  for (const n of names) {
    const g = ctx.model.globals.get(n);
    if (g && !g.isArray && g.init !== null && g.init !== 'null' && !/^(Create|Player|Rect|Location)/.test(g.init)) out.push(`- ${n} = ${g.init}`);
  }
  return out.length ? out : ['- none'];
}

/** One line per hit target, then moves, models, timers and errors. */
function formatSummary(s) {
  const out = Object.entries(s.hits).map(([u, hs]) => {
    const coefs = [...new Set(hs.map(h => h.coef))].join('/');
    return `- ${u}: ${hs.length} hits, coef ${coefs}, at ${hs.map(h => h.t).join(', ')}`;
  });
  if (!out.length) out.push('- no damage on the targets');
  for (const [u, m] of Object.entries(s.moves)) out.push(`- ${u} moved to (${m.x}, ${m.y}) by ${m.lastAt}s`);
  if (s.models.length) out.push(`- models: ${s.models.join(', ')}`);
  for (const [t, n] of Object.entries(s.timers)) out.push(`- timer ${t} ×${n}`);
  for (const e of s.errors) out.push(`- error at ${e.at}: ${e.error}`);
  return out;
}

function briefMarkdown(ctx, d, similar, traced) {
  const { entry, closure } = d;
  const src = closureSource(closure, ctx.model, ctx.rawLines);
  const control = src.own.split('\n').filter(l => CONTROL.test(l)).map(l => l.trim());
  const random = closure.own.some(n => [...(ctx.graph.natives.get(n) || [])].some(x => /^GetRandom/.test(x)));
  const s = traced.summary;
  const lines = [
    `# ${entry.fn}`,
    '',
    `Params: \`${entry.params}\`. Used by: ${entry.uses.map(u => `${u.unitId} ${u.name} (${u.slot}, feCoef ${u.feCoef})`).join('; ')}.`,
    random ? '**Uses GetRandom\\***: the trace takes the upper bound; check the random parts by reading the code.' : '',
    '',
    `## Trace (FE=${BOSS_SCENARIO.fe}, targets ${BOSS_SCENARIO.distanceWc3} wc3 at ${BOSS_SCENARIO.anglesDeg.join('/')}°, call ${entry.fn}(${traced.args.join(', ')}))`,
    traced.unknown.length ? `Unmapped params set to 0/target1: ${traced.unknown.join(', ')}` : '',
    ...formatSummary(s),
    '',
    '## Constants used',
    ...constantsUsed(ctx, src.own),
    '',
    '## Control and damage calls',
    ...control.map(l => `- \`${l}\``),
    '',
    `## Code (${closure.own.length} functions; shared helpers by header only)`,
    '```jass',
    src.own,
    '```',
    ...src.sharedHeaders.map(h => `- \`${h.trim()}\``),
    '',
    '## Most similar ported functions',
    ...similar.flatMap(x => [`### ${x.fn} (score ${x.score})`, '```json', definitionText(x.fn), '```']),
  ];
  return { text: lines.filter(l => l !== null).join('\n'), random };
}

async function main() {
  const argv = process.argv.slice(2);
  const ctx = loadContext();
  const ported = ctx.inventory.filter(e => Object.hasOwn(ctx.specs, e.fn)).map(e => describe(ctx, e));
  const wanted = argv.includes('--all')
    ? ctx.inventory.filter(e => !Object.hasOwn(ctx.specs, e.fn) && !e.sectSkill).map(e => e.fn)
    : argv.filter(a => !a.startsWith('--'));
  if (!wanted.length) throw new Error('give function names or --all');
  const { trace } = await createTracer({ adapter: 'vlkt' });
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const index = [];
  for (const fn of wanted) {
    const entry = ctx.inventory.find(e => e.fn === fn);
    if (!entry) { console.error(`${fn}: not in boss-skill-functions.json`); continue; }
    const d = describe(ctx, entry);
    const similar = mostSimilar(d, ported);
    const traced = await traceBossFunction(trace, entry);
    const { text, random } = briefMarkdown(ctx, d, similar, traced);
    const file = path.join(OUT_DIR, encodedName(fn).replace(/\.json$/, '.md'));
    fs.writeFileSync(file, text, 'utf8');
    const hits = Object.values(traced.summary.hits).reduce((n, h) => n + h.length, 0);
    index.push({
      fn, slots: entry.uses.map(u => `${u.unitId}.${u.slot}`), ownFunctions: d.closure.own.length,
      // Boss-specific helpers only: map-wide utilities (VjQ, V5a, zzT...) have many more callers.
      sharedHelpers: d.closure.shared.filter(n => !/^(h_|w_)|_(alloc|free)$/.test(n) && (ctx.graph.callers.get(n)?.size ?? 0) <= FAMILY_MAX_CALLERS),
      ownHelpers: d.closure.own.slice(1),
      random, traceHits: hits, traceErrors: traced.result.errorCount, similar, brief: path.basename(file),
    });
    console.log(`${fn}\thits ${hits}\tbest ${similar[0]?.fn ?? '-'} ${similar[0]?.score ?? ''}${random ? '\trandom' : ''}`);
  }
  // Families: functions that share a helper are usually ported together.
  const families = {};
  for (const row of index) for (const h of [...row.sharedHelpers, ...row.ownHelpers]) (families[h] ??= []).push(row.fn);
  for (const row of index) delete row.ownHelpers;
  const multi = Object.fromEntries(Object.entries(families).filter(([, v]) => v.length > 1).sort((a, b) => b[1].length - a[1].length));
  if (argv.includes('--all')) fs.writeFileSync(path.join(OUT_DIR, 'index.json'), JSON.stringify({ scenario: BOSS_SCENARIO, families: multi, functions: index }, null, 1), 'utf8');
  console.log(`${index.length} briefs -> ${OUT_DIR}`);
}

main().catch(e => { console.error(e); process.exit(1); });
