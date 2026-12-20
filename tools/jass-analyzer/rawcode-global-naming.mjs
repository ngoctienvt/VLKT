/**
 * Name scalar globals that hold one rawcode for the whole game
 * (e.g. `integer SdK='D6Pv'` -> `ABIL_D6Pv_AmTaHapHonKhi`).
 */
import { rawcodeOfLiteral } from './jass-source-model.mjs';
import { KIND_PREFIX, nameSlug } from './object-name-catalog.mjs';

/** All `set G=<expr>` right-hand sides per global, across function bodies. */
function collectScalarAssignments(model) {
  const sets = new Map();
  for (const fn of model.functions.values()) {
    for (const line of fn.body) {
      const m = line.match(/^set\s+(\w+)\s*=\s*(.+)$/);
      if (!m || !model.globals.has(m[1]) || fn.locals.has(m[1])) continue;
      if (!sets.has(m[1])) sets.set(m[1], []);
      sets.get(m[1]).push(m[2].trim());
    }
  }
  return sets;
}

/**
 * @returns {Map<string, string>} global name -> rawcode, for globals that only ever hold that rawcode.
 */
export function findRawcodeGlobals(model) {
  const sets = collectScalarAssignments(model);
  const out = new Map();
  for (const [name, g] of model.globals) {
    if (g.isArray || g.type !== 'integer') continue;
    const values = [g.init, ...(sets.get(name) || [])].filter(v => v != null);
    if (!values.length) continue;
    const codes = values.map(rawcodeOfLiteral);
    if (codes.some(c => !c)) continue;
    if (new Set(codes).size !== 1) continue;
    out.set(name, codes[0]);
  }
  return out;
}

/** Display identifier for a rawcode: `<KIND>_<code>_<NameSlug>`. */
export function rawcodeLabel(code, catalog) {
  const entry = catalog.get(code);
  if (!entry) return `RAW_${code}`;
  const slug = nameSlug(entry.name);
  return `${KIND_PREFIX[entry.kind] || 'OBJ'}_${code}${slug ? `_${slug}` : ''}`;
}

/** Claim renames for rawcode globals. Returns the global -> rawcode map for later passes. */
export function nameRawcodeGlobals(model, catalog, registry) {
  const found = findRawcodeGlobals(model);
  for (const [name, code] of found) {
    const entry = catalog.get(code);
    registry.claim(name, rawcodeLabel(code, catalog), `holds rawcode '${code}'${entry ? ` (${entry.kind}: ${entry.name})` : ''}`);
  }
  return found;
}
