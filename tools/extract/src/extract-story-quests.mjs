// Trích logic nhiệm vụ cốt truyện (lY) từ JASS thành cây lệnh để game chạy lại đúng như bản gốc.
//   z_y  : hội thoại NPC (menu "Nhiệm Vụ", Szw = mã NPC)
//   zfx  : hạ quái thường (lw = mã quái)
//   zfw  : hạ boss TAUREN (lw = mã boss)
// cùng bảng lZ (số bước), EU (tên chuỗi), và các hàm triệu hồi boss nhiệm vụ (CreateUnit tại tâm rect, sống 300 s).
// Chạy: VLKT_ROOT=<repo> node tools/extract/src/extract-story-quests.mjs [đường dẫn JASS]
import fs from 'node:fs';
import path from 'node:path';

const root = process.env.VLKT_ROOT || process.cwd();
const jassPath = process.argv[2] || [path.join(root, 'data/raw/war3map.readable.j'), path.join(root, 'VLKT v2.396_decoded.j')].find(p => fs.existsSync(p));
if (!jassPath) throw new Error('Không tìm thấy war3map.readable.j');
const src = fs.readFileSync(jassPath, 'utf8');
const lines = src.split(/\r?\n/);

function fnBody(name) {
  const start = lines.findIndex(l => l.startsWith(`function ${name} takes`));
  if (start < 0) throw new Error(`thiếu hàm ${name}`);
  const out = [];
  for (let i = start + 1; i < lines.length; i++) {
    if (lines[i].startsWith('endfunction')) break;
    out.push(lines[i]);
  }
  return out;
}

// ---------------- tokenizer ----------------
function tokenize(s) {
  const t = [];
  let i = 0;
  while (i < s.length) {
    const c = s[i];
    if (c === ' ' || c === '\t') { i++; continue; }
    if (s.startsWith('/*', i)) { const e = s.indexOf('*/', i + 2); i = e < 0 ? s.length : e + 2; continue; }
    if (s.startsWith('//', i)) break;
    if (c === '"') {
      let j = i + 1, v = '';
      while (j < s.length && s[j] !== '"') { if (s[j] === '\\') { v += s[j + 1]; j += 2; } else v += s[j++]; }
      t.push({ k: 'str', v }); i = j + 1; continue;
    }
    if (c === "'") { const j = s.indexOf("'", i + 1); t.push({ k: 'raw', v: s.slice(i + 1, j) }); i = j + 1; continue; }
    if (c === '$') { let j = i + 1; while (/[0-9A-Fa-f]/.test(s[j])) j++; t.push({ k: 'num', v: parseInt(s.slice(i + 1, j), 16) }); i = j; continue; }
    if (/[0-9.]/.test(c) && /[0-9.]/.test(s[i + 1] ?? '') || /[0-9]/.test(c)) {
      let j = i; while (/[0-9.]/.test(s[j] ?? '')) j++;
      const txt = s.slice(i, j);
      t.push(txt.includes('.') ? { k: 'real', v: parseFloat(txt.endsWith('.') ? txt + '0' : txt) } : { k: 'num', v: parseInt(txt, 10) });
      i = j; continue;
    }
    if (/[A-Za-z_]/.test(c)) { let j = i; while (/[A-Za-z0-9_]/.test(s[j] ?? '')) j++; t.push({ k: 'id', v: s.slice(i, j) }); i = j; continue; }
    const two = s.slice(i, i + 2);
    if (['==', '!=', '>=', '<='].includes(two)) { t.push({ k: 'op', v: two }); i += 2; continue; }
    t.push({ k: 'op', v: c }); i++;
  }
  return t;
}

