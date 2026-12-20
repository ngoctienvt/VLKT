import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { parseDOO } from './parsers/doo.mjs';
import { tgaToRgba } from './parsers/blp.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const MODELS_DIR = path.join(RAW_DIR, 'models');
const NO_WALK_BIT = 0x02;

// Horizontal cross-section slice height (Godot meters): slices walls/pillars cleanly at torso height
// without projecting overhanging roofs, arches, bridges, or flat ground tiles onto walkable paths.
const SLICE_Y = 1.0;

// The map ships its real walls as pathing-blocker destructables (stamped exactly). The mesh-slice heuristic
// only fills in solid-looking doodads the author left WITHOUT any blocker around them (big rocks, trees...).
// Pass --no-mesh-heuristic to bake blockers only.
const USE_MESH_HEURISTIC = !process.argv.includes('--no-mesh-heuristic');

const SKIP_RE = /flower|plant|grass|crass|hoa|bush|bui|nen|san|floor|road|duong|bridge|cau|effect|aura|glow|water|nuoc|carpet|tham|cong|arch|gate|door|cua|trang\s*tri|trangtri|den|lantern|flag/i;
const INCLUDE_RE = /tuong|vach|wall|rao|nha|house|fangzi|fangwu|hangquan|duocdiem|trungtam|dien|lau|chua|thap|daily|phu|rock|stone|nui|cliff|tree|cay|bamboo|statue|bia|cot|tru/i;

const ZONE_SPAWNS_GODOT = [
  [-316, 328],
  [-260, 330],
  [-329.75, 71.25],
  [220, -220],
  [0, 0],
  [240, 336]
];

function clamp(v, lo, hi) {
  return v < lo ? lo : v > hi ? hi : v;
}

function mat4Identity() {
  return [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1];
}

function mat4Mul(a, b) {
  const out = new Array(16).fill(0);
  for (let col = 0; col < 4; col++) {
    for (let row = 0; row < 4; row++) {
      out[col * 4 + row] =
        a[0 * 4 + row] * b[col * 4 + 0] +
        a[1 * 4 + row] * b[col * 4 + 1] +
        a[2 * 4 + row] * b[col * 4 + 2] +
        a[3 * 4 + row] * b[col * 4 + 3];
    }
  }
  return out;
}

function mat4FromTRS(t, r, s) {
  const tx = t ? t[0] : 0, ty = t ? t[1] : 0, tz = t ? t[2] : 0;
  const qx = r ? r[0] : 0, qy = r ? r[1] : 0, qz = r ? r[2] : 0, qw = r ? r[3] : 1;
  const sx = s ? s[0] : 1, sy = s ? s[1] : 1, sz = s ? s[2] : 1;

  const x2 = qx + qx, y2 = qy + qy, z2 = qz + qz;
  const xx = qx * x2, xy = qx * y2, xz = qx * z2;
  const yy = qy * y2, yz = qy * z2, zz = qz * z2;
  const wx = qw * x2, wy = qw * y2, wz = qw * z2;

  return [
    (1 - (yy + zz)) * sx, (xy + wz) * sx, (xz - wy) * sx, 0,
    (xy - wz) * sy, (1 - (xx + zz)) * sy, (yz + wx) * sy, 0,
    (xz + wy) * sz, (yz - wx) * sz, (1 - (xx + yy)) * sz, 0,
    tx, ty, tz, 1
  ];
}

function transformPoint(m, x, y, z) {
  return [
    m[0] * x + m[4] * y + m[8] * z + m[12],
    m[1] * x + m[5] * y + m[9] * z + m[13],
    m[2] * x + m[6] * y + m[10] * z + m[14]
  ];
}

function readAccessor(gltf, bin, accessorIndex) {
  const acc = gltf.accessors[accessorIndex];
  const bv = gltf.bufferViews[acc.bufferView];
  const baseOffset = (bv.byteOffset || 0) + (acc.byteOffset || 0);
  const compCount = acc.type === 'VEC3' ? 3 : acc.type === 'SCALAR' ? 1 : 0;
  const compSize = acc.componentType === 5126 ? 4 : acc.componentType === 5123 ? 2 : acc.componentType === 5125 ? 4 : 1;
  const stride = bv.byteStride || (compCount * compSize);

  const out = acc.componentType === 5126 ? new Float32Array(acc.count * compCount) : new Uint32Array(acc.count * compCount);
  for (let i = 0; i < acc.count; i++) {
    const off = baseOffset + i * stride;
    for (let c = 0; c < compCount; c++) {
      const p = off + c * compSize;
      if (acc.componentType === 5126) out[i * compCount + c] = bin.readFloatLE(p);
      else if (acc.componentType === 5123) out[i * compCount + c] = bin.readUInt16LE(p);
      else if (acc.componentType === 5125) out[i * compCount + c] = bin.readUInt32LE(p);
      else out[i * compCount + c] = bin.readUInt8(p);
    }
  }
  return out;
}

