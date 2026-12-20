#!/usr/bin/env node
/**
 * Semantic renaming CLI for any war3map.j.
 *
 *   node tools/jass-analyzer/cli.mjs rename --in war3map.j --out war3map.named.j
 *        [--symbols symbols.json] [--map-dir <extracted map folder>] [--names names.json[:kind]]...
 *   node tools/jass-analyzer/cli.mjs rename --adapter vlkt      (VoLamKyTruyen paths preset)
 *
 * Only the output files are written; the input is never modified.
 */
import fs from 'fs';
import path from 'path';
import { analyzeJassSemantics } from './analyze-jass-semantics.mjs';
import { loadObjectNameCatalog } from './object-name-catalog.mjs';

function parseArgs(argv) {
  const args = { names: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (!a.startsWith('--')) { args._ = args._ || []; args._.push(a); continue; }
    const key = a.slice(2);
    const val = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : true;
    if (key === 'names') args.names.push(val);
    else args[key] = val;
  }
  return args;
}

async function resolveOptions(args) {
  if (args.adapter) {
    const mod = await import(`./adapters/${args.adapter}-adapter.mjs`);
    return { ...mod.renameDefaults(), ...Object.fromEntries(Object.entries(args).filter(([k]) => ['in', 'out', 'symbols', 'map-dir'].includes(k))), names: [...mod.renameDefaults().names, ...args.names] };
  }
  return args;
}

async function runRename(args) {
  const opts = await resolveOptions(args);
  if (!opts.in || !opts.out) throw new Error('rename needs --in <war3map.j> and --out <file> (or --adapter <name>)');
  const jsonFiles = opts.names.map(n => {
    const [file, kind] = String(n).split(/:(?=[a-z]+$)/);
    return { file, kind };
  });
  const catalog = loadObjectNameCatalog({ mapDir: opts['map-dir'], jsonFiles });
  const t0 = Date.now();
  const source = fs.readFileSync(opts.in, 'utf8');
  const { output, symbols } = analyzeJassSemantics(source, { catalog });
  fs.mkdirSync(path.dirname(opts.out), { recursive: true });
  fs.writeFileSync(opts.out, output, 'utf8');
  const symbolsPath = opts.symbols || opts.out.replace(/\.j$/, '') + '.symbols.json';
  fs.writeFileSync(symbolsPath, JSON.stringify(symbols, null, 1), 'utf8');
  console.log(`catalog ${catalog.size} names | ${Date.now() - t0} ms`);
  console.log(JSON.stringify(symbols.stats));
  console.log(`-> ${opts.out}\n-> ${symbolsPath}`);
}

const args = parseArgs(process.argv.slice(2));
const cmd = args._?.[0];
try {
  if (cmd === 'rename') await runRename(args);
  else if (cmd === 'trace') await (await import('./cast-trace-cli.mjs')).runTrace(args);
  else {
    console.log('usage: cli.mjs rename|trace [options]  (see header of cli.mjs and docs/jass-analyzer.md)');
    process.exitCode = cmd ? 1 : 0;
  }
} catch (e) {
  console.error(`error: ${e.message}`);
  process.exitCode = 1;
}