// ---------------- expression parser ----------------
function parseExpr(tokens) {
  let p = 0;
  const peek = () => tokens[p];
  const eat = (v) => { const x = tokens[p]; if (v !== undefined && x?.v !== v) throw new Error(`cần ${v}, gặp ${x?.v} trong ${tokens.map(q => q.v).join(' ')}`); p++; return x; };
  const isOp = (v) => peek() && (peek().k === 'op' || peek().k === 'id') && peek().v === v;
  function orE() { let l = andE(); while (isOp('or')) { eat(); l = { k: 'or', l, r: andE() }; } return l; }
  function andE() { let l = notE(); while (isOp('and')) { eat(); l = { k: 'and', l, r: notE() }; } return l; }
  function notE() { if (isOp('not')) { eat(); return { k: 'not', e: notE() }; } return cmpE(); }
  function cmpE() {
    let l = addE();
    while (peek()?.k === 'op' && ['==', '!=', '>=', '<=', '>', '<'].includes(peek().v)) { const op = eat().v; l = { k: 'bin', op, l, r: addE() }; }
    return l;
  }
  function addE() { let l = mulE(); while (peek()?.k === 'op' && ['+', '-'].includes(peek().v)) { const op = eat().v; l = { k: 'bin', op, l, r: mulE() }; } return l; }
  function mulE() { let l = unE(); while (peek()?.k === 'op' && ['*', '/'].includes(peek().v)) { const op = eat().v; l = { k: 'bin', op, l, r: unE() }; } return l; }
  function unE() { if (peek()?.k === 'op' && peek().v === '-') { eat(); return { k: 'neg', e: unE() }; } return prim(); }
  function args() { eat('('); const a = []; if (!(peek().k === 'op' && peek().v === ')')) { a.push(orE()); while (peek().v === ',') { eat(); a.push(orE()); } } eat(')'); return a; }
  function prim() {
    const x = eat();
    if (x.k === 'num') return { k: 'int', v: x.v };
    if (x.k === 'real') return { k: 'real', v: x.v };
    if (x.k === 'str') return { k: 'str', v: x.v };
    if (x.k === 'raw') return { k: 'raw', v: x.v };
    if (x.k === 'op' && x.v === '(') { const e = orE(); eat(')'); return e; }
    if (x.k === 'id') {
      if (x.v === 'null') return { k: 'null' };
      if (x.v === 'true' || x.v === 'false') return { k: 'bool', v: x.v === 'true' };
      if (peek()?.v === '(') return simplifyCall(x.v, args());
      if (peek()?.v === '[') { eat('['); const i = orE(); eat(']'); return { k: 'idx', n: x.v, i }; }
      return { k: 'var', n: x.v };
    }
    throw new Error(`token lạ ${JSON.stringify(x)}`);
  }
  const e = orE();
  if (p !== tokens.length) throw new Error(`thừa token: ${tokens.slice(p).map(q => q.v).join(' ')}`);
  return e;
}

// LoadInteger(la,z7w(T,lk),i) → bảng nhiệm vụ theo người chơi
function tableOf(a) {
  return a.length === 3 && a[0].k === 'var' && a[0].n === 'la' && a[1].k === 'call' && a[1].f === 'z7w'
    && a[1].a[0].k === 'var' && a[1].a[1].k === 'var' && a[1].a[1].n === 'lk' ? a[1].a[0].n : null;
}
function simplifyCall(f, a) {
  if (f === 'LoadInteger') { const tab = tableOf(a); if (tab) return { k: 'q', tab, i: a[2] }; }
  return { k: 'call', f, a };
}