/**
 * Extracts triangles (in local model Godot-meter coordinates) from a .glb file.
 * Returns Float32Array of [ax,ay,az, bx,by,bz, cx,cy,cz, ...].
 */
function loadGlbTriangles(glbPath) {
  if (!fs.existsSync(glbPath)) return null;
  const buf = fs.readFileSync(glbPath);
  if (buf.length < 20 || buf.toString('ascii', 0, 4) !== 'glTF') return null;

  const jsonLen = buf.readUInt32LE(12);
  const gltf = JSON.parse(buf.subarray(20, 20 + jsonLen).toString('utf8'));
  const binHeaderOff = 20 + jsonLen;
  if (binHeaderOff + 8 > buf.length) return null;
  const binLen = buf.readUInt32LE(binHeaderOff);
  const bin = buf.subarray(binHeaderOff + 8, binHeaderOff + 8 + binLen);

  const nodes = gltf.nodes || [];
  const meshes = gltf.meshes || [];
  const tris = [];

  function visitNode(nodeIdx, parentMat) {
    const node = nodes[nodeIdx];
    if (!node) return;
    const localMat = node.matrix ? node.matrix : mat4FromTRS(node.translation, node.rotation, node.scale);
    const worldMat = mat4Mul(parentMat, localMat);

    if (node.mesh !== undefined && meshes[node.mesh]) {
      const mesh = meshes[node.mesh];
      for (const prim of mesh.primitives || []) {
        if (prim.mode !== undefined && prim.mode !== 4) continue; // Triangles only
        if (prim.attributes?.POSITION === undefined) continue;
        const pos = readAccessor(gltf, bin, prim.attributes.POSITION);
        const idx = prim.indices !== undefined ? readAccessor(gltf, bin, prim.indices) : null;
        const triCount = idx ? Math.floor(idx.length / 3) : Math.floor(pos.length / 9);
        for (let t = 0; t < triCount; t++) {
          const i0 = idx ? idx[t * 3] : t * 3;
          const i1 = idx ? idx[t * 3 + 1] : t * 3 + 1;
          const i2 = idx ? idx[t * 3 + 2] : t * 3 + 2;
          const p0 = transformPoint(worldMat, pos[i0 * 3], pos[i0 * 3 + 1], pos[i0 * 3 + 2]);
          const p1 = transformPoint(worldMat, pos[i1 * 3], pos[i1 * 3 + 1], pos[i1 * 3 + 2]);
          const p2 = transformPoint(worldMat, pos[i2 * 3], pos[i2 * 3 + 1], pos[i2 * 3 + 2]);
          tris.push(p0[0], p0[1], p0[2], p1[0], p1[1], p1[2], p2[0], p2[1], p2[2]);
        }
      }
    }
    for (const child of node.children || []) {
      visitNode(child, worldMat);
    }
  }

  const sceneIdx = gltf.scene ?? 0;
  const rootNodes = (gltf.scenes && gltf.scenes[sceneIdx]?.nodes) || [];
  const identity = mat4Identity();
  for (const r of rootNodes) visitNode(r, identity);

  return new Float32Array(tris);
}

function pointInTri2D(px, pz, ax, az, bx, bz, cx, cz) {
  const v0x = cx - ax, v0z = cz - az;
  const v1x = bx - ax, v1z = bz - az;
  const v2x = px - ax, v2z = pz - az;
  const dot00 = v0x * v0x + v0z * v0z;
  const dot01 = v0x * v1x + v0z * v1z;
  const dot02 = v0x * v2x + v0z * v2z;
  const dot11 = v1x * v1x + v1z * v1z;
  const dot12 = v1x * v2x + v1z * v2z;
  const denom = dot00 * dot11 - dot01 * dot01;
  if (Math.abs(denom) < 1e-9) return false;
  const inv = 1 / denom;
  const u = (dot11 * dot02 - dot01 * dot12) * inv;
  const v = (dot00 * dot12 - dot01 * dot02) * inv;
  return u >= -0.02 && v >= -0.02 && (u + v) <= 1.02;
}

