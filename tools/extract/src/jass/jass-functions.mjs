/**
 * Tiện ích đọc war3map.readable.j: tách hàm, đánh giá biểu thức số học JASS,
 * tìm hằng số, và lần theo cây gọi hàm từ một handler.
 */
import fs from 'fs';

export const JASS_PATH = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/war3map.readable.j';

/** Tách file thành { name, header, body, startLine } cho từng function. */
export function loadJass(path = JASS_PATH) {
  const text = fs.readFileSync(path, 'utf8');
  const lines = text.split(/\r?\n/);
  const functions = new Map();
  const order = [];
  let cur = null;
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i];
    const m = l.match(/^(?:constant\s+)?function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
    if (m && !cur) {
      cur = { name: m[1], params: m[2], ret: m[3], startLine: i + 1, lines: [] };
      continue;
    }
    if (cur) {
      if (/^endfunction/.test(l)) {
        cur.body = cur.lines.join('\n');
        cur.endLine = i + 1;
        functions.set(cur.name, cur);
        order.push(cur.name);
        cur = null;
      } else cur.lines.push(l);
    }
  }
  return { text, lines, functions, order };
}

/** Bảng hằng số: constant integer/string/real NAME=value (bỏ chú thích). */
export function loadConstants(lines) {
  const consts = {};
  for (const l of lines) {
    const m = l.match(/^constant\s+(integer|string|real|boolean)\s+(\w+)\s*=\s*(.+?)\s*$/);
    if (!m) continue;
    let v = m[3].replace(/\/\*.*?\*\//g, '').trim();
    let comment = (m[3].match(/\/\*(.*?)\*\//) || [])[1] || '';
    consts[m[2]] = { type: m[1], raw: v, comment };
  }
  return consts;
}

/** Đánh giá biểu thức số JASS với biến cho trước; trả null nếu không an toàn. */
export function evalExpr(expr, vars = {}) {
  if (expr == null) return null;
  let e = String(expr).trim().replace(/\/\*.*?\*\//g, '');
  // $1A4 -> 0x1A4 (hex JASS)
  e = e.replace(/\$([0-9A-Fa-f]+)/g, '0x$1');
  // 'abcd' rawcode: không đánh giá
  if (/'/.test(e)) return null;
  for (const [k, v] of Object.entries(vars)) e = e.replace(new RegExp(`\\b${k}\\b`, 'g'), `(${v})`);
  // hàm thường gặp
  e = e.replace(/\bR2I\(/g, 'Math.trunc(').replace(/\bI2R\(/g, '(').replace(/\bR2S\(/g, '(');
  e = e.replace(/\b(\d+)\.(?!\d)/g, '$1.0').replace(/(^|[^\w.])\.(\d)/g, '$10.$2');
  if (!/^[\d\s+\-*/().a-fA-FxMathtrunc,]*$/.test(e)) return null;
  try {
    const v = Function(`"use strict";return (${e});`)();
    return typeof v === 'number' && Number.isFinite(v) ? v : null;
  } catch { return null; }
}

/** Tách đối số cấp cao nhất của một lệnh gọi, tôn trọng ngoặc đơn lồng. */
export function splitArgs(argStr) {
  const out = []; let depth = 0, cur = '';
  for (const ch of argStr) {
    if (ch === '(') depth++;
    if (ch === ')') depth--;
    if (ch === ',' && depth === 0) { out.push(cur.trim()); cur = ''; } else cur += ch;
  }
  if (cur.trim() !== '') out.push(cur.trim());
  return out;
}

/** Tìm mọi lệnh `call NAME(args)` trong text, trả về mảng đối số. */
export function findCalls(text, name) {
  const res = [];
  const re = new RegExp(`call\\s+${name}\\s*\\(`, 'g');
  let m;
  while ((m = re.exec(text))) {
    let i = re.lastIndex, depth = 1, s = i;
    while (i < text.length && depth > 0) {
      if (text[i] === '(') depth++;
      if (text[i] === ')') depth--;
      i++;
    }
    res.push(splitArgs(text.slice(s, i - 1)));
  }
  return res;
}

/** Hàm được gọi/tham chiếu trong text: `call f(`, `function f`, `f(` trong biểu thức. */
export function referencedFunctions(text, functions) {
  const seen = new Set();
  for (const m of text.matchAll(/\b(?:function\s+)?([A-Za-z_][A-Za-z0-9_]*)\b/g)) {
    if (functions.has(m[1])) seen.add(m[1]);
  }
  return seen;
}
