/**
 * Extracts REAL VLKT skill icons (BTNSpell_*.blp -> data/raw/icons/skills/*.png),
 * real menu/HUD icons, and real skill VFX .mdx -> .glb from war3map.deob.j AddSpecialEffect!
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const SKILL_ICON_DIR = path.join(RAW_DIR, 'icons', 'skills');
const VFX_DIR = path.join(RAW_DIR, 'vfx');

async function main() {
  fs.mkdirSync(SKILL_ICON_DIR, { recursive: true });
  fs.mkdirSync(VFX_DIR, { recursive: true });

  const abils = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'abilities.json'), 'utf8'));
  const resolver = new AssetResolver();
  await resolver.open();

  // 1. Find all abilities with war3mapImported\BTNSpell_ or similar custom VLKT skill icons
  const skillMap = {}; // prefix (e.g. TLTG, TLVT, TLTT, CBTY, CBOY, VDDG...) -> list of {id, name, tip, ubertip, hotkey, iconPng}
  let iconsOk = 0;

  for (const a of Object.values(abils)) {
    if (!a.art || !/BTNSpell_|BTN_?Skill|BTN[A-Z]{2,5}\d/i.test(a.art)) continue;
    const baseName = path.basename(a.art.replace(/\\/g, '/')).replace(/\.blp$/i, '');
    const pngFile = `${baseName}.png`;
    const outPath = path.join(SKILL_ICON_DIR, pngFile);

    if (!fs.existsSync(outPath)) {
      const res = resolver.read(a.art, { trackMissing: false });
      if (!res) continue;
      try {
        const { pngBuffer } = textureToPngBuffer(res.buffer, '.blp');
        fs.writeFileSync(outPath, pngBuffer);
        iconsOk++;
      } catch { continue; }
    } else {
      iconsOk++;
    }

    const m = baseName.match(/BTNSpell_([A-Za-z]+)(\d*)/i) || a.name.match(/^([A-Z]{2,5})(\d{2})_/);
    const prefix = m ? m[1].toUpperCase() : 'OTHER';
    if (!skillMap[prefix]) skillMap[prefix] = [];
    skillMap[prefix].push({
      id: a.id,
      name: a.name,
      tip: a.tip,
      ubertip: a.ubertip,
      hotkey: a.hotkey || '',
      icon: `icons/skills/${pngFile}`
    });
  }

  fs.writeFileSync(path.join(RAW_DIR, 'real-sect-skills.json'), JSON.stringify(skillMap, null, 2));
  console.log(`Extracted ${iconsOk} real VLKT skill icons across ${Object.keys(skillMap).length} branch prefixes:`, Object.keys(skillMap).slice(0, 30));

  // 2. Extract real VFX .mdx models from war3map.deob.j AddSpecialEffect calls
  const jSrc = fs.readFileSync((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.deob.j', 'utf8');
  const vfxPaths = new Set();
  for (const m of jSrc.matchAll(/AddSpecialEffect(?:Target)?\s*\(\s*"([^"]+\.md[lx])"/gi)) {
    vfxPaths.add(m[1].replace(/\\\\/g, '\\'));
  }
  console.log(`Found ${vfxPaths.size} unique AddSpecialEffect MDX paths in war3map.j`);

  const convertedVfx = [];
  for (const vp of vfxPaths) {
    if (convertedVfx.length >= 40) break;
    const res = resolver.readModel(vp);
    if (!res) continue;
    const clean = path.basename(vp.replace(/\\/g, '/')).replace(/\.md[lx]$/i, '').replace(/[^a-zA-Z0-9._\-\[\]]/g, '_');
    const outGlb = path.join(VFX_DIR, `${clean}.glb`);
    const outVfx = path.join(VFX_DIR, `${clean}.vfx.json`);
    try {
      if (!fs.existsSync(outGlb)) {
        const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: clean });
        if (glbBuffer.length < 1500) continue; // skip empty dummy effects
        fs.writeFileSync(outGlb, glbBuffer);
        fs.writeFileSync(outVfx, sidecarJson(vfxSidecar));
      }
      convertedVfx.push({ source: vp, glb: `vfx/${clean}.glb` });
    } catch {}
  }
  fs.writeFileSync(path.join(RAW_DIR, 'real-vfx-models.json'), JSON.stringify(convertedVfx, null, 2));
  console.log(`Converted ${convertedVfx.length} real VLKT skill VFX GLBs -> ${VFX_DIR}`);
  resolver.close();
}

main().catch(err => { console.error(err); process.exit(1); });