function distSqPointToSegment2D(px, pz, ax, az, bx, bz) {
  const dx = bx - ax, dz = bz - az;
  const lenSq = dx * dx + dz * dz;
  if (lenSq < 1e-9) return (px - ax) * (px - ax) + (pz - az) * (pz - az);
  const t = clamp(((px - ax) * dx + (pz - az) * dz) / lenSq, 0, 1);
  const projX = ax + t * dx, projZ = az + t * dz;
  return (px - projX) * (px - projX) + (pz - projZ) * (pz - projZ);
}

/** Red channel of a WC3 pathing texture = ground unwalkable (green = unflyable, blue = unbuildable). */
function loadPathTexMask(resolver, texPath) {
  const hit = resolver.read(texPath, { trackMissing: false });
  if (!hit) return null;
  try {
    const { width, height, data } = tgaToRgba(hit.buffer);
    const mask = new Uint8Array(width * height);
    for (let i = 0; i < width * height; i++) mask[i] = data[i * 4] > 127 ? 1 : 0;
    return { width, height, mask };
  } catch {
    return null;
  }
}

/** Size fallback when a blocker's texture cannot be read: YT?c are the 4x4 (large) variants. */
function fallbackMask(id) {
  if (id === 'YTab' || id === 'YTac') return null; // flier-only blockers: ground units walk through
  const n = /c$/i.test(id) ? 4 : 2;
  return { width: n, height: n, mask: new Uint8Array(n * n).fill(1) };
}

/**
 * Stamps every pathing-blocker destructable (YTpb, YTpc, YTfb...) into the grid the same way WC3 does:
 * texture pixels are 32-unit pathing cells centred on the destructable, rotated in 90 degree steps.
 * Writes into `target` and returns the number of cells newly marked NoWalk.
 */
async function stampPathingBlockers(target, W, H, tMeta, cellWc3, dtypes) {
  const resolver = new AssetResolver();
  await resolver.open();
  const dooHit = resolver.read('war3map.doo');
  if (!dooHit) throw new Error('war3map.doo not found');
  const { blockers } = parseDOO(dooHit.buffer);

  const maskCache = new Map();
  let stamped = 0;
  let newly = 0;
  for (const b of blockers) {
    let m = maskCache.get(b.id);
    if (m === undefined) {
      const tex = dtypes[b.id]?.pathTex;
      m = (tex && tex !== 'none' ? loadPathTexMask(resolver, tex) : null) ?? fallbackMask(b.id);
      maskCache.set(b.id, m);
    }
    if (!m) continue;

    const rot = ((Math.round((b.angle || 0) / (Math.PI / 2)) % 4) + 4) % 4;
    const rw = rot % 2 === 0 ? m.width : m.height;
    const rh = rot % 2 === 0 ? m.height : m.width;
    const left = Math.round((b.x - tMeta.offsetX) / cellWc3 - rw / 2);
    const bottom = Math.round((b.y - tMeta.offsetY) / cellWc3 - rh / 2);

    for (let v = 0; v < rh; v++) {
      for (let u = 0; u < rw; u++) {
        // (u, v): rotated footprint coords, v grows northwards. Map back to texture pixel (tx, ty top-down).
        let tx, tyUp;
        if (rot === 0) { tx = u; tyUp = v; }
        else if (rot === 1) { tx = v; tyUp = m.height - 1 - u; }
        else if (rot === 2) { tx = m.width - 1 - u; tyUp = m.height - 1 - v; }
        else { tx = m.width - 1 - v; tyUp = u; }
        const ty = m.height - 1 - tyUp;
        if (!m.mask[ty * m.width + tx]) continue;
        const px = left + u, py = bottom + v;
        if (px < 0 || px >= W || py < 0 || py >= H) continue;
        const idx = py * W + px;
        if ((target[idx] & NO_WALK_BIT) === 0) newly++;
        target[idx] |= NO_WALK_BIT;
      }
    }
    stamped++;
  }
  console.log(`[bake-pathing] Pathing blockers: ${stamped}/${blockers.length} stamped, ${newly} cells newly blocked`,
    Object.fromEntries([...maskCache].map(([k, v]) => [k, v ? `${v.width}x${v.height}` : 'walkable'])));
  return newly;
}

