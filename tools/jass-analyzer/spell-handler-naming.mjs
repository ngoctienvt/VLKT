/**
 * Name spell entry points and the helper functions that belong to one spell only.
 *
 * Recognised forms (any map):
 *   return GetSpellAbilityId()==X and H()             -> cond + handler H
 *   if GetSpellAbilityId()==X then ... call H() ...   -> handler H
 *   local integer v=GetSpellAbilityId() ... if v==X   -> same, through a local
 * X is a rawcode literal or a global that only holds that rawcode.
 * A helper is owned by a spell when every caller/referrer of it is owned by that spell.
 */
import { rawcodeOfLiteral } from './jass-source-model.mjs';
import { nameSlug } from './object-name-catalog.mjs';

/** Identifier prefix for everything owned by one spell: `sk_<code>_<NameSlug>`. */
export function spellBaseName(code, catalog) {
  const e = catalog.get(code);
  const slug = e ? nameSlug(e.name, 24) : '';
  return `sk_${code}${slug ? `_${slug}` : ''}`;
}

const EVENT_SUFFIX ={ CAST: 'onCast', EFFECT: 'onEffect', CHANNEL: 'onChannel', ENDCAST: 'onEndCast', FINISH: 'onFinish' };

/** Map-function calls and `function X` references in one line. */
function referencedFunctions(line, model) {
  const out = [];
  const re = /"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\bfunction\s+(\w+)|\b([A-Za-z_]\w*)\s*\(/g;
  let m;
  while ((m = re.exec(line))) {
    const name = m[1] || m[2];
    if (name && model.functions.has(name)) out.push(name);
  }
  return out;
}

/** Resolve an operand to a rawcode, through rawcode globals. */
function operandRawcode(op, rawcodeGlobals) {
  const t = op.trim().replace(/^\(+|\)+$/g, '');
  return rawcodeOfLiteral(t) || rawcodeGlobals.get(t) || null;
}

/** Spell-id comparisons in one line -> rawcodes. */
function comparedSpellIds(line, spellExprs, rawcodeGlobals) {
  const codes = [];
  for (const expr of spellExprs) {
    const esc = expr.replace(/[()]/g, '\\$&');
    const re = new RegExp(`${esc}\\s*==\\s*([\\w$']+)|([\\w$']+)\\s*==\\s*${esc}`, 'g');
    let m;
    while ((m = re.exec(line))) {
      const code = operandRawcode(m[1] || m[2], rawcodeGlobals);
      if (code) codes.push(code);
    }
  }
  return codes;
}

/** Calls inside the if/elseif block opened at body[start]. */
function callsInBranch(fn, start, model) {
  const out = [];
  let depth = 0;
  for (let i = start + 1; i < fn.body.length; i++) {
    const l = fn.body[i];
    if (/^if\b/.test(l)) depth++;
    else if (/^endif\b/.test(l)) { if (depth === 0) break; depth--; }
    else if (depth === 0 && /^(elseif|else)\b/.test(l)) break;
    out.push(...referencedFunctions(l, model));
  }
  return out;
}

/**
 * Find spell entries: [{ fn, code, handlers: string[], wholeFunction: boolean }].
 * With `graph`, a function called in a spell branch is a handler only when the entry function is its
 * sole caller: shared helpers (angle, distance) called in the branch keep their own names.
 */
export function findSpellEntries(model, rawcodeGlobals, graph = null) {
  const entries = [];
  for (const fn of model.functions.values()) {
    const spellExprs = ['GetSpellAbilityId()'];
    for (const l of fn.body) {
      const v = l.match(/^(?:local\s+integer|set)\s+(\w+)\s*=\s*GetSpellAbilityId\(\)$/);
      if (v) spellExprs.push(v[1]);
    }
    const found = [];
    fn.body.forEach((line, idx) => {
      const codes = comparedSpellIds(line, spellExprs, rawcodeGlobals);
      if (!codes.length) return;
      let handlers = referencedFunctions(line, model);
      if (/^(if|elseif)\b/.test(line)) handlers.push(...callsInBranch(fn, idx, model));
      if (graph) handlers = handlers.filter(h => [...(graph.callers.get(h) || [])].every(c => c === fn.name));
      for (const code of codes) found.push({ code, handlers: codes.length === 1 ? handlers : [] });
    });
    const distinct = new Set(found.map(f => f.code));
    for (const f of found) entries.push({ fn: fn.name, code: f.code, handlers: f.handlers, wholeFunction: distinct.size === 1 });
  }
  return entries;
}

