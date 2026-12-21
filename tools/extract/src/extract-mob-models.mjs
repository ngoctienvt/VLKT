/**
 * Converts ALL mob, boss, and NPC models referenced by mob-catalog.json and
 * world-spawns.json into data/raw/models/*.glb + *.vfx.json, and writes
 * data/raw/unit-models.json for O(1) runtime lookup by WC3 4cc unitId.
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const CONTENT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content';
const MODELS_DIR = path.join(RAW_DIR, 'models');
const FORCE = process.argv.includes('--force');

function sanitizePath(p) {
  return p
    .replace(/\\/g, '/')
    .replace(/^\/+/, '')
    .replace(/\.md[lx]$/i, '')
    .replace(/[^a-zA-Z0-9._/\-\[\]\(\) ]/g, '_');
}

async function main() {
  const t0 = Date.now();
  fs.mkdirSync(MODELS_DIR, { recursive: true });

  const mobCatalog = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'mob-catalog.json'), 'utf8'));
  const worldSpawns = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'world-spawns.json'), 'utf8'));
  const units = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'unit-types.json'), 'utf8'));

  const resolver = new AssetResolver();
  await resolver.open();

  const convertedCache = new Map(); // modelPath -> glbRel | null
  let alreadyExisted = 0;
  let newlyConverted = 0;
  const failed = [];
  const missing = [];

  function ensureGlb(modelPath) {
    if (!modelPath || modelPath === '_') return null;
    if (convertedCache.has(modelPath)) return convertedCache.get(modelPath);

    const cleanRel = sanitizePath(modelPath);
    const glbRel = `${cleanRel}.glb`;
    const glbPath = path.join(MODELS_DIR, glbRel);
    const vfxPath = path.join(MODELS_DIR, `${cleanRel}.vfx.json`);

    if (!FORCE && fs.existsSync(glbPath)) {
      alreadyExisted++;
      convertedCache.set(modelPath, glbRel);
      return glbRel;
    }

    const res = resolver.readModel(modelPath);
    if (!res) {
      missing.push(modelPath);
      convertedCache.set(modelPath, null);
      return null;
    }

    try {
      const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, {
        modelName: path.basename(cleanRel)
      });
      fs.mkdirSync(path.dirname(glbPath), { recursive: true });
      fs.writeFileSync(glbPath, glbBuffer);
      fs.writeFileSync(vfxPath, sidecarJson(vfxSidecar));
      newlyConverted++;
      convertedCache.set(modelPath, glbRel);
      return glbRel;
    } catch (err) {
      failed.push({ modelPath, error: err.message });
      convertedCache.set(modelPath, null);
      return null;
    }
  }

  // Collect all unitIds we need models for (world spawns, mob catalog, mobs.json, dungeons.json)
  const targetUnitIds = new Set(Object.keys(mobCatalog));
  for (const n of worldSpawns.npcs) targetUnitIds.add(n.unitId);
  for (const c of worldSpawns.worldCreeps) targetUnitIds.add(c.unitId);
  for (const b of worldSpawns.worldBosses) targetUnitIds.add(b.unitId);
  try {
    const mobsJson = JSON.parse(fs.readFileSync(path.join(CONTENT_DIR, 'mobs.json'), 'utf8'));
    for (const m of mobsJson) if (m.rawUnitId) targetUnitIds.add(m.rawUnitId);
  } catch {}
  try {
    const dungeonsJson = JSON.parse(fs.readFileSync(path.join(CONTENT_DIR, 'dungeons.json'), 'utf8'));
    for (const d of dungeonsJson) {
      for (const s of d.stages || []) {
        if (s.bossUnitId) targetUnitIds.add(s.bossUnitId);
        if (s.mobUnitId) targetUnitIds.add(s.mobUnitId);
        if (s.chestUnitId) targetUnitIds.add(s.chestUnitId);
        if (s.extraBosses) for (const eb of s.extraBosses) if (eb.unitId) targetUnitIds.add(eb.unitId);
      }
    }
  } catch {}

  // Also convert Boss Aura VFX model if present
  ensureGlb('war3mapImported\\AuraBoss.mdl');

  // Standard WC3 Rat model for n0CN (Chuột Gây Bệnh -> Creep_chuot.mdl not in w3x/CASC)
  const standardRatModel = ensureGlb('units\\critters\\Rat\\Rat.mdl');

  const unitModels = {};
  for (const unitId of targetUnitIds) {
    const u = units[unitId];
    const cat = mobCatalog[unitId];
    const modelPath = cat?.model || u?.model || null;
    let glbRel = ensureGlb(modelPath);
    let isFallback = false;
    if (!glbRel && unitId === 'n0CN' && standardRatModel) {
      glbRel = standardRatModel;
    }
    if (glbRel) {
      unitModels[unitId] = {
        glb: glbRel,
        modelScale: cat?.modelScale ?? u?.modelScale ?? 1.0,
        rgb: cat?.rgb ?? u?.rgb ?? [255, 255, 255],
        isBoss: !!cat?.isBoss,
        collisionRadius: cat?.collisionRadius ?? Math.max(0.4, (u?.collision || 31) / 64.0),
        isFallback
      };
    }
  }

  // Sync resolved glbRel back into mob-catalog.json
  for (const [id, entry] of Object.entries(mobCatalog)) {
    if (unitModels[id]) {
      entry.glbRel = unitModels[id].glb;
    }
  }
  fs.writeFileSync(path.join(RAW_DIR, 'mob-catalog.json'), JSON.stringify(mobCatalog, null, 2), 'utf8');
  fs.writeFileSync(path.join(RAW_DIR, 'unit-models.json'), JSON.stringify(unitModels, null, 2), 'utf8');

  resolver.close();
  console.log(`=== extract-mob-models.mjs DONE in ${((Date.now() - t0) / 1000).toFixed(2)}s ===`);
  console.log({
    totalTargetUnitIds: targetUnitIds.size,
    mappedUnitModels: Object.keys(unitModels).length,
    alreadyExisted,
    newlyConverted,
    missingCount: missing.length,
    failedCount: failed.length
  });
  if (missing.length > 0) console.log('Missing models:', missing);
  if (failed.length > 0) console.log('Failed models (first 10):', failed.slice(0, 10));
}

main().catch(err => {
  console.error(err);
  process.exit(1);
});