// ---------------- statement parser ----------------
const DROP_CALLS = new Set(['SaveStr', 'SetItemUserData', 'Vfl']);
function parseBlock(src) {
  let p = 0;
  function block(stop) {
    const out = [];
    while (p < src.length) {
      const raw = src[p].trim();
      const kw = raw.split(/[\s(=]/)[0];
      if (stop.includes(kw)) return out;
      p++;
      if (!raw) continue;
      if (kw === 'if') {
        const br = [{ c: parseExpr(tokenize(raw.slice(3, raw.lastIndexOf(' then')))), b: block(['elseif', 'else', 'endif']) }];
        let els;
        for (;;) {
          const r = src[p].trim(); const k = r.split(/[\s(]/)[0]; p++;
          if (k === 'elseif') br.push({ c: parseExpr(tokenize(r.slice(7, r.lastIndexOf(' then')))), b: block(['elseif', 'else', 'endif']) });
          else if (k === 'else') els = block(['endif']);
          else if (k === 'endif') break;
        }
        out.push(els ? { t: 'if', br, els } : { t: 'if', br });
      } else if (kw === 'call') {
        const e = parseExpr(tokenize(raw.slice(5)));
        if (e.k !== 'call') throw new Error(raw);
        if (DROP_CALLS.has(e.f)) continue;
        if (e.f === 'SaveInteger') {
          const tab = tableOf(e.a.slice(0, 3).length === 3 ? [e.a[0], e.a[1], e.a[2]] : []);
          if (tab) { out.push({ t: 'save', tab, i: e.a[2], v: e.a[3] }); continue; }
        }
        out.push({ t: 'call', f: e.f, a: e.a });
      } else if (kw === 'set') {
        const m = raw.match(/^set\s+([A-Za-z0-9_]+)(\[(.*?)\])?\s*=(.*)$/);
        if (!m) throw new Error(raw);
        if (m[1] === 'lA' || m[1] === 'BL') continue; // dọn handle cuối hàm
        out.push({ t: 'set', v: m[1], e: parseExpr(tokenize(m[4])) });
      } else if (kw === 'local') {
        continue; // lk / Szw / Fg do runtime cung cấp
      } else if (kw === 'return') {
        out.push({ t: 'return' });
      } else throw new Error(`không hiểu dòng: ${raw}`);
    }
    return out;
  }
  return block([]);
}

// ---------------- data ----------------
const arrInit = (name) => {
  const m = {};
  for (const l of lines) {
    const r = l.match(new RegExp(`^set ${name}\\[(\\d+)\\]=(.*)$`));
    if (r) m[+r[1]] = r[2];
  }
  return m;
};
const lZ = Object.fromEntries(Object.entries(arrInit('lZ')).map(([k, v]) => [k, +v]));
const EU = Object.fromEntries(Object.entries(arrInit('EU')).map(([k, v]) => {
  const s = v.match(/^"([^"]*)"$/); return [k, s ? s[1] : null];
}));

const sandbox = JSON.parse(fs.readFileSync(path.join(root, 'game/Content/sandbox.json'), 'utf8'));
const chains = {};
for (const [k, max] of Object.entries(lZ)) {
  const sq = (sandbox.quests || []).find(q => q.id === +k);
  chains[k] = {
    name: EU[k] || sq?.title || `Nhiệm vụ ${k}`,
    steps: max,
    level: sq?.level ?? 0,
    npc: sq?.npc ?? '',
    location: sq?.location ?? '',
    stepText: (sq?.steps || []).map(s => s.description || s.title || ''),
  };
}

const talk = parseBlock(fnBody('z_y'));
const creepKill = parseBlock(fnBody('zfx'));
const bossKill = parseBlock(fnBody('zfw'));

// Hàm triệu hồi boss nhiệm vụ: set G=CreateUnit(cY,'xxxx',GetRectCenterX(R),GetRectCenterY(R),$10E), sống $12C giây.
const rects = {};
for (const l of lines) {
  const r = l.match(/^set ([A-Za-z0-9_]+)=Rect\((-?[\d.]+),(-?[\d.]+),(-?[\d.]+),(-?[\d.]+)\)$/);
  if (r) rects[r[1]] = [+r[2], +r[3], +r[4], +r[5]];
}
const called = new Set();
const walk = (n) => {
  if (Array.isArray(n)) return n.forEach(walk);
  if (n && typeof n === 'object') { if ((n.t === 'call' || n.k === 'call') && n.a?.length === 0) called.add(n.f); Object.values(n).forEach(walk); }
};
[talk, creepKill, bossKill].forEach(walk);
const spawns = {};
for (const f of called) {
  const body = fnBody(f).join('\n');
  const m = body.match(/set ([A-Za-z0-9_]+)=CreateUnit\(cY,'(\w{4})'[^,]*,GetRectCenterX\((\w+)\),GetRectCenterY\(\3\),([^)]+)\)/);
  const life = body.match(/set \w+\[lr\]=(\$?[0-9A-F]+)/);
  const hide = body.match(/call z_4\((\w+),false,(\d+)\)/);
  if (!m) throw new Error(`hàm ${f} không phải triệu hồi boss`);
  const r = rects[m[3]];
  spawns[f] = {
    global: m[1], unit: m[2], x: (r[0] + r[2]) / 2, y: (r[1] + r[3]) / 2, facing: 270,
    seconds: life ? (life[1].startsWith('$') ? parseInt(life[1].slice(1), 16) : +life[1]) : 300,
    hidesNpcInRect: !!hide,
  };
}

// Bước nhiệm vụ "đi tới nơi": Vvb(rect, function f) đăng ký TriggerRegisterEnterRegion; thân f có z_k.
// (z1I = dịch chuyển cổng, game đã làm qua map-portals.json nên bỏ khỏi cây lệnh.)
const regions = [];
for (const l of lines) {
  const r = l.match(/^call Vvb\((\w+),function (\w+)\)$/);
  if (!r) continue;
  const body = fnBody(r[2]);
  if (!body.some(b => b.includes('call z_k('))) continue;
  const tree = parseBlock(body.filter(b => !/^call z1I\(/.test(b) && !/^set lA=null$/.test(b)));
  const cond = body.map(b => b.match(/^if LoadInteger\(la,z7w\(lY,lk\),(\d+)\)==(\d+) then$/)).find(Boolean);
  if (!cond || !rects[r[1]]) throw new Error(`trigger vùng ${r[2]} lạ`);
  const [x1, y1, x2, y2] = rects[r[1]];
  regions.push({ fn: r[2], rect: r[1], chain: +cond[1], step: +cond[2], x1, y1, x2, y2, body: tree });
}

const out = { source: 'JASS z_y / zfx / zfw (lY = bước nhiệm vụ, E9 / m8 = bộ đếm)', chains, spawns, talk, creepKill, bossKill, regions };
const dest = path.join(root, 'game/Content/story-quests.json');
fs.writeFileSync(dest, JSON.stringify(out) + '\n');
console.log(`story-quests.json: ${Object.keys(chains).length} chuỗi, ${Object.keys(spawns).length} boss triệu hồi, ${regions.length} vùng, ${(fs.statSync(dest).size / 1024).toFixed(0)} KB`);
