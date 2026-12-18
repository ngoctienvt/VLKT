/**
 * Lần theo handler cast của một ability id trong JASS:
 * hằng số -> hàm tham chiếu -> cây hàm gọi (giới hạn độ sâu) -> model, hệ số sát thương.
 */
import { referencedFunctions, findCalls } from './jass-functions.mjs';

export function buildRefCounts(jass) {
  const counts = new Map();
  for (const f of jass.functions.values()) {
    for (const r of referencedFunctions(f.body, jass.functions)) counts.set(r, (counts.get(r) || 0) + 1);
  }
  return counts;
}

/** Hàm chứa chuỗi hiển thị (vd tên proc "Ngõa Phù Lôi Minh") — dùng cho skill kích hoạt khi đánh (orb). */
export function functionsWithString(jass, text) {
  const q = `"${text}"`;
  return [...jass.functions.values()].filter(f => f.body.includes(q)).map(f => f.name);
}

export function constantNamesForId(consts, id) {
  return Object.entries(consts).filter(([, v]) => v.raw === `'${id}'`).map(([k]) => k);
}

/** Hàm trực tiếp chứa tham chiếu tới hằng số hoặc rawcode literal. */
export function directRefs(jass, constNames, id) {
  const res = [];
  const pats = [...constNames.map(n => new RegExp(`\\b${n}\\b`)), new RegExp(`'${id}'`)];
  for (const f of jass.functions.values()) {
    if (pats.some(p => p.test(f.body))) res.push(f.name);
  }
  return res;
}

export function traceHandler(jass, consts, refCounts, id, opts = {}) {
  const maxDepth = opts.maxDepth ?? 3, maxFns = opts.maxFns ?? 14, commonLimit = opts.commonLimit ?? 25;
  const constNames = constantNamesForId(consts, id);
  const roots = [...new Set([...directRefs(jass, constNames, id), ...(opts.extraRoots || [])])];
  const seen = new Map(); // name -> depth
  const queue = roots.map(r => [r, 0]);
  while (queue.length && seen.size < maxFns) {
    const [n, d] = queue.shift();
    if (seen.has(n)) continue;
    seen.set(n, d);
    if (d >= maxDepth) continue;
    const f = jass.functions.get(n);
    if (!f) continue;
    for (const r of referencedFunctions(f.body, jass.functions)) {
      if (r === n || seen.has(r)) continue;
      if ((refCounts.get(r) || 0) > commonLimit) continue; // hàm tiện ích dùng chung
      queue.push([r, d + 1]);
    }
  }
  // hàm đăng ký trigger tham chiếu tới condition (event type)
  const names = [...seen.keys()];
  for (const f of jass.functions.values()) {
    if (!/TriggerAddCondition/.test(f.body)) continue;
    if (names.some(n => new RegExp(`function ${n}\\b`).test(f.body)) && !seen.has(f.name)) seen.set(f.name, 0);
  }
  return { constNames, roots, fns: [...seen.keys()] };
}

/** Quy đổi tên biến chuỗi thành đường dẫn .mdl nếu là hằng số. */
function resolveStr(expr, consts) {
  const lit = expr.match(/^"([^"]+)"$/);
  if (lit) return lit[1];
  if (consts[expr] && consts[expr].type === 'string') return consts[expr].raw.replace(/^"|"$/g, '');
  return null;
}

export function extractFacts(jass, consts, fnNames) {
  const models = new Set(), mult = [], radii = [], sounds = new Set();
  for (const n of fnNames) {
    const f = jass.functions.get(n);
    if (!f) continue;
    for (const fn of ['AddSpecialEffect', 'AddSpecialEffectTarget', 'AddSpecialEffectLoc']) {
      for (const c of findCalls(f.body, fn)) { const m = resolveStr(c[0], consts); if (m) models.add(m); }
    }
    for (const m of f.body.matchAll(/AddSpecialEffect(?:Target|Loc)?\(\s*(\w+)\s*,/g)) {
      const s = consts[m[1]]; if (s && s.type === 'string') models.add(s.raw.replace(/^"|"$/g, ''));
    }
    for (const m of f.body.matchAll(/"([^"]*\.mdl)"/gi)) models.add(m[1]);
    for (const m of f.body.matchAll(/"([^"]*\.(?:mp3|wav|flac))"/gi)) sounds.add(m[1]);
    for (const m of f.body.matchAll(/z8y\(\w+,([^)\n]*)\)/g)) mult.push({ fn: n, expr: m[1] });
    for (const m of f.body.matchAll(/(?:IsUnitInRangeXY|IsUnitInRange|GroupEnumUnitsInRange)\([^)\n]*?([\d.]+\*?1?\.?)\)/g)) radii.push({ fn: n, text: m[0] });
  }
  return { models: [...models], damageMult: mult, radii, sounds: [...sounds] };
}
