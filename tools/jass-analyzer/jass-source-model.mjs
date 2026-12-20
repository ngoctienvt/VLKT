/**
 * Map-agnostic JASS source model: globals, functions, call/reference graph.
 * Works on any war3map.j (raw, protected-then-decoded, or optimizer output).
 */

const FUNC_HEADER = /^\s*(?:constant\s+)?function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/;
const GLOBAL_DECL = /^\s*(constant\s+)?(\w+)\s+(array\s+)?(\w+)\s*(?:=\s*(.*?))?\s*$/;

/** Remove `//` and inline `/* *\/` comments outside string and rawcode literals. */
export function stripComment(line) {
  let quote = null;
  let out = '';
  for (let i = 0; i < line.length; i++) {
    const c = line[i];
    if (quote) {
      out += c;
      if (c === '\\') { out += line[++i] ?? ''; continue; }
      if (c === quote) quote = null;
      continue;
    }
    if (c === '"' || c === "'") { quote = c; out += c; continue; }
    if (c === '/' && line[i + 1] === '/') break;
    if (c === '/' && line[i + 1] === '*') {
      const end = line.indexOf('*/', i + 2);
      if (end < 0) break;
      i = end + 1;
      continue;
    }
    out += c;
  }
  return out;
}

/** Parse `takes` clause into [{type, name}]. */
function parseParams(takes) {
  if (!takes || takes.trim() === 'nothing') return [];
  return takes.split(',').map(p => {
    const [type, name] = p.trim().split(/\s+/);
    return { type, name };
  });
}

/**
 * Build the model.
 * @returns {{ lines: string[], globals: Map, functions: Map, order: string[] }}
 *  globals: name -> { type, isArray, isConst, init, line }
 *  functions: name -> { name, params, returns, startLine, endLine, body: string[], locals: Map<name,type> }
 *  Line numbers are 0-based indexes into `lines`.
 */
export function parseJass(source) {
  const lines = source.split(/\r?\n/);
  const globals = new Map();
  const functions = new Map();
  const order = [];
  let inGlobals = false;
  let cur = null;
  for (let i = 0; i < lines.length; i++) {
    const t = stripComment(lines[i]).trim();
    if (!t) { if (cur) cur.body.push(''); continue; }
    if (!cur && t === 'globals') { inGlobals = true; continue; }
    if (inGlobals) {
      if (t === 'endglobals') { inGlobals = false; continue; }
      const m = t.match(GLOBAL_DECL);
      if (m) globals.set(m[4], { type: m[2], isArray: Boolean(m[3]), isConst: Boolean(m[1]), init: m[5] ?? null, line: i });
      continue;
    }
    const h = !cur && t.match(FUNC_HEADER);
    if (h) {
      cur = { name: h[1], params: parseParams(h[2]), returns: h[3], startLine: i, body: [], locals: new Map() };
      continue;
    }
    if (cur) {
      if (t === 'endfunction') {
        cur.endLine = i;
        functions.set(cur.name, cur);
        order.push(cur.name);
        cur = null;
        continue;
      }
      const lm = t.match(/^local\s+(\w+)\s+(?:array\s+)?(\w+)/);
      if (lm) cur.locals.set(lm[2], lm[1]);
      cur.body.push(t);
    }
  }
  return { lines, globals, functions, order };
}

/** Identifiers in a code line, skipping string and rawcode literals. */
export function identifiersOf(code) {
  const out = [];
  const re = /"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\*.*?\*\/|\$[0-9A-Fa-f]+|\b0[xX][0-9A-Fa-f]+|\b\d+(?:\.\d*)?|\b[A-Za-z_]\w*\b/g;
  let m;
  while ((m = re.exec(code))) {
    if (/^[A-Za-z_]/.test(m[0])) out.push(m[0]);
  }
  return out;
}

/**
 * Call graph between map functions.
 * calls: caller -> Set(callee) (direct calls and `function X` references)
 * callers: callee -> Set(caller)
 * natives: caller -> Set(non-map function names it calls)
 */
export function buildCallGraph(model) {
  const calls = new Map();
  const callers = new Map();
  const natives = new Map();
  for (const name of model.order) {
    calls.set(name, new Set());
    natives.set(name, new Set());
    callers.set(name, callers.get(name) || new Set());
  }
  for (const fn of model.functions.values()) {
    for (const line of fn.body) {
      const re = /"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\bfunction\s+(\w+)|\b([A-Za-z_]\w*)\s*\(/g;
      let m;
      while ((m = re.exec(line))) {
        const target = m[1] || m[2];
        if (!target) continue;
        if (model.functions.has(target)) {
          calls.get(fn.name).add(target);
          if (!callers.has(target)) callers.set(target, new Set());
          callers.get(target).add(fn.name);
        } else if (m[2] && !['if', 'not', 'and', 'or', 'return', 'call', 'set'].includes(target)) {
          natives.get(fn.name).add(target);
        }
      }
    }
  }
  return { calls, callers, natives };
}

/** Decode `$XXXXXXXX` (or decimal) to a printable 4-char rawcode, else null. */
export function fourCCFromInt(n) {
  const u = Number(n) >>> 0;
  if (!Number.isFinite(Number(n)) || u < 0x20202020) return null;
  const b = [24, 16, 8, 0].map(s => (u >>> s) & 0xff);
  if (!b.every(c => (c >= 48 && c <= 57) || (c >= 65 && c <= 90) || (c >= 97 && c <= 122))) return null;
  return String.fromCharCode(...b);
}

/** Parse a literal expression to a rawcode if it is one ('abcd' or $hex). */
export function rawcodeOfLiteral(expr) {
  if (!expr) return null;
  const e = expr.trim();
  const q = e.match(/^'([A-Za-z0-9]{4})'$/);
  if (q) return q[1];
  const h = e.match(/^\$([0-9A-Fa-f]{8})$/) || e.match(/^0x([0-9A-Fa-f]{8})$/);
  if (h) return fourCCFromInt(parseInt(h[1], 16));
  return null;
}