/** Spell event registered next to `Condition/Filter(function cond)` in its registrar. */
function registrarEvent(condName, model, graph) {
  for (const reg of graph.callers.get(condName) || []) {
    for (const l of model.functions.get(reg).body) {
      const m = l.match(/EVENT_PLAYER_UNIT_SPELL_(\w+)/);
      if (m) return { registrar: reg, event: m[1] };
    }
  }
  return { registrar: null, event: null };
}

/** True if `name` is a native matching `re`, or a map function reaching one within `depth` calls. */
function reachesNative(name, re, model, graph, depth = 2) {
  if (!model.functions.has(name)) return re.test(name);
  if ([...(graph.natives.get(name) || [])].some(n => re.test(n))) return true;
  if (depth <= 0) return false;
  return [...(graph.calls.get(name) || [])].some(c => reachesNative(c, re, model, graph, depth - 1));
}

/** Role of a function from how other code references it (`function X` passed to a timer, group, filter). */
function referenceRole(name, model, graph) {
  for (const caller of graph.callers.get(name) || []) {
    for (const l of model.functions.get(caller).body) {
      if (!new RegExp(`function\\s+${name}\\b`).test(l)) continue;
      const callees = [...l.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(m => m[1]);
      if (callees.some(c => reachesNative(c, /^TimerStart$/, model, graph))) return 'timer';
      if (callees.some(c => reachesNative(c, /^(ForGroup|GroupEnum\w*)$/, model, graph))) return 'enum';
      if (/\b(Condition|Filter)\s*\(/.test(l)) return 'filter';
      return 'cb';
    }
  }
  return 'fn';
}

/**
 * Claim names for spell entries and their exclusively owned helpers.
 * @param {Set<string>} [ownOnly] functions that get an owner but are named by a later pass (struct allocators)
 * @returns {Map<string, string>} function -> owning spell rawcode
 */
export function nameSpellHandlers(model, graph, rawcodeGlobals, catalog, registry, ownOnly = new Set()) {
  const owner = new Map();
  const base = code => spellBaseName(code, catalog);
  const entries = findSpellEntries(model, rawcodeGlobals, graph);
  const handlerCodes = new Map();
  for (const e of entries) for (const h of e.handlers) {
    if (!handlerCodes.has(h)) handlerCodes.set(h, new Set());
    handlerCodes.get(h).add(e.code);
  }

  for (const e of entries) {
    if (!e.wholeFunction || registry.has(e.fn)) continue;
    const { registrar, event } = registrarEvent(e.fn, model, graph);
    const suffix = EVENT_SUFFIX[event] || 'onSpell';
    registry.claim(e.fn, `${base(e.code)}_cond`, `spell condition for '${e.code}'${event ? ` (SPELL_${event})` : ''}`);
    owner.set(e.fn, e.code);
    for (const h of e.handlers) {
      if (handlerCodes.get(h).size !== 1 || registry.has(h)) continue;
      registry.claim(h, `${base(e.code)}_${suffix}`, `spell handler for '${e.code}'${event ? ` (SPELL_${event})` : ''}`);
      owner.set(h, e.code);
    }
    if (registrar && !registry.has(registrar) && (graph.calls.get(registrar)?.size ?? 0) <= 3) {
      registry.claim(registrar, `${base(e.code)}_register`, `registers the '${e.code}' spell trigger`);
      owner.set(registrar, e.code);
    }
  }
  for (const [h, codes] of handlerCodes) {
    if (codes.size !== 1 || registry.has(h)) continue;
    const code = [...codes][0];
    registry.claim(h, `${base(code)}_onSpell`, `spell handler for '${code}' (dispatch branch)`);
    owner.set(h, code);
  }

  // Ownership propagation: a helper belongs to a spell when all its referrers do.
  let changed = true;
  const counters = new Map();
  while (changed) {
    changed = false;
    for (const name of model.order) {
      if (owner.has(name) || registry.has(name)) continue;
      const callers = graph.callers.get(name);
      if (!callers || !callers.size) continue;
      const codes = new Set([...callers].map(c => owner.get(c)));
      if (codes.size !== 1 || codes.has(undefined)) continue;
      const code = [...codes][0];
      if (ownOnly.has(name)) {
        owner.set(name, code);
        changed = true;
        continue;
      }
      const role = referenceRole(name, model, graph);
      const key = `${code}:${role}`;
      const n = (counters.get(key) || 0) + 1;
      counters.set(key, n);
      registry.claim(name, `${base(code)}_${role}${n}`, `only used by spell '${code}'`);
      owner.set(name, code);
      changed = true;
    }
  }
  return owner;
}
