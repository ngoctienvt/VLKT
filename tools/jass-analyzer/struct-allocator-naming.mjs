/**
 * Rebuild flattened vJASS structs. JassHelper compiles `struct` into an allocator
 *   local integer this=<free> ; if this!=0 then set <free>=<recycle>[this] else set <count>=<count>+1 ...
 * plus one global array per field, indexed by the instance id. We find allocators,
 * then grow each struct's field set from integer variables that index its arrays.
 */

const ALLOC_FREE = /^local\s+integer\s+(\w+)\s*=\s*(\w+)$/;

/** Detect allocator functions. Returns [{ fn, free, recycle, count }]. */
export function findAllocators(model) {
  const out = [];
  for (const fn of model.functions.values()) {
    if (fn.returns !== 'integer' || fn.params.length) continue;
    const first = fn.body.find(Boolean)?.match(ALLOC_FREE);
    if (!first) continue;
    const [, self, free] = first;
    const g = model.globals.get(free);
    if (!g || g.isArray || g.type !== 'integer') continue;
    const recycleSet = fn.body.map(l => l.match(new RegExp(`^set\\s+${free}\\s*=\\s*(\\w+)\\[${self}\\]$`))).find(Boolean);
    const countInc = fn.body.map(l => l.match(/^set\s+(\w+)\s*=\s*\1\s*\+\s*1$/)).find(Boolean);
    if (!recycleSet || !countInc || !model.globals.get(recycleSet[1])?.isArray) continue;
    out.push({ fn: fn.name, free, recycle: recycleSet[1], count: countInc[1] });
  }
  return out;
}

/** Global arrays indexed by `v` in a line: `ARR[v]`. */
function arraysIndexedBy(line, v, model) {
  const out = [];
  const re = new RegExp(`\\b(\\w+)\\[\\s*${v}\\s*\\]`, 'g');
  let m;
  while ((m = re.exec(line))) if (model.globals.get(m[1])?.isArray) out.push(m[1]);
  return out;
}

/**
 * Integer variables (locals/params) that can hold an instance id.
 * Loop counters (`set i=i+1`, `exitwhen i...`) are excluded: they index unrelated arrays.
 */
function integerVars(fn) {
  const vars = fn.params.filter(p => p.type === 'integer').map(p => p.name);
  for (const [name, type] of fn.locals) if (type === 'integer') vars.push(name);
  return vars.filter(v => !fn.body.some(l =>
    new RegExp(`^set\\s+${v}\\s*=\\s*${v}\\s*[-+]`).test(l) || new RegExp(`^exitwhen\\b.*\\b${v}\\b`).test(l)));
}

/**
 * Group field arrays into structs.
 * @returns {Array<{ alloc, free, recycle, count, fields: string[], users: Set<string>, freeFn?: string }>}
 */
export function reconstructStructs(model) {
  const structs = findAllocators(model).map(a => ({ ...a, fields: [], users: new Set() }));
  const fieldOwner = new Map();
  const byAlloc = new Map(structs.map(s => [s.fn, s]));
  for (const s of structs) fieldOwner.set(s.recycle, s);

  // Seeds: variables assigned from an allocator call.
  const seeds = [];
  for (const fn of model.functions.values()) {
    for (const l of fn.body) {
      const m = l.match(/^(?:local\s+integer|set)\s+(\w+)\s*=\s*(\w+)\(\)$/);
      if (m && byAlloc.has(m[2])) seeds.push({ fn, v: m[1], s: byAlloc.get(m[2]) });
    }
  }
  const claimArrays = (fn, v, s) => {
    let grew = false;
    for (const l of fn.body) {
      for (const arr of arraysIndexedBy(l, v, model)) {
        if (fieldOwner.has(arr)) continue;
        fieldOwner.set(arr, s);
        s.fields.push(arr);
        grew = true;
      }
    }
    s.users.add(fn.name);
    return grew;
  };
  for (const { fn, v, s } of seeds) claimArrays(fn, v, s);

  // Fixpoint: an integer var indexing exactly one struct's known field also indexes that struct.
  let changed = true;
  while (changed) {
    changed = false;
    for (const fn of model.functions.values()) {
      for (const v of integerVars(fn)) {
        const owners = new Set();
        for (const l of fn.body) for (const arr of arraysIndexedBy(l, v, model)) if (fieldOwner.has(arr)) owners.add(fieldOwner.get(arr));
        if (owners.size !== 1) continue;
        const s = [...owners][0];
        if (claimArrays(fn, v, s)) changed = true;
      }
    }
  }

  // Deallocator: `set <recycle>[x]=<free>` followed by `set <free>=x`.
  for (const s of structs) {
    for (const fn of model.functions.values()) {
      if (fn.name === s.fn) continue;
      const pushes = fn.body.some(l => new RegExp(`^set\\s+${s.recycle}\\[\\w+\\]\\s*=\\s*${s.free}$`).test(l));
      const head = fn.body.some(l => new RegExp(`^set\\s+${s.free}\\s*=\\s*\\w+$`).test(l));
      if (pushes && head) { s.freeFn = fn.name; break; }
    }
  }
  return structs;
}

/**
 * Claim names. A struct used only by one spell is named after it, else `structN`.
 * @param {Map<string,string>} spellOwner function -> spell rawcode
 * @param {(code: string) => string} spellBase rawcode -> `sk_<code>_<slug>` base
 */
export function nameStructs(model, registry, spellOwner, spellBase, structs = reconstructStructs(model)) {
  const perSpell = new Map();
  structs.forEach((s, i) => {
    const codes = new Set([...s.users].map(u => spellOwner.get(u)));
    let label = `struct${i + 1}`;
    if (codes.size === 1 && !codes.has(undefined)) {
      const base = `${spellBase([...codes][0])}_Data`;
      const n = (perSpell.get(base) || 0) + 1;
      perSpell.set(base, n);
      label = n === 1 ? base : `${base}${n}`;
    }
    s.name = label;
    registry.claim(s.fn, `${label}_alloc`, `struct allocator (${s.fields.length} fields)`);
    if (s.freeFn) registry.claim(s.freeFn, `${label}_free`, 'struct deallocator');
    registry.claim(s.free, `${label}_freeHead`, 'struct free-list head');
    registry.claim(s.recycle, `${label}_recycle`, 'struct free-list links');
    registry.claim(s.count, `${label}_count`, 'struct instance counter');
    s.fields.forEach((f, k) => {
      const type = model.globals.get(f)?.type || 'x';
      registry.claim(f, `${label}_f${k + 1}_${type}`, `field ${k + 1} of ${label}`);
    });
  });
  return structs;
}
