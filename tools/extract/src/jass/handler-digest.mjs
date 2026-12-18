/**
 * Tóm tắt "sự kiện cơ học" từ mã handler: hệ số sát thương, bán kính, choáng, thời lượng, số lần lặp,
 * chỉ số buff. Dùng để người duyệt đọc nhanh thay vì đọc cả cây hàm JASS.
 */
import { findCalls, evalExpr } from './jass-functions.mjs';

/** Thay LoadInteger(...,slot) của cấp kỹ năng bằng biến L; bonus khác (qo/qd/Nx...) = 0. */
function normalizeLevelExpr(expr, slot) {
  let e = expr.replace(/LoadInteger\(la,z7w\(WG,[^)]*\)\),(\d+)\)/g, (m, n) => (+n === slot ? 'L' : '0'));
  e = e.replace(/LoadInteger\([^()]*(?:\([^()]*(?:\([^()]*\))?[^()]*\))?[^()]*\)/g, '0');
  e = e.replace(/LoadReal\([^()]*(?:\([^()]*(?:\([^()]*\))?[^()]*\))?[^()]*\)/g, '0');
  return e;
}

function perLevel(expr, slot) {
  const e = normalizeLevelExpr(expr, slot);
  const v1 = evalExpr(e, { L: 1 }), v10 = evalExpr(e, { L: 10 });
  return v1 == null ? `?(${e.slice(0, 60)})` : `${round(v1)}→${round(v10)}`;
}
const round = v => Math.round(v * 1000) / 1000;

export function digestHandler(jass, fnNames, slot) {
  const d = { mult: [], radiusWc3: [], stun: [], durSec: [], intervals: [], counters: [], stats: [], scatterWc3: [], procChance: [], effects: [], sounds: [] };
  for (const n of fnNames) {
    const f = jass.functions.get(n);
    if (!f) continue;
    const b = f.body;
    for (const c of findCalls(b, 'z8y')) d.mult.push(`${n}:${perLevel(c[1], slot)}`);
    for (const c of findCalls(b, 'GroupEnumUnitsInRange')) d.radiusWc3.push(`${n}:${perLevel(c[3], slot)}`);
    for (const c of findCalls(b, 'zzQ')) d.stun.push(`${n}:chance${perLevel(c[2], slot)}/sec${perLevel(c[3], slot)}`);
    for (const m of b.matchAll(/R2I\(([^)\n]*?)\/flaj\)/g)) d.durSec.push(`${n}:${perLevel(m[1], slot)}s`);
    for (const m of b.matchAll(/set \w+\[lr\]=(\.\d+|\d+\.\d*)\n/g)) d.intervals.push(`${n}:${m[1]}`);
    for (const m of b.matchAll(/set \w+\[lr\]=(\d+)\n/g)) d.counters.push(`${n}:${m[1]}`);
    for (const m of b.matchAll(/GetRandomReal\(\w+\[lr\]-(\$?[0-9A-Fa-f.]+),/g)) d.scatterWc3.push(`${n}:${evalExpr(m[1])}`);
    for (const m of b.matchAll(/set ysdc=([^\n]*)/g)) d.procChance.push(`${n}:${perLevel(m[1].replace(/KP\[[^\]]*\]/g, '0'), slot)}`);
    for (const fn of ['z8m', 'z8v', 'z8X', 'z8W', 'z8Y']) {
      for (const c of findCalls(b, fn)) d.stats.push(`${n}:${fn}(${c.slice(1, -1).join(',')},${perLevel(c[c.length - 1], slot)})`);
    }
    for (const m of b.matchAll(/'(\w{4})'\/\*([^*]+)\*\//g)) d.effects.push(`${m[1]}=${m[2]}`);
    for (const m of b.matchAll(/"(Sound[^"]+)"/g)) d.sounds.push(m[1]);
  }
  for (const k of Object.keys(d)) d[k] = [...new Set(d[k])];
  return d;
}
