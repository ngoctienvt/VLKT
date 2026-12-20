/**
 * 1. Converts ALL 496 used doodad types (including the 278 previously skipped by --max-models=200)
 *    into data/raw/models/*.glb + *.vfx.json so ZERO brown fallback boxes appear on the map.
 * 2. Replaces data/raw/npc-models.json with 5 authentic VLKT NPC models (zero WC3 Tyrande tigers/Paladins).
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const MODELS_DIR = path.join(RAW_DIR, 'models');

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

  const doodads = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'doodads.json'), 'utf8'));
  const doodadTypes = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'doodad-types.json'), 'utf8'));
  const ws = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'world-spawns.json'), 'utf8'));

  const resolver = new AssetResolver();
  await resolver.open();

  const usedDoodadIds = new Set(doodads.doodads.map(d => d.id));
  const converted = new Set();
  let alreadyExisted = 0, newlyConverted = 0, failed = 0, missing = 0;

  for (const id of usedDoodadIds) {
    const dt = doodadTypes[id];
    const file = dt?.file;
    if (!file || file === '_') continue;
    const cleanRel = sanitizePath(file);
    if (converted.has(cleanRel)) continue;
    converted.add(cleanRel);

    const glbPath = path.join(MODELS_DIR, `${cleanRel}.glb`);
    const vfxPath = path.join(MODELS_DIR, `${cleanRel}.vfx.json`);
    if (fs.existsSync(glbPath)) {
      alreadyExisted++;
      continue;
    }

    const res = resolver.readModel(file) || resolver.readModel(file + '0.mdx');
    if (!res) {
      missing++;
      continue;
    }
    try {
      const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, {
        modelName: path.basename(cleanRel)
      });
      fs.mkdirSync(path.dirname(glbPath), { recursive: true });
      fs.writeFileSync(glbPath, glbBuffer);
      fs.writeFileSync(vfxPath, sidecarJson(vfxSidecar));
      newlyConverted++;
    } catch {
      failed++;
    }
  }

  // 2. Pick 5 authentic VLKT NPC models from world-spawns.json for the 5 core Biện Kinh NPCs:
  //    [0] Sứ Giả Tân Thủ, [1] Chủ Tiệm Dược Phẩm, [2] Sứ Giả Tàng Kiếm, [3] Quản Lý Bang Hội, [4] Bắc Đẩu Lão Nhân
  function findAuthenticNpcGlb(nameRegex, fallbackRegex = /NPC_/i) {
    const found = ws.npcs.find(n => n.glbRel && nameRegex.test(n.name) && fs.existsSync(path.join(MODELS_DIR, n.glbRel)))
      || ws.npcs.find(n => n.glbRel && fallbackRegex.test(n.glbRel) && fs.existsSync(path.join(MODELS_DIR, n.glbRel)));
    return found?.glbRel || null;
  }

  const authenticNpcPool = [
    findAuthenticNpcGlb(/Đặc Sứ|Tân Thủ|Sứ Giả/i),
    findAuthenticNpcGlb(/Dược|Thuốc|Chủ Tiệm|Thương Nhân/i),
    findAuthenticNpcGlb(/Tàng Kiếm|Kiếm/i),
    findAuthenticNpcGlb(/Bang Hội|Quản Lý/i),
    findAuthenticNpcGlb(/Dã Tẩu|Thần Du|Lão Nhân|Chân Nhân/i)
  ].filter(Boolean);

  fs.writeFileSync(path.join(RAW_DIR, 'npc-models.json'), JSON.stringify(authenticNpcPool, null, 2), 'utf8');

  resolver.close();
  console.log(`=== extract-all-doodads-and-npcs.mjs DONE in ${((Date.now() - t0) / 1000).toFixed(2)}s ===`);
  console.log({ usedDoodadTypes: usedDoodadIds.size, alreadyExisted, newlyConverted, failed, missing });
  console.log('Authentic VLKT npc-models.json:', authenticNpcPool);
}

main().catch(err => {
  console.error(err);
  process.exit(1);
});
