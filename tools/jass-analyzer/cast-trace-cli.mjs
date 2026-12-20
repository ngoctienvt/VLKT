/**
 * `cli.mjs trace`: transpile the (renamed) JASS once, then trace spell casts.
 *
 *   node tools/jass-analyzer/cli.mjs trace --adapter vlkt --ability D6Pv [--level 3] [--seconds 10] [--targets 3]
 *   node tools/jass-analyzer/cli.mjs trace --adapter vlkt --all-spells          (every spell in the symbols file)
 *   node tools/jass-analyzer/cli.mjs trace --adapter vlkt --call zOf --args caster,1000,target1.x,target1.y --caster-type n03A
 *     (call a JASS function directly, e.g. a boss skill reached from AI code; args: numbers, caster,
 *      targetN, targetN.x, targetN.y or JASS global names)
 *   node tools/jass-analyzer/cli.mjs trace --jass war3map.named.j --transpiled out.mjs --ability A000 --out-dir traces
 * Options: --level --seconds --targets --distance --warmup (seconds of init timers before the cast)
 *          --caster-player N --target-player N (owners, default 0 and 12)
 *          --rng max|min|seeded (default max: chance rolls fail, base numbers) --setup none (skip adapter hero setup).
 * Writes <out-dir>/<code>-L<level>.json and .txt (<fn>-call.json/.txt with --call).
 */
import fs from 'fs';
import path from 'path';
import { transpileJass } from '../script-analysis/jass-transpile.mjs';
import { loadObjectNameCatalog } from './object-name-catalog.mjs';
import { traceSpellCast, formatTrace } from './cast-trace.mjs';
import { stripComment } from './jass-source-model.mjs';

async function resolveOptions(args) {
  if (!args.adapter) return { names: [], ...args };
  const mod = await import(`./adapters/${args.adapter}-adapter.mjs`);
  const d = { ...mod.traceDefaults(), prepare: mod.prepareCast, statBase: mod.STAT_BASE };
  // Trace the renamed source when it exists, so timelines show readable function names.
  const named = d.symbols.replace(/\.symbols\.json$/, '.j');
  if (fs.existsSync(named)) {
    d.jass = named;
    d.transpiled = named.replace(/\.j$/, '.transpiled.mjs');
  }
  return { ...d, ...args, names: [...d.names, ...(args.names || [])] };
}

/** Re-transpile when the JASS source is newer than the module. */
function ensureTranspiled(jassPath, outPath) {
  const stale = !fs.existsSync(outPath) || fs.statSync(outPath).mtimeMs < fs.statSync(jassPath).mtimeMs;
  if (!stale) return;
  // Inline /* */ annotations (rawcode names) are not understood by the transpiler.
  const source = fs.readFileSync(jassPath, 'utf8').split(/\r?\n/).map(stripComment).join('\n');
  const res = transpileJass(source);
  fs.writeFileSync(outPath, res.code, 'utf8');
  console.log(`transpiled ${path.basename(jassPath)} -> ${outPath}`);
}

/**
 * Resolve options once (adapter defaults, transpile, names, renames) and return a tracer.
 * `trace(code, call, extra)` runs one cast or direct call; `extra` overrides traceSpellCast options.
 */
export async function createTracer(args) {
  const opts = await resolveOptions(args);
  if (!opts.jass || !opts.transpiled) throw new Error('trace needs --jass and --transpiled (or --adapter <name>)');
  ensureTranspiled(opts.jass, opts.transpiled);
  const catalog = loadObjectNameCatalog({
    mapDir: opts['map-dir'],
    jsonFiles: opts.names.map(n => { const [file, kind] = String(n).split(/:(?=[a-z]+$)/); return { file, kind }; }),
  });
  // The adapter's prepare hook uses original JASS names; map them onto the traced (renamed) source.
  const renames = new Map();
  if (opts.prepare && opts.symbols && fs.existsSync(opts.symbols) && /named/.test(opts.jass)) {
    for (const [old, r] of Object.entries(JSON.parse(fs.readFileSync(opts.symbols, 'utf8')).renames)) renames.set(old, r.name);
  }
  const useSetup = opts.prepare && opts.setup !== 'none';
  const num = (k, d) => (opts[k] !== undefined ? Number(opts[k]) : d);
  const trace = (code, call = null, extra = {}) => traceSpellCast({
    transpiledPath: path.resolve(opts.transpiled),
    ability: code,
    call,
    casterPlayer: num('caster-player', undefined),
    targetPlayer: num('target-player', undefined),
    casterType: opts['caster-type'] ? String(opts['caster-type']) : undefined,
    level: num('level', 1),
    seconds: num('seconds', 10),
    targets: num('targets', 1),
    distance: num('distance', 200),
    warmup: num('warmup', 5),
    catalog,
    prepare: useSetup ? opts.prepare : null,
    statBase: useSetup ? opts.statBase : null,
    renames,
    world: { rng: opts.rng || 'max', baseDamage: useSetup ? opts.statBase : undefined },
    ...extra,
  });
  return { opts, trace };
}

export async function runTrace(args) {
  const { opts, trace: traceOne } = await createTracer(args);
  let codes = opts.ability ? String(opts.ability).split(',') : [];
  if (opts['all-spells']) {
    const symbols = JSON.parse(fs.readFileSync(opts.symbols, 'utf8'));
    codes = Object.keys(symbols.spells);
  }
  const call = opts.call ? { fn: String(opts.call), args: opts.args === undefined ? [] : String(opts.args).split(',') } : null;
  if (call) codes = [opts.ability ? String(opts.ability) : ''];
  if (!codes.length) throw new Error('give --ability <code[,code]>, --all-spells or --call <fn>');
  const outDir = opts['out-dir'] || 'cast-traces';
  fs.mkdirSync(outDir, { recursive: true });
  const level = Number(opts.level || 1);
  const index = [];
  for (const code of codes) {
    const trace = await traceOne(code, call);
    const base = path.join(outDir, call ? `${call.fn}-call` : `${code}-L${level}`);
    fs.writeFileSync(`${base}.json`, JSON.stringify(trace, null, 1), 'utf8');
    fs.writeFileSync(`${base}.txt`, formatTrace(trace), 'utf8');
    const total = Object.values(trace.damage).reduce((n, d) => n + d.total, 0);
    const hits = Object.values(trace.damage).reduce((n, d) => n + d.hits, 0);
    const coefficients = [...new Set(Object.values(trace.damage).flatMap(d => d.coefficients || []))];
    index.push({ code, name: trace.abilityName, events: trace.events.length, damageHits: hits, damageTotal: total, coefficients, errors: trace.errorCount });
    if (codes.length === 1) console.log(formatTrace(trace).split('\n').slice(0, 60).join('\n'));
  }
  if (codes.length > 1) {
    fs.writeFileSync(path.join(outDir, `index-L${level}.json`), JSON.stringify(index, null, 1), 'utf8');
    const withEvents = index.filter(i => i.events > 0).length;
    console.log(`${codes.length} spells traced, ${withEvents} produced effect events -> ${outDir}`);
  }
}
