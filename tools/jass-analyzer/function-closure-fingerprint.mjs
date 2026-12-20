/**
 * Code closure of one JASS function and a structural fingerprint for "find a similar function".
 *
 * The closure follows calls and `function X` references (timer and group callbacks) from the root.
 * Shared helpers (many callers), struct allocators and small renamed helpers (`h_`, `w_`) are listed
 * by signature only, so the closure holds just the code that belongs to this skill.
 */

const SKIP_BODY = /^(h_|w_)|_(alloc|free)$/;

/**
 * @param {string} root function name
 * @param {object} model parseJass result
 * @param {object} graph buildCallGraph result
 * @param {{sharedCallers?: number, maxFunctions?: number}} [o]
 * @returns {{ own: string[], shared: string[] }} own: functions whose bodies belong to the closure (root first)
 */
export function functionClosure(root, model, graph, o = {}) {
  const sharedCallers = o.sharedCallers ?? 4;
  const maxFunctions = o.maxFunctions ?? 30;
  const own = [];
  const shared = new Set();
  const seen = new Set([root]);
  const queue = [root];
  while (queue.length && own.length < maxFunctions) {
    const name = queue.shift();
    own.push(name);
    for (const callee of graph.calls.get(name) || []) {
      if (seen.has(callee)) continue;
      seen.add(callee);
      const callers = graph.callers.get(callee)?.size ?? 0;
      if (SKIP_BODY.test(callee) || (callers > sharedCallers && callee !== root)) shared.add(callee);
      else queue.push(callee);
    }
  }
  return { own, shared: [...shared] };
}

/** Normalised numeric literal: `$12C` -> `300`, `.5` -> `0.5`, `1.` -> `1`. */
function numberToken(raw) {
  const v = raw.startsWith('$') ? parseInt(raw.slice(1), 16) : raw.startsWith('0x') ? parseInt(raw, 16) : Number(raw);
  return Number.isFinite(v) ? String(Math.round(v * 10000) / 10000) : null;
}

/**
 * Tokens that describe what a closure does: natives, shared helpers it calls, numeric literals
 * (radius, step, counts, periods) and string literals (models).
 */
export function closureFingerprint(closure, model, graph) {
  const tokens = new Set();
  for (const name of closure.own) {
    for (const n of graph.natives.get(name) || []) tokens.add(`n:${n}`);
    for (const line of model.functions.get(name)?.body || []) {
      for (const m of line.matchAll(/"((?:\\.|[^"\\])*)"/g)) tokens.add(`s:${m[1].replace(/^.*[\\/]/, '')}`);
      const code = line.replace(/"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'/g, ' ');
      for (const m of code.matchAll(/(?<![\w.$])(\$[0-9A-Fa-f]+|0x[0-9A-Fa-f]+|\d+\.?\d*|\.\d+)(?![\w$])/g)) {
        const t = numberToken(m[1]);
        if (t !== null && t !== '0' && t !== '1') tokens.add(`#:${t}`);
      }
    }
  }
  for (const s of closure.shared) if (!SKIP_BODY.test(s)) tokens.add(`f:${s}`);
  return tokens;
}

/** Jaccard similarity of two token sets. */
export function similarity(a, b) {
  if (!a.size && !b.size) return 0;
  let common = 0;
  for (const t of a) if (b.has(t)) common++;
  return common / (a.size + b.size - common);
}

/** Source text of the closure: own bodies in full, shared helpers as their header line only. */
export function closureSource(closure, model, rawLines) {
  const out = [];
  for (const name of closure.own) {
    const fn = model.functions.get(name);
    if (!fn) continue;
    out.push(...rawLines.slice(fn.startLine, fn.endLine + 1)); // startLine/endLine are 0-based
  }
  const headers = closure.shared.map(n => model.functions.get(n)).filter(Boolean).map(fn => rawLines[fn.startLine]);
  return { own: out.join('\n'), sharedHeaders: headers };
}
