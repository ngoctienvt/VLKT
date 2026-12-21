import { createRequire } from 'module';
import { PNG } from 'pngjs';
import { textureToPngBuffer, ownBytes } from './blp.mjs';

const require = createRequire(import.meta.url);
const MdlxModel = require('mdx-m3-viewer/dist/cjs/parsers/mdlx/model').default;

// 1 WC3 tile = 128 WC3 units = 2.0 Godot meters -> 1 WC3 unit = 1/64 meter
export const WC3_TO_GODOT_SCALE = 1.0 / 64.0;

// WC3 (x, y, z) Z-up -> glTF/Godot (x, z, -y) Y-up
function posToGltf(x, y, z, scale = WC3_TO_GODOT_SCALE) {
  return [x * scale, z * scale, -y * scale];
}
function normToGltf(x, y, z) {
  const len = Math.hypot(x, y, z) || 1;
  return [x / len, z / len, -y / len];
}
function quatToGltf(x, y, z, w) {
  const len = Math.hypot(x, y, z, w) || 1;
  return [x / len, z / len, -y / len, w / len];
}
function scaleToGltf(x, y, z) {
  return [x, z, y];
}

function pad4(buf) {
  const rem = buf.length % 4;
  return rem === 0 ? buf : Buffer.concat([buf, Buffer.alloc(4 - rem)]);
}

function pad4Json(str) {
  const buf = Buffer.from(str, 'utf8');
  const rem = buf.length % 4;
  return rem === 0 ? buf : Buffer.concat([buf, Buffer.alloc(4 - rem, 0x20)]);
}


/** File-safe texture key used by sidecars and the exported PNG next to the glb. */
export function sidecarTexture(tex) {
  const p = tex?.path?.trim();
  if (!p) return null;
  return p.replace(/^.*[\\/]/, '').replace(/\.[^.]*$/, '').replace(/[^A-Za-z0-9_\-]/g, '_');
}

/** Value of a track at time t (ms, same clock as frames), linear between keys. */
function sampleAt(frames, values, t) {
  if (t <= frames[0]) return Array.from(values[0]);
  const n = frames.length;
  if (t >= frames[n - 1]) return Array.from(values[n - 1]);
  let i = 1;
  while (frames[i] < t) i++;
  const a = values[i - 1], b = values[i];
  const k = (t - frames[i - 1]) / (frames[i] - frames[i - 1] || 1);
  const out = Array.from(a, (x, j) => x + (b[j] - x) * k);
  if (out.length === 4) {
    const len = Math.hypot(...out) || 1;
    return out.map(x => x / len);
  }
  return out;
}

/**
 * Keyframes {t (ms from sequence start), v} of one node track inside a sequence.
 * Ordinary tracks are cut to the sequence interval. Global-sequence tracks loop on
 * their own period, so they are repeated over the whole sequence duration.
 */
function keyframesFor(anim, startMs, endMs, globalSequences) {
  const frames = Array.from(anim.frames || []);
  const values = anim.values || [];
  if (!frames.length) return [];
  const gsId = anim.globalSequenceId ?? -1;
  const period = gsId >= 0 ? Number(globalSequences?.[gsId] || 0) : 0;
  // Global sequence dài 0 (Ngũ Độc Cổ Sư: scale 0.8 ở xương gốc): đồng hồ của nó đứng ở 0 nên WC3 giữ giá trị tại 0 suốt mọi clip.
  if (gsId >= 0 && period <= 0) {
    const v = sampleAt(frames, values, 0);
    return [{ t: 0, v }, { t: endMs - startMs, v }];
  }
  if (period <= 0) {
    const keys = [];
    frames.forEach((f, i) => { if (f >= startMs && f <= endMs) keys.push({ t: f - startMs, v: values[i] }); });
    return keys;
  }
  const dur = endMs - startMs;
  const keys = [];
  for (let base = 0; base <= dur; base += period) {
    keys.push({ t: base, v: sampleAt(frames, values, 0) });
    for (let i = 0; i < frames.length; i++) {
      const t = base + frames[i];
      if (frames[i] > 0 && frames[i] < period && t < dur) keys.push({ t, v: values[i] });
    }
  }
  const phase = dur % period;
  keys.push({ t: dur, v: sampleAt(frames, values, phase) });
  return keys.filter((k, i) => i === 0 || k.t > keys[i - 1].t);
}

