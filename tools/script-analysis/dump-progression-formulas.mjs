/** Source-faithful dump of equipment, socket, tempering, Kim Xà and kinh mach JASS logic. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const OUT = path.join(ROOT, 'data/raw/sandbox-dump');
const src = fs.readFileSync(path.join(ROOT, 'data/_spike/war3map.deob.j'), 'utf8');
const lines = src.split(/\r?\n/);
const functions = [];
let fn = null;
for (let i = 0; i < lines.length; i++) {
  const head = lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
  if (head) fn = { name: head[1], params: head[2], returns: head[3], startLine: i + 1, lines: [] };
  if (!fn) continue;
  fn.lines.push(lines[i]);
  if (lines[i].trim() === 'endfunction') {
    fn.endLine = i + 1;
    fn.source = fn.lines.join('\n');
    fn.calls = [...new Set([...fn.source.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(m => m[1]))];
    functions.push(fn); fn = null;
  }
}
const terms = {
  sockets: /khảm|đá quý|socket/i,
  tempering: /cường hóa|thiên thạch|luyện lô/i,
  kim_xa: /kim xà|kimxa/i,
  kinh_mach: /kinh mạch|điểm kinh mạch/i,
  equipment_sets: /set bonus|bộ trang bị|trang bị sư môn/i,
};
const selected = {};
for (const [key, re] of Object.entries(terms)) {
  const direct = functions.filter(f => re.test(f.source));
  const names = new Set(direct.map(f => f.name));
  const queue = direct.flatMap(f => f.calls);
  while (queue.length) {
    const name = queue.pop();
    if (names.has(name)) continue;
    const called = functions.find(f => f.name === name);
    if (!called) continue;
    names.add(name); queue.push(...called.calls);
  }
  selected[key] = functions.filter(f => names.has(f.name)).map(({ name, params, returns, startLine, endLine, source }) => ({ name, params, returns, startLine, endLine, source }));
}
const codeSet = new Set();
for (const f of functions) for (const m of f.source.matchAll(/'([A-Za-z0-9]{4})'(?:\/\*([^*]*)\*\/)?/g)) {
  if (/kimxa|kim xà|ngoc|ngọc|socket|khảm|thien thach|thiên thạch/i.test(`${m[1]} ${m[2] ?? ''}`)) codeSet.add(m[1]);
}
const output = { source: 'data/_spike/war3map.deob.j', method: 'keyword seed + transitive JASS call closure', groups: selected,
  rawcodes: [...codeSet].sort(), counts: Object.fromEntries(Object.entries(selected).map(([k, v]) => [k, v.length])) };
fs.writeFileSync(path.join(OUT, 'progression-formulas-source.json'), JSON.stringify(output, null, 2) + '\n');
console.log(JSON.stringify(output.counts));
