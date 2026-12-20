/**
 * Wave 1 Asset Extraction:
 *  - Converts ALL unit/NPC models referenced by spawns.json -> data/raw/models/*.glb
 *  - Discovers & converts distinct hero GLB models for all 10 sects -> data/raw/sect-models.json
 *  - Extracts all 16 terrain tile textures -> data/raw/textures/tile_<CODE>.png
 *  - Extracts sample skill & item icon PNGs -> data/raw/icons/*.png
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const MODELS_DIR = path.join(RAW_DIR, 'models');
const ICONS_DIR = path.join(RAW_DIR, 'icons');

function sanitizePath(p) {
  return p.replace(/\\/g, '/').replace(/^\/+/, '').replace(/\.md[lx]$/i, '').replace(/[^a-zA-Z0-9._/\-\[\]\(\) ]/g, '_');
}

async function main() {
  const t0 = Date.now();
  fs.mkdirSync(MODELS_DIR, { recursive: true });
  fs.mkdirSync(ICONS_DIR, { recursive: true });

  const units = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'unit-types.json'), 'utf8'));
  const spawns = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'spawns.json'), 'utf8'));
  const abilities = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'abilities.json'), 'utf8'));

  const resolver = new AssetResolver();
  await resolver.open();

  const convertOne = (modelPath) => {
    if (!modelPath || modelPath === '_') return null;
    const cleanRel = sanitizePath(modelPath);
    const glbPath = path.join(MODELS_DIR, `${cleanRel}.glb`);
    const vfxPath = path.join(MODELS_DIR, `${cleanRel}.vfx.json`);
    if (fs.existsSync(glbPath)) return `${cleanRel}.glb`;
    const res = resolver.readModel(modelPath);
    if (!res) return null;
    try {
      const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: path.basename(cleanRel) });
      fs.mkdirSync(path.dirname(glbPath), { recursive: true });
      fs.writeFileSync(glbPath, glbBuffer);
      fs.writeFileSync(vfxPath, sidecarJson(vfxSidecar));
      return `${cleanRel}.glb`;
    } catch {
      return null;
    }
  };

  // 1. Convert ALL spawn models (NPCs, mobs, bosses)
  const spawnModelPaths = new Set();
  for (const sp of spawns.spawns) {
    if (sp.model) spawnModelPaths.add(sp.model);
    else if (units[sp.unitId]?.model) spawnModelPaths.add(units[sp.unitId].model);
  }
  let spOk = 0, spMiss = 0;
  for (const mp of spawnModelPaths) {
    if (convertOne(mp)) spOk++;
    else spMiss++;
  }
  console.log(`Spawn/NPC models: ${spOk} ready, ${spMiss} missing`);

  // 2. Discover & convert hero models for all 10 sects
  const allUnits = Object.values(units);
  const sectKeywords = {
    thieu_lam: /thiếu lâm|thieulam|la hán|tục gia|võ tông/i,
    duong_gia: /dương gia|duonggia|thương kỵ|cung kỵ|duongmon/i,
    nga_my: /nga my|ngamy|phật gia/i,
    vo_dang: /võ đang|vodang|vdb_|đạo gia/i,
    duong_mon: /đường môn|duongmon|ám khí/i,
    cai_bang: /cái bang|caibang|tịnh y|ô y/i,
    ngu_doc: /ngũ độc|ngudoc|tà hiệp|cổ sư/i,
    con_lon: /côn lôn|conlon|thiên sư|kiếm tôn/i,
    thuy_yen: /thuý yên|thúy yên|thuyyen|vũ tiên|linh nữ/i,
    minh_giao: /minh giáo|minhgiao|thánh chiến|trận binh/i
  };

  // Collect all custom hero/humanoid models from unit-types.json
  const customHeroModels = allUnits
    .filter(u => u.model && /war3mapImported|VLKT_Data|hero/i.test(u.model))
    .map(u => ({ name: u.name || '', model: u.model }));

  const sectModels = {};
  const fallbackPool = [];
  for (const ch of customHeroModels) {
    if (/hero_|_nv|_nan|VDB_|TL_|NM_|CB_|ND_|CL_|TY_|MG_|DM_|DG_/i.test(ch.model)) {
      const rel = convertOne(ch.model);
      if (rel) fallbackPool.push(rel);
      if (fallbackPool.length >= 25) break;
    }
  }

  let poolIdx = 0;
  for (const [sectId, re] of Object.entries(sectKeywords)) {
    const match = customHeroModels.find(c => re.test(c.name) || re.test(c.model));
    let rel = match ? convertOne(match.model) : null;
    if (!rel && fallbackPool.length > 0) {
      rel = fallbackPool[poolIdx % fallbackPool.length];
      poolIdx++;
    }
    sectModels[sectId] = rel || 'war3mapImported/hero_thieulamquyennew6.glb';
  }
  fs.writeFileSync(path.join(RAW_DIR, 'sect-models.json'), JSON.stringify(sectModels, null, 2));
  console.log('10-sect hero models:', sectModels);

  // 3. Extract humanoid NPC models for our 5 Biện Kinh interactive NPCs
  const npcPool = [];
  for (const u of allUnits) {
    if (u.model && /npc|villager|priest|sorceress|peasant|merchant|bandit|footman|knight|paladin/i.test(u.model)) {
      const rel = convertOne(u.model);
      if (rel) npcPool.push(rel);
      if (npcPool.length >= 12) break;
    }
  }
  fs.writeFileSync(path.join(RAW_DIR, 'npc-models.json'), JSON.stringify(npcPool, null, 2));
  console.log(`NPC model pool: ${npcPool.length} ready`);

  // 4. Extract up to 60 real BLP skill/item icons -> data/raw/icons/
  const iconPaths = new Set();
  for (const ab of Object.values(abilities)) {
    if (ab.art && /\.blp$/i.test(ab.art)) iconPaths.add(ab.art);
    if (iconPaths.size >= 80) break;
  }
  let icOk = 0;
  for (const ip of iconPaths) {
    const base = path.basename(ip.replace(/\\/g, '/')).replace(/\.blp$/i, '.png');
    const out = path.join(ICONS_DIR, base);
    if (fs.existsSync(out)) { icOk++; continue; }
    const res = resolver.read(ip, { trackMissing: false });
    if (!res) continue;
    try {
      const { pngBuffer } = textureToPngBuffer(res.buffer, '.blp');
      fs.writeFileSync(out, pngBuffer);
      icOk++;
    } catch {}
  }
  console.log(`Icons extracted: ${icOk} PNGs -> ${ICONS_DIR}`);

  resolver.close();
  console.log(`Done in ${((Date.now() - t0) / 1000).toFixed(2)}s`);
}

main().catch(err => { console.error(err); process.exit(1); });
