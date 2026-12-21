// Extracts the map's walk-on teleport portals (city gates etc.) from war3map.readable.j.
// In the original map, function sv3h8 registers `Vvb(rect, handler)` enter-rect triggers; each handler calls
// `z1I(GetTriggerUnit(), destRect)`, which moves a HERO to the destination rect centre. City walls are solid
// pathing blockers, so these portals are the only way through the gates.
// Output: data/raw/map-portals.json -> [{ id, srcX, srcZ, halfW, halfD, dstX, dstZ }] in Godot metres.
import fs from 'node:fs';
import path from 'node:path';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const jass = fs.readFileSync(path.join(RAW_DIR, 'war3map.readable.j'), 'utf8');
const lines = jass.split(/\r?\n/);

// Global rect definitions: `set NAME=Rect(minX,minY,maxX,maxY)`
const rects = new Map();
for (const l of lines) {
  const m = /^set (\w+)=Rect\((-?[\d.]+),(-?[\d.]+),(-?[\d.]+),(-?[\d.]+)\)/.exec(l);
  if (m) rects.set(m[1], [+m[2], +m[3], +m[4], +m[5]]);
}

// Handler -> destination rect: `function NAME takes nothing ... call z1I(lA,DEST)`
const handlerDest = new Map();
for (let i = 0; i < lines.length; i++) {
  const m = /^function (\w+) takes nothing returns nothing$/.exec(lines[i]);
  if (!m) continue;
  for (let k = i + 1; k < i + 5 && k < lines.length; k++) {
    const d = /^call z1I\(lA,(\w+)\)$/.exec(lines[k]);
    if (d) { handlerDest.set(m[1], d[1]); break; }
    if (lines[k] === 'endfunction') break;
  }
}

const start = lines.findIndex(l => l === 'function sv3h8 takes nothing returns nothing');
if (start < 0) throw new Error('portal registration function sv3h8 not found');
const portals = [];
for (let i = start + 1; i < lines.length && lines[i] !== 'endfunction'; i++) {
  const m = /^call Vvb\((\w+),function (\w+)\)$/.exec(lines[i]);
  if (!m) continue;
  const src = rects.get(m[1]);
  const destName = handlerDest.get(m[2]);
  const dst = destName && rects.get(destName);
  if (!src || !dst) { console.warn(`[portals] skip ${m[1]} -> ${m[2]} (${destName})`); continue; }
  const r2 = v => Math.round(v * 100) / 100;
  portals.push({
    id: `${m[1]}->${destName}`,
    srcX: r2((src[0] + src[2]) / 2 / 64), srcZ: r2(-(src[1] + src[3]) / 2 / 64),
    halfW: r2((src[2] - src[0]) / 2 / 64), halfD: r2((src[3] - src[1]) / 2 / 64),
    dstX: r2((dst[0] + dst[2]) / 2 / 64), dstZ: r2(-(dst[1] + dst[3]) / 2 / 64)
  });
}
fs.writeFileSync(path.join(RAW_DIR, 'map-portals.json'), JSON.stringify(portals, null, 1));
console.log(`[portals] ${portals.length} portals -> map-portals.json`);