async function main() {
  const t0 = Date.now();
  const pathMeta = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'pathing.json'), 'utf8'));
  const tMeta = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'terrain.json'), 'utf8'));
  const origWpm = fs.readFileSync(path.join(RAW_DIR, 'pathing.bin'));
  const doodads = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'doodads.json'), 'utf8')).doodads;
  const dtypes = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'doodad-types.json'), 'utf8'));
  const worldSpawns = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'world-spawns.json'), 'utf8'));

  const W = pathMeta.width;
  const H = pathMeta.height;
  const cellWc3 = tMeta.tileSize / 4; // 32 WC3 units = 0.5 Godot meters
  const cellMeters = cellWc3 / 64;    // 0.5m
  const baked = new Uint8Array(origWpm);
  // Real map walls are stamped into their own mask first: the heuristic consults it, and the mask is merged
  // AFTER the safety carve so the carve never punches holes in real walls next to NPCs.
  const blockerMask = new Uint8Array(W * H);
  const blockerCells = await stampPathingBlockers(blockerMask, W, H, tMeta, cellWc3, dtypes);
  let coveredByBlockers = 0;

  const glbCache = new Map();
  let bakedDoodads = 0;
  let skippedDoodads = 0;
  let newlyBlockedCells = 0;

  // WorldManager uses Basis.FromEuler(0, angle, 0).Scaled(sx, sy, sz)
  // In Godot 4: Basis.Scaled(v) multiplies rows by v -> x' = sx*(x*cos + z*sin), y' = sy*y, z' = sz*(-x*sin + z*cos)
  // Half a cell: slice lines become 8-connected solid walls (no diagonal leaks) instead of dotted snag lines.
  const edgePadSq = (cellMeters * 0.5) * (cellMeters * 0.5);

  for (const d of USE_MESH_HEURISTIC ? doodads : []) {
    const dt = dtypes[d.id];
    if (!dt || !dt.file) { skippedDoodads++; continue; }
    if (dt.walkable === true) { skippedDoodads++; continue; }
    if (dt.pathTex && dt.pathTex !== 'none') { skippedDoodads++; continue; }

    const label = `${dt.name || ''} ${dt.file || ''}`;
    if (SKIP_RE.test(label) || !INCLUDE_RE.test(label)) { skippedDoodads++; continue; }

    let tris = glbCache.get(d.id);
    if (tris === undefined) {
      let rel = dt.file.replace(/\\/g, '/').replace(/^\/+/, '');
      if (/\.(mdx|mdl)$/i.test(rel)) rel = rel.slice(0, -4);
      const glbPath = path.join(MODELS_DIR, rel + '.glb');
      tris = loadGlbTriangles(glbPath);
      glbCache.set(d.id, tris);
    }
    if (!tris || tris.length === 0) { skippedDoodads++; continue; }

    const gx0 = d.x / 64;
    const gz0 = -d.y / 64;
    const sx = clamp(d.scale?.[0] ?? 1, 0.2, 4.0);
    const sz = clamp(d.scale?.[1] ?? 1, 0.2, 4.0);
    const sy = clamp(d.scale?.[2] ?? 1, 0.2, 4.0);
    const ca = Math.cos(d.angle || 0);
    const sa = Math.sin(d.angle || 0);

    let touched = false;
    const segs = [];
    for (let i = 0; i < tris.length; i += 9) {
      const ay = tris[i + 1] * sy;
      const by = tris[i + 4] * sy;
      const cy = tris[i + 7] * sy;
      const minY = Math.min(ay, by, cy);
      const maxY = Math.max(ay, by, cy);
      // Exact horizontal plane intersection at y = SLICE_Y (1.0m):
      // avoids projecting slanted roofs, overhanging eaves, or archway beams onto the ground!
      if (maxY < SLICE_Y || minY > SLICE_Y) continue;

      const ax = gx0 + sx * (tris[i] * ca + tris[i + 2] * sa);
      const az = gz0 + sz * (-tris[i] * sa + tris[i + 2] * ca);
      const bx = gx0 + sx * (tris[i + 3] * ca + tris[i + 5] * sa);
      const bz = gz0 + sz * (-tris[i + 3] * sa + tris[i + 5] * ca);
      const cx = gx0 + sx * (tris[i + 6] * ca + tris[i + 8] * sa);
      const cz = gz0 + sz * (-tris[i + 6] * sa + tris[i + 8] * ca);

      // Compute the 2D line segment where this triangle crosses y = SLICE_Y
      const pts = [];
      const verts = [[ax, ay, az], [bx, by, bz], [cx, cy, cz]];
      for (let e = 0; e < 3; e++) {
        const v0 = verts[e];
        const v1 = verts[(e + 1) % 3];
        if ((v0[1] <= SLICE_Y && v1[1] >= SLICE_Y) || (v1[1] <= SLICE_Y && v0[1] >= SLICE_Y)) {
          const dy = v1[1] - v0[1];
          if (Math.abs(dy) < 1e-6) {
            pts.push([v0[0], v0[2]]);
          } else {
            const t = (SLICE_Y - v0[1]) / dy;
            pts.push([v0[0] + t * (v1[0] - v0[0]), v0[2] + t * (v1[2] - v0[2])]);
          }
        }
      }
      if (pts.length < 2) continue;
      segs.push(pts[0][0], pts[0][1], pts[1][0], pts[1][1]);
    }
    if (segs.length === 0) { skippedDoodads++; continue; }

    // Skip doodads the map author already fenced with pathing blockers: the blockers are the truth there.
    let fMinX = Infinity, fMaxX = -Infinity, fMinZ = Infinity, fMaxZ = -Infinity;
    for (let k = 0; k < segs.length; k += 2) {
      fMinX = Math.min(fMinX, segs[k]); fMaxX = Math.max(fMaxX, segs[k]);
      fMinZ = Math.min(fMinZ, segs[k + 1]); fMaxZ = Math.max(fMaxZ, segs[k + 1]);
    }
    const bx0 = clamp(Math.floor((fMinX * 64 - tMeta.offsetX) / cellWc3) - 1, 0, W - 1);
    const bx1 = clamp(Math.floor((fMaxX * 64 - tMeta.offsetX) / cellWc3) + 1, 0, W - 1);
    const by0 = clamp(Math.floor((-fMaxZ * 64 - tMeta.offsetY) / cellWc3) - 1, 0, H - 1);
    const by1 = clamp(Math.floor((-fMinZ * 64 - tMeta.offsetY) / cellWc3) + 1, 0, H - 1);
    let fenced = false;
    for (let py = by0; py <= by1 && !fenced; py++)
      for (let px = bx0; px <= bx1; px++)
        if (blockerMask[py * W + px]) { fenced = true; break; }
    if (fenced) { coveredByBlockers++; continue; }

    for (let k = 0; k < segs.length; k += 4) {
      const p0x = segs[k], p0z = segs[k + 1];
      const p1x = segs[k + 2], p1z = segs[k + 3];

      const minGx = Math.min(p0x, p1x) - cellMeters * 0.25;
      const maxGx = Math.max(p0x, p1x) + cellMeters * 0.25;
      const minGz = Math.min(p0z, p1z) - cellMeters * 0.25;
      const maxGz = Math.max(p0z, p1z) + cellMeters * 0.25;

      const minPx = clamp(Math.floor((minGx * 64 - tMeta.offsetX) / cellWc3), 0, W - 1);
      const maxPx = clamp(Math.floor((maxGx * 64 - tMeta.offsetX) / cellWc3), 0, W - 1);
      const minPy = clamp(Math.floor((-maxGz * 64 - tMeta.offsetY) / cellWc3), 0, H - 1);
      const maxPy = clamp(Math.floor((-minGz * 64 - tMeta.offsetY) / cellWc3), 0, H - 1);

      for (let py = minPy; py <= maxPy; py++) {
        const cellGz = -((tMeta.offsetY + (py + 0.5) * cellWc3) / 64);
        const rowOff = py * W;
        for (let px = minPx; px <= maxPx; px++) {
          if ((baked[rowOff + px] & NO_WALK_BIT) !== 0) continue;
          const cellGx = (tMeta.offsetX + (px + 0.5) * cellWc3) / 64;
          if (distSqPointToSegment2D(cellGx, cellGz, p0x, p0z, p1x, p1z) <= edgePadSq) {
            baked[rowOff + px] |= NO_WALK_BIT;
            newlyBlockedCells++;
            touched = true;
          }
        }
      }
    }
    if (touched) bakedDoodads++;
  }

  // Safety carve: ensure player spawns, NPCs, creeps, and bosses are never trapped by newly baked doodads
  let carvedCells = 0;
  function carveCircleGodot(gx, gz, radiusMeters) {
    const rCells = Math.ceil(radiusMeters / cellMeters);
    const cpx = Math.floor((gx * 64 - tMeta.offsetX) / cellWc3);
    const cpy = Math.floor((-gz * 64 - tMeta.offsetY) / cellWc3);
    const rSq = radiusMeters * radiusMeters;
    for (let dy = -rCells; dy <= rCells; dy++) {
      const py = cpy + dy;
      if (py < 0 || py >= H) continue;
      for (let dx = -rCells; dx <= rCells; dx++) {
        const px = cpx + dx;
        if (px < 0 || px >= W) continue;
        const idx = py * W + px;
        if ((origWpm[idx] & NO_WALK_BIT) !== 0) continue; // Respect original WPM boundaries/cliffs
        if ((baked[idx] & NO_WALK_BIT) === 0) continue;
        const cx = (tMeta.offsetX + (px + 0.5) * cellWc3) / 64;
        const cz = -((tMeta.offsetY + (py + 0.5) * cellWc3) / 64);
        if ((cx - gx) * (cx - gx) + (cz - gz) * (cz - gz) <= rSq) {
          baked[idx] = origWpm[idx];
          carvedCells++;
        }
      }
    }
  }

  for (const [gx, gz] of ZONE_SPAWNS_GODOT) carveCircleGodot(gx, gz, 2.5);
  for (const sp of worldSpawns.npcs || []) carveCircleGodot(sp.x / 64, -sp.y / 64, 1.5);
  for (const sp of worldSpawns.worldCreeps || []) carveCircleGodot(sp.x / 64, -sp.y / 64, 1.4);
  for (const sp of worldSpawns.worldBosses || []) carveCircleGodot(sp.x / 64, -sp.y / 64, 2.0);
  const dungeonsPath = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content/dungeons.json';
  if (fs.existsSync(dungeonsPath)) {
    const dungeons = JSON.parse(fs.readFileSync(dungeonsPath, 'utf8'));
    for (const dg of dungeons) {
      if (typeof dg.entryX === 'number' && typeof dg.entryZ === 'number') carveCircleGodot(dg.entryX, dg.entryZ, 3.0);
      for (const st of dg.stages || []) {
        if (typeof st.playerSpawnX === 'number' && typeof st.playerSpawnZ === 'number') carveCircleGodot(st.playerSpawnX, st.playerSpawnZ, 3.0);
        if (typeof st.mobCenterX === 'number' && typeof st.mobCenterZ === 'number') carveCircleGodot(st.mobCenterX, st.mobCenterZ, 3.0);
        if (typeof st.bossSpawnX === 'number' && typeof st.bossSpawnZ === 'number') carveCircleGodot(st.bossSpawnX, st.bossSpawnZ, 3.0);
      }
    }
  }

  for (let i = 0; i < baked.length; i++) if (blockerMask[i]) baked[i] |= NO_WALK_BIT;

  const outPath = path.join(RAW_DIR, 'pathing-baked.bin');
  fs.writeFileSync(outPath, baked);

  // Verify spawns
  let blockedCreeps = 0, blockedBosses = 0;
  for (const sp of worldSpawns.worldCreeps || []) {
    const px = Math.floor((sp.x - tMeta.offsetX) / cellWc3);
    const py = Math.floor((sp.y - tMeta.offsetY) / cellWc3);
    if (px >= 0 && px < W && py >= 0 && py < H && (baked[py * W + px] & NO_WALK_BIT)) blockedCreeps++;
  }
  for (const sp of worldSpawns.worldBosses || []) {
    const px = Math.floor((sp.x - tMeta.offsetX) / cellWc3);
    const py = Math.floor((sp.y - tMeta.offsetY) / cellWc3);
    if (px >= 0 && px < W && py >= 0 && py < H && (baked[py * W + px] & NO_WALK_BIT)) blockedBosses++;
  }

  console.log(`[bake-pathing] Done in ${Date.now() - t0}ms -> ${outPath}`);
  console.log({ meshHeuristic: USE_MESH_HEURISTIC, bakedDoodads, coveredByBlockers, skippedDoodads, newlyBlockedCells, carvedCells, blockerCells, blockedCreeps, blockedBosses });

  // ASCII preview around Bien Kinh plaza (px=268..388, py=244..364, step=2 = 1m/char)
  console.log('\nBien Kinh baked pathing (1m/char, # = NoWalk, . = Walk, S = Spawn):');
  for (let y = 364; y >= 244; y -= 4) {
    let row = String(y).padStart(4) + ' ';
    for (let x = 268; x <= 388; x += 2) {
      if (Math.abs(x - 328) <= 1 && Math.abs(y - 304) <= 2) row += 'S';
      else row += (baked[y * W + x] & NO_WALK_BIT) ? '#' : '.';
    }
    console.log(row);
  }
}

main().catch((err) => {
  console.error('[bake-pathing] failed:', err);
  process.exit(1);
});
