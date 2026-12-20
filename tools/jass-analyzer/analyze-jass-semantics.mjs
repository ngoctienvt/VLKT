/**
 * Map-agnostic semantic renaming of an obfuscated/decoded war3map.j.
 * Passes run in priority order; the first pass to claim a symbol names it:
 *   1. rawcode globals   2. native wrappers   3. spell handlers + owned helpers   4. structs
 */
import { parseJass, buildCallGraph, identifiersOf } from './jass-source-model.mjs';
import { createRenameRegistry, applyRenames } from './jass-identifier-rename.mjs';
import { nameRawcodeGlobals } from './rawcode-global-naming.mjs';
import { nameNativeWrappers, nameSmallHelpers } from './native-wrapper-naming.mjs';
import { nameSpellHandlers, spellBaseName } from './spell-handler-naming.mjs';
import { nameStructs, reconstructStructs } from './struct-allocator-naming.mjs';

/**
 * @param {string} source JASS text
 * @param {{ catalog?: Map<string,{name:string,kind:string}> }} opts
 * @returns {{ output: string, symbols: object }}
 */
export function analyzeJassSemantics(source, { catalog = new Map() } = {}) {
  const model = parseJass(source);
  const graph = buildCallGraph(model);
  const reserved = new Set();
  for (const line of model.lines) for (const id of identifiersOf(line)) reserved.add(id);
  const registry = createRenameRegistry(reserved);

  const rawcodeGlobals = nameRawcodeGlobals(model, catalog, registry);
  const wrappers = nameNativeWrappers(model, registry);
  const detectedStructs = reconstructStructs(model);
  const structFunctions = new Set(detectedStructs.flatMap(s => [s.fn, s.freeFn].filter(Boolean)));
  const spellOwner = nameSpellHandlers(model, graph, rawcodeGlobals, catalog, registry, structFunctions);
  const structs = nameStructs(model, registry, spellOwner, code => spellBaseName(code, catalog), detectedStructs);
  let smallHelpers = 0;
  for (let pass = 0; pass < 3; pass++) {
    const n = nameSmallHelpers(model, graph, registry);
    smallHelpers += n;
    if (!n) break;
  }

  const functionNames = new Set(model.functions.keys());
  const output = applyRenames(source, registry.renames, functionNames);
  return { output, symbols: buildSymbolReport(model, registry, rawcodeGlobals, wrappers, spellOwner, structs, catalog, smallHelpers) };
}

function buildSymbolReport(model, registry, rawcodeGlobals, wrappers, spellOwner, structs, catalog, smallHelpers) {
  const renames = {};
  for (const [old, name] of registry.renames) {
    const kind = model.functions.has(old) ? 'function' : 'global';
    renames[old] = { name, kind, reason: registry.reasons.get(old) };
  }
  const spells = {};
  for (const [fn, code] of spellOwner) {
    if (!spells[code]) spells[code] = { name: catalog.get(code)?.name || null, functions: [], structs: [] };
    spells[code].functions.push({ old: fn, name: registry.get(fn) });
  }
  for (const s of structs) {
    const code = s.name.match(/^sk_(\w{4})/)?.[1];
    if (code && spells[code]) spells[code].structs.push(s.name);
  }
  const functionsRenamed = [...registry.renames.keys()].filter(k => model.functions.has(k)).length;
  return {
    stats: {
      functions: model.functions.size,
      globals: model.globals.size,
      functionsRenamed,
      globalsRenamed: registry.renames.size - functionsRenamed,
      rawcodeGlobals: rawcodeGlobals.size,
      nativeWrappers: wrappers.size,
      smallHelpers,
      spells: Object.keys(spells).length,
      spellOwnedFunctions: spellOwner.size,
      structs: structs.length,
      structFields: structs.reduce((n, s) => n + s.fields.length, 0),
    },
    spells,
    structs: structs.map(s => ({ name: s.name, alloc: s.fn, free: s.freeFn || null, fields: s.fields.map(f => ({ old: f, name: registry.get(f) })) })),
    renames,
  };
}
