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

// zCw: thưởng hạ boss thế giới (creep CREEP_BOSS_THE_GIOI), mỗi nhánh 'unit' một danh sách thao tác.
//  VsS(lk,N*Fh) → bạc người hạ; zC9(dv,bạc,_,hb) → cả đội: danh vọng, bạc×Fh, hoạt bát; VN4/zo5 → rơi vật phẩm (zo5 kèm % ),
//  zok(code) → trang bị (zCx = Tuyệt Thế môn phái, ngẫu nhiên 6101..6118 nếu chưa dùng Thần Binh Phù); Vby(cấp,_,_,%) → Linh Uẩn Phù;
//  GetRandomInt(a,b) + SaveInteger(Xp,slot) → đá (1 Mảnh Thiên Thạch, 2 Thiên Thạch, 3 Tinh Thạch) cho người hạ.
// Bỏ qua: Vbd (Hiệp Khách Hành), CreateItem($13B) (mã loại vật phẩm không hợp lệ), nhánh Bộ Phi Yên (n0E7, thưởng theo bậc: Core/BoPhiYen.cs).
// cHf6 → followUps bên dưới.
const killRewards = {};
{
  const ival = s => { s = s.trim(); const r = s.match(/^GetRandomInt\((\$?[0-9A-F]+),(\$?[0-9A-F]+)\)$/); return r ? [num(r[1]), num(r[2])] : [num(s), num(s)]; };
  let cur = null, chance = 100, roll = null;
  for (const l of fnBody('zCw')) {
    let m;
    if ((m = l.match(/^(?:if|elseif) lw=='(\w{4})'/))) { cur = m[1] === 'n0E7' ? null : (killRewards[m[1]] = { killerSilver: 0, party: null, items: [], gear: [], linhUan: [], stones: [] }); chance = 100; continue; }
    if (!cur) continue;
    if ((m = l.match(/^if GetRandomReal\(0,\$64\)<=(\$?[0-9A-F]+) then$/))) { chance = num(m[1]); continue; }
    if (l === 'endif') { chance = 100; continue; }
    if ((m = l.match(/^call VsS\(lk,(\d+)\*Fh,dl\)$/)) || (m = l.match(/^call VsS\(lk,Fh,dl\)$/))) { cur.killerSilver += (m[1] ? +m[1] : 1) * 1000; continue; }
    if ((m = l.match(/^call zC9\((\$?[0-9A-F]+),(\d+),SFV,(\d+)\)$/))) { cur.party = { danhVong: num(m[1]), silver: +m[2] * 1000, hoatBat: +m[3] }; continue; }
    if ((m = l.match(/^call VN4\((.+?),c7,cZ,1\)$/))) { const [a, b] = ival(m[1]); cur.items.push({ min: a, max: b, chancePct: chance }); continue; }
    if ((m = l.match(/^call zo5\((.+?),c7,cZ,(\$?[0-9A-F]+)\)$/))) { const [a, b] = ival(m[1]); cur.items.push({ min: a, max: b, chancePct: num(m[2]) }); continue; }
    if ((m = l.match(/^call zok\(zCx\(lk\),0,0,0,c7,cZ\)$/))) { cur.gear.push({ tuyetThe: true, min: 6101, max: 6118, chancePct: chance }); continue; }
    if ((m = l.match(/^call zok\((.+?),0,0,0,c7,cZ\)$/))) { const [a, b] = ival(m[1]); cur.gear.push({ min: a, max: b, chancePct: chance }); continue; }
    if ((m = l.match(/^call Vby\((\d+),c7,cZ,(\$?[0-9A-F]+)\)$/))) { cur.linhUan.push({ tier: +m[1], chancePct: num(m[2]) }); continue; }
    if ((m = l.match(/^set mZ=GetRandomInt\((\$?[0-9A-F]+),(\$?[0-9A-F]+)\)$/))) { roll = [num(m[1]), num(m[2])]; continue; }
    if ((m = l.match(/^call SaveInteger\(la,z7w\(Xp,lk\),(\d),LoadInteger\(la,z7w\(Xp,lk\),\d\)\+mZ\)$/))) { cur.stones.push({ slot: +m[1], min: roll[0], max: roll[1] }); continue; }
  }
  if (Object.keys(killRewards).length < 25) throw new Error('zCw: thiếu boss');
}
// cHf6 (gọi trong nhánh zCw của boss nào thì boss đó là mốc): timer R2I(N/flaj) lần × flaj giây → qc24 tạo boss ở rect, sống R2I(M/flaj)×flaj giây,
// hết giờ vPddw xoá và rao. Hằng unit (VA3) đọc từ khai báo "constant integer".
const followUps = [];
{
  let boss = null;
  const consts = {};
  for (const l of lines) { const m = l.match(/^constant integer (\w+)='(\w{4})'/); if (m) consts[m[1]] = m[2]; }
  const secs = body => { const m = body.map(b => b.match(/^set \w+\[lr\]=R2I\((\$?[0-9A-F]+)\/flaj\)$/)).find(Boolean); return num(m[1]); };
  const say = body => body.map(b => b.match(/^call V5Y\("(.+?)",\d+\)$/)).find(Boolean)?.[1] ?? '';
  for (const l of fnBody('zCw')) {
    const m = l.match(/^(?:if|elseif) lw=='(\w{4})'/);
    if (m) { boss = m[1]; continue; }
    if (l !== 'call cHf6()') continue;
    const timer = fnBody('cHf6');
    const tick = timer.map(b => b.match(/function (\w+)\)$/)).find(Boolean)[1];
    const spawnFn = fnBody(tick).map(b => b.match(/^call (\w+)\(\)$/)).find(b => b && b[1] !== 'jkya')[1];
    const sb = fnBody(spawnFn);
    const cu = sb.map(b => b.match(/CreateUnit\(cY,(\w+),GetRectCenterX\((\w+)\)/)).find(Boolean);
    const unitId = consts[cu[1]] ?? cu[1];
    const tickFn = sb.map(b => b.match(/function (\w+)\)$/)).find(Boolean)[1];
    const name = (lines.find(x => x.includes(`'${unitId}'/*`)) ?? '').match(new RegExp(`'${unitId}'/\\*(.+?)\\*/`))?.[1] ?? unitId;
    followUps.push({ afterKill: boss, delaySeconds: secs(timer), unitId, name, spawn: rectOf(cu[2]), lifetimeSeconds: secs(sb),
      announce: say(sb), despawnAnnounce: say(fnBody(tickFn)), source: `jass:zCw ${boss} → cHf6 → ${spawnFn}` });
  }
}
once.sort((a, b) => a.atSeconds - b.atSeconds);
const out = { source: 'war3map.readable.j edpy1 / med8 / lKzoh', hoangKim, once, followUps, caoThu: caoThuInfo, killRewards };
const dest = path.join(path.dirname(new URL(import.meta.url).pathname), '../../../game/Content/world-bosses.json');
fs.writeFileSync(dest, JSON.stringify(out, null, 2) + '\n', 'utf8');
console.log(`world-bosses: ${hoangKim.length} Hoàng Kim, ${once.length} một lần`);
