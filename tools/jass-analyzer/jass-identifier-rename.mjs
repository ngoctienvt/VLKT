/**
 * Apply an identifier rename map to JASS text without touching string literals,
 * rawcode literals or comments. Function definition lines get a `// was <old>` note
 * so renamed output can still be cross-referenced with the original file.
 */

/** Literals and comments are matched first so their contents are never treated as identifiers. */
const TOKEN = /"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/.*$|\/\*.*?\*\/|\$[0-9A-Fa-f]+|\b0[xX][0-9A-Fa-f]+|\b\d+(?:\.\d*)?|\b[A-Za-z_]\w*\b/g;

/**
 * Rename identifiers in one line. String literals whose whole content is a renamed
 * function name (ExecuteFunc targets) are renamed too, so the output stays runnable.
 */
export function renameLine(line, renames, functionNames = null) {
  return line.replace(TOKEN, tok => {
    const c = tok[0];
    if (c === '"') {
      const inner = tok.slice(1, -1);
      return functionNames?.has(inner) && renames.has(inner) ? `"${renames.get(inner)}"` : tok;
    }
    if (!/^[A-Za-z_]/.test(tok)) return tok;
    return renames.get(tok) ?? tok;
  });
}

/** Rename a whole source; annotate renamed function headers with their old name. */
export function applyRenames(source, renames, functionNames = null) {
  const out = [];
  for (const line of source.split(/\r?\n/)) {
    const renamed = renameLine(line, renames, functionNames);
    const h = line.match(/^\s*(?:constant\s+)?function\s+(\w+)\s+takes/);
    out.push(h && renames.has(h[1]) ? `${renamed} // was ${h[1]}` : renamed);
  }
  return out.join('\n');
}

/**
 * Registry that hands out unique, valid JASS identifiers and records why
 * each symbol was renamed. First claim on a symbol wins.
 */
/** Engine entry points looked up by name; renaming them breaks the map. */
export const PINNED_NAMES = ['main', 'config'];

export function createRenameRegistry(reservedNames = [], pinned = PINNED_NAMES) {
  const renames = new Map();
  const reasons = new Map();
  const taken = new Set(reservedNames);
  const fixed = new Set(pinned);
  return {
    has: old => renames.has(old) || fixed.has(old),
    get: old => renames.get(old) ?? (fixed.has(old) ? old : undefined),
    /** Claim `old` -> base name (suffixing _2, _3 on collision). Returns the final name. */
    claim(old, base, reason) {
      if (fixed.has(old)) return old;
      if (renames.has(old)) return renames.get(old);
      let name = sanitizeIdentifier(base);
      if (taken.has(name)) {
        let k = 2;
        while (taken.has(`${name}_${k}`)) k++;
        name = `${name}_${k}`;
      }
      taken.add(name);
      renames.set(old, name);
      reasons.set(old, reason);
      return name;
    },
    renames,
    reasons,
  };
}

/** Make a string a valid JASS identifier (letters, digits, underscore; not starting with a digit or underscore). */
export function sanitizeIdentifier(s) {
  let id = String(s).replace(/[^A-Za-z0-9_]/g, '_').replace(/_+/g, '_').replace(/^_+|_+$/g, '');
  if (!id) id = 'sym';
  if (/^\d/.test(id)) id = `n${id}`;
  return id;
}
