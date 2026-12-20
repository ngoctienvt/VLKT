import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { parseW3E, writeTerrainOutputs } from './parsers/w3e.mjs';
import { parseDOO } from './parsers/doo.mjs';
import { parseWPM, parseSHD } from './parsers/wpm_shd.mjs';
import { extractObjects } from './parsers/objects.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const OUT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const args = new Set(process.argv.slice(2));
const skipModels = args.has('--no-models');
const skipTextures = args.has('--no-textures');
const maxModelsArg = [...args].find(a => a.startsWith('--max-models='));
const maxModels = maxModelsArg ? parseInt(maxModelsArg.split('=')[1], 10) : 200;

function sanitizePath(p) {
  return p.replace(/\\/g, '/').replace(/^\/+/, '').replace(/[^a-zA-Z0-9._/\-\[\]\(\) ]/g, '_');
}

async function main() {
  const t0 = Date.now();
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const resolver = new AssetResolver();
  await resolver.open();

  console.log('[1/5] Extracting terrain (w3e), pathing (wpm), shadow (shd)...');
  const w3eBuf = resolver.read('war3map.w3e')?.buffer;
  if (!w3eBuf) throw new Error('war3map.w3e not found');
  const w3e = parseW3E(w3eBuf);
  writeTerrainOutputs(w3e, OUT_DIR);
  console.log(`  Terrain: ${w3e.cellsX}x${w3e.cellsY} cells, ${w3e.groundTiles.length} ground tiles, ${w3e.cliffTiles.length} cliff tiles`);

  const wpmBuf = resolver.read('war3map.wpm')?.buffer;
  if (wpmBuf) {
    const wpm = parseWPM(wpmBuf);
    fs.writeFileSync(path.join(OUT_DIR, 'pathing.json'), JSON.stringify({ version: wpm.version, width: wpm.width, height: wpm.height }));
    fs.writeFileSync(path.join(OUT_DIR, 'pathing.bin'), wpm.data);
  }
  const shdBuf = resolver.read('war3map.shd')?.buffer;
  if (shdBuf) {
    const shd = parseSHD(shdBuf, w3e.cellsX * 4, w3e.cellsY * 4);
    fs.writeFileSync(path.join(OUT_DIR, 'shadow.bin'), shd.data);
  }

  console.log('[2/5] Extracting doodads (war3map.doo)...');
  const dooBuf = resolver.read('war3map.doo')?.buffer;
  if (!dooBuf) throw new Error('war3map.doo not found');
  const doo = parseDOO(dooBuf);
  fs.writeFileSync(path.join(OUT_DIR, 'doodads.json'), JSON.stringify({ ...doo, blockers: undefined }));
  console.log(`  Doodads: ${doo.doodads.length} kept (${doo.filteredCount} blockers/invisible filtered out of ${doo.totalInFile})`);

  console.log('[3/5] Extracting units, abilities, items, doodad types, strings...');
  const objs = extractObjects(resolver);
  fs.writeFileSync(path.join(OUT_DIR, 'unit-types.json'), JSON.stringify(objs.units, null, 2));
  fs.writeFileSync(path.join(OUT_DIR, 'abilities.json'), JSON.stringify(objs.abilities, null, 2));
  fs.writeFileSync(path.join(OUT_DIR, 'items.json'), JSON.stringify(objs.items, null, 2));
  fs.writeFileSync(path.join(OUT_DIR, 'doodad-types.json'), JSON.stringify(objs.doodadTypes, null, 2));
  fs.writeFileSync(path.join(OUT_DIR, 'strings.json'), JSON.stringify(objs.strings, null, 2));
  console.log(`  Units: ${Object.keys(objs.units).length}, Abilities: ${Object.keys(objs.abilities).length}, Items: ${Object.keys(objs.items).length}, DoodadTypes: ${Object.keys(objs.doodadTypes).length}`);

  const modelReport = { converted: 0, failed: [], missing: [] };
  if (!skipModels) {
    console.log(`[4/5] Converting prioritized MDX models -> GLB + VFX sidecars (limit=${maxModels})...`);
    const modelsDir = path.join(OUT_DIR, 'models');
    fs.mkdirSync(modelsDir, { recursive: true });

    // Prioritize: hero models, used doodad models, then unit models
    const modelPaths = new Set();
    for (const u of Object.values(objs.units)) {
      if (u.isHero && u.model) modelPaths.add(u.model);
    }
    const usedDoodadIds = new Set(doo.doodads.map(d => d.id));
    for (const id of usedDoodadIds) {
      const dt = objs.doodadTypes[id];
      if (dt?.file) modelPaths.add(dt.file);
    }
    for (const u of Object.values(objs.units)) {
      if (u.model) modelPaths.add(u.model);
    }

    let count = 0;
    for (const mp of modelPaths) {
      if (count >= maxModels) break;
      const res = resolver.readModel(mp);
      if (!res) {
        modelReport.missing.push(mp);
        continue;
      }
      const cleanRel = sanitizePath(mp.replace(/\.md[lx]$/i, ''));
      const glbPath = path.join(modelsDir, `${cleanRel}.glb`);
      const vfxPath = path.join(modelsDir, `${cleanRel}.vfx.json`);
      if (fs.existsSync(glbPath) && fs.existsSync(vfxPath)) {
        modelReport.converted++;
        count++;
        continue;
      }
      try {
        const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: path.basename(cleanRel) });
        fs.mkdirSync(path.dirname(glbPath), { recursive: true });
        fs.writeFileSync(glbPath, glbBuffer);
        fs.writeFileSync(vfxPath, sidecarJson(vfxSidecar));
        modelReport.converted++;
        count++;
      } catch (err) {
        modelReport.failed.push({ path: mp, error: err.message });
      }
    }
    console.log(`  Models converted: ${modelReport.converted}, failed: ${modelReport.failed.length}, missing: ${modelReport.missing.length}`);
  } else {
    console.log('[4/5] Skipping model conversion (--no-models)');
  }

  const texReport = { converted: 0, failed: 0 };
  if (!skipTextures) {
    console.log('[5/5] Extracting terrain tile textures & minimap...');
    const texDir = path.join(OUT_DIR, 'textures');
    fs.mkdirSync(texDir, { recursive: true });
    // Minimap
    const mm = resolver.read('war3mapMap.blp', { trackMissing: false });
    if (mm) {
      const { pngBuffer } = textureToPngBuffer(mm.buffer, '.blp');
      fs.writeFileSync(path.join(texDir, 'minimap.png'), pngBuffer);
      texReport.converted++;
    }
    // Extract ALL 16 TerrainArt BLPs + cliff + water (w3x overrides take priority over CASC)
    const tileTexMap = {
      Ldrt: 'TerrainArt\\LordaeronSummer\\Lords_Dirt.blp',
      Ldro: 'TerrainArt\\LordaeronSummer\\Lords_DirtRough.blp',
      Ldrg: 'TerrainArt\\LordaeronSummer\\Lords_DirtGrass.blp',
      Lrok: 'TerrainArt\\LordaeronSummer\\Lords_Rock.blp',
      Lgrs: 'TerrainArt\\LordaeronSummer\\Lords_Grass.blp',
      Lgrd: 'TerrainArt\\LordaeronSummer\\Lords_GrassDark.blp',
      cBc2: 'TerrainArt\\Barrens\\Barrens_Desert.blp',
      cAc1: 'TerrainArt\\Ashenvale\\Ashen_Grass.blp',
      cVc2: 'TerrainArt\\Village\\Village_Dirt.blp',
      cIc1: 'TerrainArt\\Icecrown\\Ice_Snow.blp',
      cIc2: 'TerrainArt\\Icecrown\\Ice_RuneBricks.blp',
      Wsng: 'TerrainArt\\LordaeronWinter\\Lordw_SnowGrass.blp',
      Wrok: 'TerrainArt\\LordaeronWinter\\Lordw_Rock.blp',
      Zsan: 'TerrainArt\\Ruins\\Ruins_Sand.blp',
      Adrg: 'TerrainArt\\Ashenvale\\Ashen_DirtGrass.blp',
      Qstp: 'TerrainArt\\VillageFall\\VillageFall_StonePath.blp',
      Fdrg: 'TerrainArt\\LordaeronFall\\Lordf_DirtGrass.blp',
      Zdrg: 'TerrainArt\\Ruins\\Ruins_DirtGrass.blp',
      Idki: 'TerrainArt\\Icecrown\\Ice_DarkIce.blp'
    };
    for (const [code, blpPath] of Object.entries(tileTexMap)) {
      const res = resolver.read(blpPath, { trackMissing: false });
      if (!res) continue;
      try {
        const { pngBuffer } = textureToPngBuffer(res.buffer, '.blp');
        fs.writeFileSync(path.join(texDir, `tile_${code}.png`), pngBuffer);
        texReport.converted++;
      } catch { texReport.failed++; }
    }
    for (const [outName, blpPath] of [
      ['cliff_CLdi.png', 'ReplaceableTextures\\Cliff\\Cliff0.blp'],
      ['cliff_CLgr.png', 'ReplaceableTextures\\Cliff\\Cliff1.blp'],
      ['water_00.png', 'ReplaceableTextures\\Water\\Water00.blp']
    ]) {
      const res = resolver.read(blpPath, { trackMissing: false });
      if (!res) continue;
      try {
        const { pngBuffer } = textureToPngBuffer(res.buffer, '.blp');
        fs.writeFileSync(path.join(texDir, outName), pngBuffer);
        texReport.converted++;
      } catch { texReport.failed++; }
    }
    console.log(`  Textures converted: ${texReport.converted}, failed: ${texReport.failed}`);
  }

  const assetReport = {
    generatedAt: new Date().toISOString(),
    elapsedMs: Date.now() - t0,
    resolverStats: resolver.stats,
    counts: {
      terrainCells: `${w3e.cellsX}x${w3e.cellsY}`,
      doodads: doo.doodads.length,
      doodadTypesUsed: new Set(doo.doodads.map(d => d.id)).size,
      unitTypes: Object.keys(objs.units).length,
      abilities: Object.keys(objs.abilities).length,
      items: Object.keys(objs.items).length
    },
    models: modelReport,
    textures: texReport,
    missingSample: [...resolver.missing].slice(0, 50)
  };
  fs.writeFileSync(path.join(OUT_DIR, 'asset-report.json'), JSON.stringify(assetReport, null, 2));
  resolver.close();
  console.log(`Done in ${((Date.now() - t0) / 1000).toFixed(2)}s -> ${OUT_DIR}`);
}

main().catch(err => {
  console.error(err);
  process.exit(1);
});
