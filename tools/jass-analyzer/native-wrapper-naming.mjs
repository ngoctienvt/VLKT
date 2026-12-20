/**
 * Detect thin wrappers around a single native/BJ call, e.g.
 *   function VeU takes unit u, integer a returns nothing
 *     call UnitAddAbility(u, a)
 *   endfunction
 * and name them `w_UnitAddAbility`. Wrappers of wrappers inherit the native name.
 */

/** Literal argument: number, hex, rawcode, string, boolean or null. */
const LITERAL_ARG = /^(?:-?\d+(?:\.\d*)?|-?\.\d+|\$[0-9A-Fa-f]+|'[^']{1,4}'|"(?:\\.|[^"\\])*"|true|false|null)$/;

/** Split a call's argument list at top-level commas. */
export function splitArgs(argText) {
  const args = [];
  let depth = 0;
  let cur = '';
  let quote = null;
  for (let i = 0; i < argText.length; i++) {
    const c = argText[i];
    if (quote) {
      cur += c;
      if (c === '\\') { cur += argText[++i] ?? ''; continue; }
      if (c === quote) quote = null;
      continue;
    }
    if (c === '"' || c === "'") { quote = c; cur += c; continue; }
    if (c === '(' || c === '[') depth++;
    if (c === ')' || c === ']') depth--;
    if (c === ',' && depth === 0) { args.push(cur.trim()); cur = ''; continue; }
    cur += c;
  }
  if (cur.trim()) args.push(cur.trim());
  return args;
}

/**
 * If `fn` is a single-call wrapper, return the called name; else null.
 * Arguments may be its parameters, literals, or engine constants (identifiers
 * that are neither map globals nor locals, e.g. ATTACK_TYPE_HERO).
 */
export function wrappedCallee(fn, model) {
  const body = fn.body.filter(l => l && !/^set\s+\w+\s*=\s*null$/.test(l));
  if (body.length !== 1) return null;
  const m = body[0].match(/^(?:call|return)\s+(\w+)\s*\((.*)\)$/);
  if (!m) return null;
  const params = new Set(fn.params.map(p => p.name));
  const args = splitArgs(m[2]);
  const engineConstant = a => /^[A-Z][A-Z0-9_]*$/.test(a) && !model.globals.has(a) && !fn.locals.has(a);
  if (!args.every(a => params.has(a) || LITERAL_ARG.test(a) || engineConstant(a))) return null;
  return m[1];
}

/** Natives that only read or convert values; they do not describe what a helper does. */
const PASSIVE_NATIVE = /^(Get|Is|Load|Have|I2|R2|S2|B2|Player$|Condition$|Filter$|And$|Or$|Not$|StringLength|SubString|Square|Pow|Sin|Cos|Atan|Modulo|Blz(Get|Bit)|Create(Group|Timer|Trigger)$|Destroy(Group|Timer|BoolExpr)$|GroupClear$|FirstOfGroup$|Location$|RemoveLocation$)/;

/**
 * Small helper (<= maxLines statements, calls no unnamed map function) whose
 * first side-effecting native names it: `h_<Native>`.
 */
export function helperAction(fn, model, graph, isNamed, maxLines = 6) {
  const body = fn.body.filter(l => l && !/^local\s/.test(l) && !/^set\s+\w+\s*=\s*null$/.test(l));
  if (!body.length || body.length > maxLines) return null;
  if ([...(graph.calls.get(fn.name) || [])].some(c => !isNamed(c))) return null;
  for (const l of body) {
    for (const m of l.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)) {
      const n = m[1];
      if (!model.functions.has(n) && !PASSIVE_NATIVE.test(n) && /^[A-Z]/.test(n)) return n;
    }
  }
  return null;
}

/** Second tier after exact wrappers: name small helpers by their main native. */
export function nameSmallHelpers(model, graph, registry) {
  let count = 0;
  for (const fn of model.functions.values()) {
    if (registry.has(fn.name)) continue;
    const native = helperAction(fn, model, graph, n => registry.has(n));
    if (!native) continue;
    registry.claim(fn.name, `h_${native}`, `small helper around ${native}`);
    count++;
  }
  return count;
}

/** Claim `w_<Native>` names. Returns Map<wrapperName, nativeName>. */
export function nameNativeWrappers(model, registry) {
  const direct = new Map();
  for (const fn of model.functions.values()) {
    const callee = wrappedCallee(fn, model);
    if (callee) direct.set(fn.name, callee);
  }
  const resolved = new Map();
  const resolve = (name, seen = new Set()) => {
    if (resolved.has(name)) return resolved.get(name);
    const callee = direct.get(name);
    if (!callee || seen.has(name)) return null;
    seen.add(name);
    const target = model.functions.has(callee) ? resolve(callee, seen) : callee;
    if (target) resolved.set(name, target);
    return target;
  };
  for (const name of direct.keys()) resolve(name);
  for (const [name, native] of resolved) registry.claim(name, `w_${native}`, `thin wrapper of ${native}`);
  return resolved;
}