/** Serialise one animation track (frames in ms on the model's global timeline). */
function trackOf(obj, name, mul = 1) {
  const a = obj.animations?.find(x => x.name === name);
  if (!a || !a.frames?.length) return undefined;
  return {
    interpolation: a.interpolationType,
    globalSequenceId: a.globalSequenceId,
    frames: Array.from(a.frames),
    values: Array.from(a.values, v => (v.length === 1 ? v[0] * mul : Array.from(v, x => x * mul)))
  };
}

/**
 * Convert an MDX binary buffer to:
 *  - glbBuffer: valid binary glTF 2.0 (.glb) with meshes, embedded PNG textures, skeleton & animations
 *  - vfxSidecar: JSON object with particle emitters, ribbon emitters, geoset alpha anims, lights, metadata
 */
export function convertMdxToGlb(mdxBuffer, resolver, { modelName = 'model', scale = WC3_TO_GODOT_SCALE, replaceableTextures = null } = {}) {
  const model = new MdlxModel();
  model.load(ownBytes(mdxBuffer));

  const binChunks = [];
  let binOffset = 0;
  const bufferViews = [];
  const accessors = [];

  function addBufferView(buf, target) {
    const padded = pad4(buf);
    const idx = bufferViews.length;
    const bv = { buffer: 0, byteOffset: binOffset, byteLength: buf.length };
    if (target) bv.target = target;
    bufferViews.push(bv);
    binChunks.push(padded);
    binOffset += padded.length;
    return idx;
  }

  function addAccessor(typedArray, type, componentType, target, computeMinMax = false) {
    const buf = Buffer.from(typedArray.buffer, typedArray.byteOffset, typedArray.byteLength);
    const bvIdx = addBufferView(buf, target);
    const numComp = type === 'SCALAR' ? 1 : type === 'VEC2' ? 2 : type === 'VEC3' ? 3 : type === 'VEC4' ? 4 : 16;
    const count = typedArray.length / numComp;
    const acc = {
      bufferView: bvIdx,
      componentType,
      count,
      type
    };
    if (computeMinMax && count > 0) {
      const min = new Array(numComp).fill(Infinity);
      const max = new Array(numComp).fill(-Infinity);
      for (let i = 0; i < count; i++) {
        for (let c = 0; c < numComp; c++) {
          const v = typedArray[i * numComp + c];
          if (v < min[c]) min[c] = v;
          if (v > max[c]) max[c] = v;
        }
      }
      acc.min = min;
      acc.max = max;
    }
    const idx = accessors.length;
    accessors.push(acc);
    return idx;
  }

  // ---- 1. Textures & Materials ----
  const images = [];
  const textures = [];
  const texIndexByMdxTex = new Map();
  const teamColorCompositedCache = new Map(); // mdxTexIdx -> gltfTexIdx

  function inspectPngAlpha(pngBuffer) {
    try {
      const parsed = PNG.sync.read(pngBuffer);
      let maxA = 0;
      const d = parsed.data;
      for (let p = 3; p < d.length; p += 4) {
        if (d[p] > maxA) {
          maxA = d[p];
          if (maxA >= 128) return { maxA, parsed };
        }
      }
      return { maxA, parsed };
    } catch {
      return { maxA: 255, parsed: null };
    }
  }

  function getOrCreateTeamColorTexture(mdxTexIdx, tInfo) {
    if (teamColorCompositedCache.has(mdxTexIdx)) return teamColorCompositedCache.get(mdxTexIdx);
    try {
      const parsed = PNG.sync.read(tInfo.pngBuffer);
      const d = parsed.data;
      // Neutral dark-crimson enemy/unit cloth base (replaces WC3 ReplaceableId 1 TeamColor)
      const bgR = 136, bgG = 34, bgB = 28;
      for (let p = 0; p < d.length; p += 4) {
        const a = d[p + 3] / 255.0;
        const inv = 1.0 - a;
        d[p] = Math.round(d[p] * a + bgR * inv);
        d[p + 1] = Math.round(d[p + 1] * a + bgG * inv);
        d[p + 2] = Math.round(d[p + 2] * a + bgB * inv);
        d[p + 3] = 255;
      }
      const outPng = PNG.sync.write(parsed);
      const bvIdx = addBufferView(outPng);
      const imgIdx = images.length;
      images.push({ bufferView: bvIdx, mimeType: 'image/png', name: `${tInfo.path}_tc` });
      const texIdx = textures.length;
      textures.push({ source: imgIdx, sampler: 0 });
      teamColorCompositedCache.set(mdxTexIdx, texIdx);
      return texIdx;
    } catch {
      return tInfo.gltfTexIdx;
    }
  }

  for (let i = 0; i < (model.textures?.length || 0); i++) {
    const tex = model.textures[i];
    if (tex.replaceableId === 1 || tex.replaceableId === 2) {
      // Team color / team glow — mark as replaceable
      texIndexByMdxTex.set(i, { replaceableId: tex.replaceableId });
      continue;
    }
    const texPath = tex.path?.trim() || (tex.replaceableId > 2 ? replaceableTextures?.[tex.replaceableId] : '') || '';
    if (!texPath) continue;
    const res = resolver ? resolver.read(texPath, { trackMissing: false }) : null;
    if (!res) continue;
    try {
      const ext = texPath.slice(texPath.lastIndexOf('.'));
      const { pngBuffer } = textureToPngBuffer(res.buffer, ext);
      const { maxA } = inspectPngAlpha(pngBuffer);
      const bvIdx = addBufferView(pngBuffer);
      const imgIdx = images.length;
      images.push({ bufferView: bvIdx, mimeType: 'image/png', name: texPath });
      const texIdx = textures.length;
      textures.push({ source: imgIdx, sampler: 0 });
      texIndexByMdxTex.set(i, { gltfTexIdx: texIdx, path: texPath, pngBuffer, maxA });
    } catch {
      // skip corrupt texture
    }
  }

  const materials = [];
  for (let i = 0; i < (model.materials?.length || 0); i++) {
    const mat = model.materials[i];
    const layers = mat.layers || [];
    let chosenTex = null;
    let chosenLayer = null;
    let chosenTexInfo = null;
    let hasTeamColor = false;
    let doubleSided = false;

    // Pick the base diffuse layer (lowest filterMode with a real texture: 0 Opaque < 1 Mask < 2 Blend < 3/4/5 Additive/Modulate)
    // so secondary additive/blend glow overlays never overwrite the character's solid body texture!
    for (const layer of layers) {
      const tInfo = texIndexByMdxTex.get(layer.textureId);
      if (tInfo?.replaceableId === 1) hasTeamColor = true;
      if (layer.shadingFlags & 0x10) doubleSided = true;
      if (tInfo?.gltfTexIdx !== undefined) {
        const fm = layer.filterMode ?? 0;
        const bestFm = chosenLayer ? (chosenLayer.filterMode ?? 0) : 999;
        if (fm < bestFm) {
          chosenLayer = layer;
          chosenTexInfo = tInfo;
          chosenTex = tInfo.gltfTexIdx;
        }
      }
    }

    const chosenFm = chosenLayer ? (chosenLayer.filterMode ?? 0) : (layers[0]?.filterMode ?? 0);
    let alphaMode = 'OPAQUE';
    if (chosenFm === 1) alphaMode = 'MASK';
    else if (chosenFm >= 2) alphaMode = 'BLEND';

    // WC3 2-layer TeamColor material (Layer 0 = ReplaceableId 1 opaque + Layer 1 = Blend/Transparent diffuse):
    // composite over opaque team color so body parts never have transparent holes!
    if (hasTeamColor && chosenTexInfo && (chosenFm === 1 || chosenFm === 2)) {
      chosenTex = getOrCreateTeamColorTexture(chosenLayer.textureId, chosenTexInfo);
      alphaMode = 'OPAQUE';
    } else if (chosenTexInfo && chosenTexInfo.maxA === 0 && alphaMode !== 'OPAQUE') {
      // Broken BLP with 100% zero alpha channel (e.g. Boss_lylap dongzuo1.blp): render opaque instead of 100% invisible!
      alphaMode = 'OPAQUE';
    }

    const gltfMat = {
      name: `mat_${i}`,
      pbrMetallicRoughness: {
        baseColorFactor: [1, 1, 1, 1],
        metallicFactor: 0.0,
        roughnessFactor: 0.85
      },
      alphaMode,
      doubleSided,
      extras: { teamColor: hasTeamColor, filterMode: chosenFm }
    };
    if (alphaMode === 'MASK') gltfMat.alphaCutoff = 0.5;
    if (chosenTex !== null) {
      gltfMat.pbrMetallicRoughness.baseColorTexture = { index: chosenTex };
    }
    materials.push(gltfMat);
  }
  if (materials.length === 0) {
    materials.push({
      name: 'default_mat',
      pbrMetallicRoughness: { baseColorFactor: [0.8, 0.8, 0.8, 1], metallicFactor: 0, roughnessFactor: 0.9 }
    });
  }

  // ---- 2. Skeleton / Nodes (Bones + Helpers) ----
  const pivots = model.pivotPoints || [];
  const allObjects = [];
  const objectIdToNodeIdx = new Map();

  for (const b of (model.bones || [])) allObjects.push({ kind: 'bone', obj: b });
  for (const h of (model.helpers || [])) allObjects.push({ kind: 'helper', obj: h });
  // Attachment points ("Hand Right Ref", "Weapon Ref"...) become joints too, so the game can
  // mount separate models (weapons, buff art) on them the way WC3 does with Targetattach.
  for (const a of (model.attachments || [])) allObjects.push({ kind: 'attachment', obj: a });
  allObjects.sort((a, b) => a.obj.objectId - b.obj.objectId);

  const nodes = [];
  // Node 0 = Root
  nodes.push({ name: modelName, children: [] });

  const boneNodeIndices = [];
  const objNodeMap = new Map();

  for (const item of allObjects) {
    const oid = item.obj.objectId;
    const nodeIdx = nodes.length;
    objNodeMap.set(oid, nodeIdx);
    objectIdToNodeIdx.set(oid, nodeIdx);
    const piv = pivots[oid] || [0, 0, 0];
    const [px, py, pz] = posToGltf(piv[0], piv[1], piv[2], scale);
    nodes.push({
      name: item.obj.name || `${item.kind}_${oid}`,
      extras: { mdxObjectId: oid },
      translation: [px, py, pz],
      children: [],
      _worldPos: [px, py, pz],
      _parentId: item.obj.parentId
    });
    boneNodeIndices.push(nodeIdx);
  }

  // Wire parent-child hierarchy and convert translations to local space
  for (const nodeIdx of boneNodeIndices) {
    const node = nodes[nodeIdx];
    const parentNodeIdx = objNodeMap.get(node._parentId);
    if (parentNodeIdx !== undefined && parentNodeIdx !== nodeIdx) {
      const pNode = nodes[parentNodeIdx];
      pNode.children.push(nodeIdx);
      node.translation = [
        node._worldPos[0] - pNode._worldPos[0],
        node._worldPos[1] - pNode._worldPos[1],
        node._worldPos[2] - pNode._worldPos[2]
      ];
    } else {
      nodes[0].children.push(nodeIdx);
    }
  }

  // Inverse Bind Matrices (translation = -worldPos)
  let skinIdx = -1;
  const boneJointByObjectId = new Map();
  if (boneNodeIndices.length > 0) {
    const ibm = new Float32Array(boneNodeIndices.length * 16);
    for (let j = 0; j < boneNodeIndices.length; j++) {
      const node = nodes[boneNodeIndices[j]];
      const oid = allObjects[j].obj.objectId;
      boneJointByObjectId.set(oid, j);
      const off = j * 16;
      ibm[off + 0] = 1; ibm[off + 5] = 1; ibm[off + 10] = 1; ibm[off + 15] = 1;
      ibm[off + 12] = -node._worldPos[0];
      ibm[off + 13] = -node._worldPos[1];
      ibm[off + 14] = -node._worldPos[2];
    }
    const ibmAcc = addAccessor(ibm, 'MAT4', 5126, null, false);
    skinIdx = 0;
    // Clean internal props before serialization
    for (const nodeIdx of boneNodeIndices) {
      delete nodes[nodeIdx]._worldPos;
      delete nodes[nodeIdx]._parentId;
      if (nodes[nodeIdx].children.length === 0) delete nodes[nodeIdx].children;
    }
    var skins = [{ inverseBindMatrices: ibmAcc, joints: boneNodeIndices, skeleton: 0 }];
  }

  // ---- 3. Geosets -> Meshes ----
  const primitives = [];
  const emittedGeosets = [];
  for (let g = 0; g < (model.geosets?.length || 0); g++) {
    const geo = model.geosets[g];
    const vCount = (geo.vertices?.length || 0) / 3;
    if (vCount === 0 || !geo.faces || geo.faces.length === 0) continue;

    const posArr = new Float32Array(vCount * 3);
    const normArr = new Float32Array(vCount * 3);
    const uvArr = new Float32Array(vCount * 2);

    for (let v = 0; v < vCount; v++) {
      const p = posToGltf(geo.vertices[v * 3], geo.vertices[v * 3 + 1], geo.vertices[v * 3 + 2], scale);
      posArr[v * 3] = p[0]; posArr[v * 3 + 1] = p[1]; posArr[v * 3 + 2] = p[2];

      if (geo.normals && geo.normals.length >= vCount * 3) {
        const n = normToGltf(geo.normals[v * 3], geo.normals[v * 3 + 1], geo.normals[v * 3 + 2]);
        normArr[v * 3] = n[0]; normArr[v * 3 + 1] = n[1]; normArr[v * 3 + 2] = n[2];
      } else {
        normArr[v * 3 + 1] = 1;
      }

      const uvSet = geo.uvSets?.[0];
      if (uvSet && uvSet.length >= vCount * 2) {
        uvArr[v * 2] = uvSet[v * 2];
        uvArr[v * 2 + 1] = uvSet[v * 2 + 1];
      }
    }

    const attrs = {
      POSITION: addAccessor(posArr, 'VEC3', 5126, 34962, true),
      NORMAL: addAccessor(normArr, 'VEC3', 5126, 34962, false),
      TEXCOORD_0: addAccessor(uvArr, 'VEC2', 5126, 34962, false)
    };

    // Skinning weights from vertexGroups -> matrixGroups -> matrixIndices
    if (skinIdx >= 0 && geo.vertexGroups && geo.matrixGroups && geo.matrixIndices) {
      const groupOffsets = [];
      let cur = 0;
      for (const sz of geo.matrixGroups) {
        groupOffsets.push({ start: cur, count: sz });
        cur += sz;
      }
      const jointsArr = new Uint16Array(vCount * 4);
      const weightsArr = new Float32Array(vCount * 4);
      for (let v = 0; v < vCount; v++) {
        const vg = geo.vertexGroups[v];
        const grp = groupOffsets[vg];
        if (!grp || grp.count === 0) {
          jointsArr[v * 4] = 0;
          weightsArr[v * 4] = 1;
          continue;
        }
        const n = Math.min(4, grp.count);
        const w = 1.0 / n;
        for (let k = 0; k < n; k++) {
          const objId = geo.matrixIndices[grp.start + k];
          const jIdx = boneJointByObjectId.get(objId) ?? 0;
          jointsArr[v * 4 + k] = jIdx;
          weightsArr[v * 4 + k] = w;
        }
      }
      attrs.JOINTS_0 = addAccessor(jointsArr, 'VEC4', 5123, 34962, false);
      attrs.WEIGHTS_0 = addAccessor(weightsArr, 'VEC4', 5126, 34962, false);
    }

    const idxArr = vCount > 65535 ? new Uint32Array(geo.faces) : new Uint16Array(geo.faces);
    const idxAcc = addAccessor(idxArr, 'SCALAR', vCount > 65535 ? 5125 : 5123, 34963, false);

    emittedGeosets.push(g);
    primitives.push({
      attributes: attrs,
      indices: idxAcc,
      material: Math.min(geo.materialId ?? 0, materials.length - 1)
    });
  }

  const meshes = [];
  if (primitives.length > 0) {
    meshes.push({ name: `${modelName}_mesh`, primitives });
    const meshNodeIdx = nodes.length;
    const meshNode = { name: `${modelName}_mesh_node`, mesh: 0 };
    if (skinIdx >= 0) meshNode.skin = skinIdx;
    nodes.push(meshNode);
    nodes[0].children.push(meshNodeIdx);
  }

  // ---- 4. Sequences -> glTF Animations ----
  const animations = [];
  for (const seq of (model.sequences || [])) {
    const [startMs, endMs] = seq.interval || [0, 0];
    if (endMs <= startMs) continue;
    const channels = [];
    const samplers = [];

    for (const item of allObjects) {
      const nodeIdx = objectIdToNodeIdx.get(item.obj.objectId);
      if (nodeIdx === undefined) continue;
      const baseTrans = nodes[nodeIdx].translation || [0, 0, 0];

      for (const anim of (item.obj.animations || [])) {
        // KGTR = translation, KGRT = rotation, KGSC = scale
        let pathName = null;
        if (anim.name === 'KGTR') pathName = 'translation';
        else if (anim.name === 'KGRT') pathName = 'rotation';
        else if (anim.name === 'KGSC') pathName = 'scale';
        else continue;

        // Global-sequence tracks run on their own looping clock, independent of the
        // sequence timeline; tile them across this sequence so the motion survives.
        let keys = keyframesFor(anim, startMs, endMs, model.globalSequences);
        // Mọi track đã có hoạt ảnh phải có kênh trong MỌI sequence: Godot giữ nguyên tư thế của clip trước cho xương
        // không có kênh trong clip đang phát (WC3 thì về giá trị tĩnh). Thiếu kênh làm xương "kẹt" tư thế đánh/đứng
        // (ngả người, nhấc chân cao khi chạy). 0 khóa trong đoạn = giá trị tĩnh; 1 khóa = giữ suốt đoạn.
        const dur = endMs - startMs;
        if (keys.length === 0) {
          const rest = pathName === 'rotation' ? [0, 0, 0, 1] : pathName === 'scale' ? [1, 1, 1] : [0, 0, 0];
          keys = [{ t: 0, v: rest }, { t: dur, v: rest }];
        } else if (keys.length === 1) {
          keys = [{ t: 0, v: keys[0].v }, { t: dur, v: keys[0].v }];
        }
        if (keys[keys.length - 1].t <= keys[0].t) continue;

        const times = new Float32Array(keys.length);
        const compSize = pathName === 'rotation' ? 4 : 3;
        const vals = new Float32Array(keys.length * compSize);

        for (let i = 0; i < keys.length; i++) {
          times[i] = keys[i].t / 1000.0;
          const v = keys[i].v;
          if (pathName === 'translation') {
            const dt = posToGltf(v[0], v[1], v[2], scale);
            vals[i * 3] = baseTrans[0] + dt[0];
            vals[i * 3 + 1] = baseTrans[1] + dt[1];
            vals[i * 3 + 2] = baseTrans[2] + dt[2];
          } else if (pathName === 'rotation') {
            const q = quatToGltf(v[0], v[1], v[2], v[3]);
            vals[i * 4] = q[0]; vals[i * 4 + 1] = q[1]; vals[i * 4 + 2] = q[2]; vals[i * 4 + 3] = q[3];
          } else {
            const s = scaleToGltf(v[0], v[1], v[2]);
            vals[i * 3] = s[0]; vals[i * 3 + 1] = s[1]; vals[i * 3 + 2] = s[2];
          }
        }

        const inAcc = addAccessor(times, 'SCALAR', 5126, null, true);
        const outAcc = addAccessor(vals, compSize === 4 ? 'VEC4' : 'VEC3', 5126, null, false);
        const sampIdx = samplers.length;
        samplers.push({ input: inAcc, interpolation: 'LINEAR', output: outAcc });
        channels.push({ sampler: sampIdx, target: { node: nodeIdx, path: pathName } });
      }
    }

    if (channels.length > 0) {
      animations.push({ name: seq.name || 'Anim', channels, samplers });
    }
  }

  // ---- 5. Assemble GLB ----
  const binBuf = Buffer.concat(binChunks);
  const gltf = {
    asset: { version: '2.0', generator: 'vlkt-mdx2glb' },
    scene: 0,
    scenes: [{ nodes: [0] }],
    nodes,
    meshes,
    materials,
    accessors,
    bufferViews,
    buffers: [{ byteLength: binBuf.length }]
  };
  if (images.length > 0) {
    gltf.images = images;
    gltf.textures = textures;
    gltf.samplers = [{ magFilter: 9729, minFilter: 9987, wrapS: 10497, wrapT: 10497 }];
  }
  if (typeof skins !== 'undefined') gltf.skins = skins;
  if (animations.length > 0) gltf.animations = animations;

  const jsonChunk = pad4Json(JSON.stringify(gltf));
  const paddedBin = pad4(binBuf);
  const totalLength = 12 + 8 + jsonChunk.length + 8 + paddedBin.length;

  const header = Buffer.alloc(12);
  header.write('glTF', 0, 4, 'ascii');
  header.writeUInt32LE(2, 4);
  header.writeUInt32LE(totalLength, 8);

  const jsonHdr = Buffer.alloc(8);
  jsonHdr.writeUInt32LE(jsonChunk.length, 0);
  jsonHdr.writeUInt32LE(0x4E4F534A, 4); // JSON

  const binHdr = Buffer.alloc(8);
  binHdr.writeUInt32LE(paddedBin.length, 0);
  binHdr.writeUInt32LE(0x004E4942, 4); // BIN

  const glbBuffer = Buffer.concat([header, jsonHdr, jsonChunk, binHdr, paddedBin]);

  // ---- 6. VFX Sidecar JSON (Particle Emitters 2, Ribbon Emitters, Lights, Sequences) ----
  const vfxSidecar = {
    name: model.name || modelName,
    sequences: (model.sequences || []).map(s => ({
      name: s.name,
      startMs: s.interval?.[0] || 0,
      endMs: s.interval?.[1] || 0,
      nonLooping: (s.flags & 1) !== 0
    })),
    globalSequences: Array.from(model.globalSequences || []),
    materials: (model.materials || []).map((m, i) => ({
      index: i,
      layers: (m.layers || []).map(l => ({
        filterMode: l.filterMode,
        textureId: l.textureId,
        texture: sidecarTexture(model.textures?.[l.textureId]),
        twoSided: (l.shadingFlags & 0x10) !== 0,
        unshaded: (l.shadingFlags & 0x1) !== 0,
        noDepthWrite: (l.shadingFlags & 0x40) !== 0,
        alpha: l.alpha,
        textureAnimationId: l.textureAnimationId,
        tracks: { alpha: trackOf(l, 'KMTA'), texture: trackOf(l, 'KMTF') }
      }))
    })),
    geosets: emittedGeosets.map(g => {
      const ga = (model.geosetAnimations || []).find(a => a.geosetId === g);
      return {
        index: g,
        materialId: model.geosets[g].materialId,
        alpha: ga ? ga.alpha : 1,
        color: ga?.color ? Array.from(ga.color) : [1, 1, 1],
        useColor: ga ? (ga.flags & 2) !== 0 : false,
        tracks: ga ? { alpha: trackOf(ga, 'KGAO'), color: trackOf(ga, 'KGAC') } : {}
      };
    }),
    textureAnimations: (model.textureAnimations || []).map(t => ({
      translation: trackOf(t, 'KTAT'), rotation: trackOf(t, 'KTAR'), scale: trackOf(t, 'KTAS')
    })),
    particleEmitters2: (model.particleEmitters2 || []).map(pe => ({
      name: pe.name,
      objectId: pe.objectId,
      parentId: pe.parentId,
      pivot: posToGltf(...(pivots[pe.objectId] || [0, 0, 0]), scale),
      speed: pe.speed * scale,
      variation: pe.variation,
      latitude: pe.latitude,
      gravity: pe.gravity * scale,
      lifespan: pe.lifeSpan,
      emissionRate: pe.emissionRate,
      width: pe.width * scale,
      length: pe.length * scale,
      filterMode: pe.filterMode,
      rows: pe.rows,
      columns: pe.columns,
      headOrTail: pe.headOrTail,
      tailLength: pe.tailLength,
      timeMiddle: pe.timeMiddle,
      squirt: pe.squirt,
      priorityPlane: pe.priorityPlane,
      lineEmitter: (pe.flags & 0x20000) !== 0,
      modelSpace: (pe.flags & 0x80000) !== 0,
      xyQuad: (pe.flags & 0x100000) !== 0,
      replaceableId: pe.replaceableId,
      texture: sidecarTexture(model.textures?.[pe.textureId]),
      texturePath: model.textures?.[pe.textureId]?.path || null,
      segmentColors: Array.from(pe.segmentColors || [], c => Object.values(c)),
      segmentAlphas: Array.from(pe.segmentAlphas || []),
      segmentScaling: Array.from(pe.segmentScaling || [], v => v * scale),
      headIntervals: Array.from(pe.headIntervals || [], a => Object.values(a)),
      tailIntervals: Array.from(pe.tailIntervals || [], a => Object.values(a)),
      tracks: {
        emissionRate: trackOf(pe, 'KP2E'), visibility: trackOf(pe, 'KP2V'), speed: trackOf(pe, 'KP2S', scale),
        latitude: trackOf(pe, 'KP2L'), gravity: trackOf(pe, 'KP2G', scale), variation: trackOf(pe, 'KP2R'),
        width: trackOf(pe, 'KP2N', scale), length: trackOf(pe, 'KP2W', scale)
      }
    })),
    ribbonEmitters: (model.ribbonEmitters || []).map(re => {
      const layer = model.materials?.[re.materialId]?.layers?.[0];
      return {
        name: re.name,
        objectId: re.objectId,
        parentId: re.parentId,
        pivot: posToGltf(...(pivots[re.objectId] || [0, 0, 0]), scale),
        heightAbove: re.heightAbove * scale,
        heightBelow: re.heightBelow * scale,
        alpha: re.alpha,
        color: Array.from(re.color || [1, 1, 1]),
        lifespan: re.lifeSpan,
        emissionRate: re.emissionRate,
        gravity: re.gravity * scale,
        rows: re.rows,
        columns: re.columns,
        textureSlot: re.textureSlot,
        materialId: re.materialId,
        filterMode: layer?.filterMode ?? 0,
        texture: sidecarTexture(model.textures?.[layer?.textureId]),
        tracks: {
          visibility: trackOf(re, 'KRVS'), heightAbove: trackOf(re, 'KRHA', scale), heightBelow: trackOf(re, 'KRHB', scale),
          alpha: trackOf(re, 'KRAL'), color: trackOf(re, 'KRCO'), textureSlot: trackOf(re, 'KRTX')
        }
      };
    }),
    lights: (model.lights || []).map(l => ({
      name: l.name,
      type: l.type,
      pivot: posToGltf(...(pivots[l.objectId] || [0, 0, 0]), scale),
      color: l.color,
      intensity: l.intensity,
      attenuationStart: l.attenuation?.[0] * scale,
      attenuationEnd: l.attenuation?.[1] * scale
    })),
    stats: {
      geosets: model.geosets?.length || 0,
      bones: boneNodeIndices.length,
      animations: animations.length,
      texturesEmbedded: images.length,
      particleEmitters2: model.particleEmitters2?.length || 0,
      ribbonEmitters: model.ribbonEmitters?.length || 0
    }
  };

  const effectTextures = [];
  const seen = new Set();
  for (const t of [...(model.particleEmitters2 || []).map(p => model.textures?.[p.textureId]),
                   ...(model.materials || []).flatMap(m => (m.layers || []).map(l => model.textures?.[l.textureId]))]) {
    const key = sidecarTexture(t);
    if (!key || seen.has(key) || !resolver) continue;
    seen.add(key);
    const res = resolver.read(t.path.trim(), { trackMissing: false });
    if (!res) continue;
    try {
      const ext = t.path.slice(t.path.lastIndexOf('.'));
      effectTextures.push({ name: key, png: textureToPngBuffer(res.buffer, ext).pngBuffer });
    } catch { /* texture hỏng thì bỏ qua */ }
  }
  return { glbBuffer, vfxSidecar, effectTextures };
}

/** Chuỗi JSON cho sidecar: mảng định kiểu của parser đôi khi thành object khoá số, ép về mảng thường để đọc được. */
export function sidecarJson(obj) {
  return JSON.stringify(obj, (_k, v) => {
    if (v && typeof v === 'object' && !Array.isArray(v)) {
      const keys = Object.keys(v);
      if (keys.length > 0 && keys.every((k, i) => k === String(i))) return Object.values(v);
    }
    return v;
  }, 2);
}
