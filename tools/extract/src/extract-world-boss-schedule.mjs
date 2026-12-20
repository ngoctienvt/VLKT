/**
 * Lịch boss thế giới từ JASS gốc (edpy1):
 *  - Vvf(chu kỳ, fn) → boss Hoàng Kim: fn gọi VbN('unit', rect, thời gian tồn tại, ô TAB) mỗi chu kỳ (med8/lKzoh xoá khi hết giờ).
 *  - Vvp(giây, fn)   → boss thế giới một lần: fn tạo unit tại rect, không hồi sinh (không lưu S6O/S6n).
 * Ghi game/Content/world-bosses.json (toạ độ WC3).
 */
import fs from 'fs';
import path from 'path';

const ROOT = process.env.VLKT_ROOT || 'E:/VoLamKyTruyen';
const jass = fs.readFileSync(path.join(ROOT, 'data/raw/war3map.readable.j'), 'utf8');
const lines = jass.split(/\r?\n/);
const num = s => { s = s.trim(); return s.startsWith('$') ? parseInt(s.slice(1), 16) : parseFloat(s); };

function fnBody(name) {
  const i = lines.findIndex(l => l.startsWith(`function ${name} `));
  if (i < 0) throw new Error(`thiếu hàm ${name}`);
  const out = [];
  for (let k = i + 1; k < lines.length && lines[k] !== 'endfunction'; k++) out.push(lines[k]);
  return out;
}

const rects = {};
for (const l of fnBody('CreateRegions')) {
  const m = l.match(/^set\s+(\w+)\s*=\s*Rect\(([-0-9.]+),([-0-9.]+),([-0-9.]+),([-0-9.]+)\)/);
  if (m) rects[m[1]] = { x: (num(m[2]) + num(m[4])) / 2, y: (num(m[3]) + num(m[5])) / 2 };
}
const rectOf = name => { if (!rects[name]) throw new Error(`thiếu rect ${name}`); return rects[name]; };

const hoangKim = [], once = [];
for (const l of fnBody('edpy1')) {
  const m = l.match(/^call (Vvf|Vvp)\((\$?[0-9A-F.]+),function (\w+)\)/);
  if (!m) continue;
  const [, kind, t, fn] = m;
  const body = fnBody(fn);
  const announce = body.map(b => b.match(/call V5Y\("(.*)",\d+\)/)).find(Boolean)?.[1] ?? '';
  if (kind === 'Vvf') {
    const v = body.map(b => b.match(/call VbN\('(\w{4})'(?:\/\*(.*?)\*\/)?,GetRectCenterX\((\w+)(\[mZ\])?\),.*?,(\$?[0-9A-F]+),(\d+)\)/)).find(Boolean);
    if (!v) throw new Error(`${fn}: không thấy VbN`);
    const [, unitId, name, rect, isArray, life, slot] = v;
    const spawns = isArray
      ? body.filter(b => /^set VOB\[\d+\]=/.test(b)).map(b => rectOf(b.split('=')[1].trim()))
      : [rectOf(rect)];
    hoangKim.push({ slot: +slot, unitId, name, periodSeconds: num(t), lifetimeSeconds: num(life), announce, spawns,
      source: `jass:edpy1 Vvf(${t}) → ${fn} VbN(…,${life},${slot})` });
  } else {
    const v = body.map(b => b.match(/CreateUnit\(cY,'(\w{4})'(?:\/\*(.*?)\*\/)?,GetRectCenterX\((\w+)\)/)).find(Boolean);
    if (!v) throw new Error(`${fn}: không thấy CreateUnit`);
    const [, unitId, name, rect] = v;
    once.push({ unitId, name, atSeconds: num(t), announce, spawn: rectOf(rect), source: `jass:edpy1 Vvp(${t}) → ${fn}` });
  }
}
hoangKim.sort((a, b) => a.slot - b.slot);

// Cao Thủ Môn Phái (mBs7d → Vvf(1063, tntq)): NPC khiêu chiến xuất hiện 600s tại một trong 10 rect; zXz đổi NPC thành boss S2z[c8].
const caoThuPeriod = num(fnBody('mBs7d').find(l => l.startsWith('call Vvf(')).match(/Vvf\((\$?[0-9A-F]+),/)[1]);
const s2z = {};
for (const l of fnBody('zXz')) { const m = l.match(/^set S2z\[(\d+)\]='(\w{4})'/); if (m) s2z[+m[1]] = m[2]; }
const caoThu = [];
{
  const body = fnBody('tntq');
  let rect = null, announce = '';
  for (const l of body) {
    let m;
    if ((m = l.match(/^set mH=(\w+)$/)) && m[1] !== 'null') rect = m[1];
    else if ((m = l.match(/call V5Y\("(.*)",\d+\)/))) announce = m[1];
    else if ((m = l.match(/call zXL\('(\w{4})'(?:\/\*(.*?)\*\/)?,/))) {
      const index = caoThu.length + 1;
      caoThu.push({ index, npcUnitId: m[1], name: m[2] ?? '', bossUnitId: s2z[index], announce, spawn: rectOf(rect) });
    }
  }
}
const zxl = fnBody('zXL').join('\n'), zxv = fnBody('zXV').join('\n');
const caoThuInfo = {
  periodSeconds: caoThuPeriod,
  npcLifetimeSeconds: num(zxl.match(/set VBA\[lr\]=(\$?[0-9A-F]+)/)[1]),
  fightLifetimeSeconds: num(zxv.match(/set S2E\[lr\]=(\$?[0-9A-F]+)/)[1]),
  entries: caoThu,
  source: 'jass:mBs7d/tntq/zXL/zXz/zXV',
};
if (caoThu.length !== 10) throw new Error('Cao Thủ: cần 10 NPC');
once.sort((a, b) => a.atSeconds - b.atSeconds);
const out = { source: 'war3map.readable.j edpy1 / med8 / lKzoh', hoangKim, once, caoThu: caoThuInfo };
const dest = path.join(path.dirname(new URL(import.meta.url).pathname), '../../../game/Content/world-bosses.json');
fs.writeFileSync(dest, JSON.stringify(out, null, 2) + '\n', 'utf8');
console.log(`world-bosses: ${hoangKim.length} Hoàng Kim, ${once.length} một lần`);
