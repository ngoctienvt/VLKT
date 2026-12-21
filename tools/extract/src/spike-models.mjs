import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { extractObjects } from './parsers/objects.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

/**
 * Spike 1: Convert 5 representative MDX models:
 *  1) Hero (môn phái)
 *  2) Boss
 *  3) Regular mob (quái)
 *  4) Tree with alpha (cây có alpha)
 *  5) Effect with particle emitters (effect có particle)
 */
async function main() {
  const outDir = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/spikes/models';
  fs.mkdirSync(outDir, { recursive: true });
  const resolver = new AssetResolver();
  await resolver.open();
  const objs = extractObjects(resolver);

  const units = Object.values(objs.units);
  const hero = units.find(u => u.isHero && u.model && resolver.readModel(u.model));
  const boss = units.find(u => !u.isHero && u.hp >= 50000 && u.model && resolver.readModel(u.model));
  const mob = units.find(u => !u.isHero && u.hp > 200 && u.hp < 5000 && u.model && resolver.readModel(u.model));
  const tree = Object.values(objs.doodadTypes).find(d => d.file && /tree/i.test(d.file) && resolver.readModel(d.file, 0));

  // Find an effect with particle emitters from MPQ listfile
  const mpqFiles = resolver.listMpqFiles();
  let effectModel = null;
  for (const f of mpqFiles) {
    if (!/\.mdx$/i.test(f)) continue;
    if (!/(effect|skill|tx|jn|spell|buff|aura)/i.test(f)) continue;
    const res = resolver.read(f, { trackMissing: false });
    if (!res) continue;
    try {
      const { vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: 'probe' });
      if (vfxSidecar.particleEmitters2.length > 0) {
        effectModel = { path: f, buffer: res.buffer };
        break;
      }
    } catch {}
  }

  const picks = [
    { role: 'hero', name: hero?.name, path: hero?.model, res: hero ? resolver.readModel(hero.model) : null },
    { role: 'boss', name: boss?.name, path: boss?.model, res: boss ? resolver.readModel(boss.model) : null },
    { role: 'mob', name: mob?.name, path: mob?.model, res: mob ? resolver.readModel(mob.model) : null },
    { role: 'tree', name: tree?.name, path: tree?.file, res: tree ? resolver.readModel(tree.file, 0) : null },
    { role: 'effect_particle', name: effectModel?.path, path: effectModel?.path, res: effectModel }
  ];

  const report = [];
  for (const p of picks) {
    if (!p.res) {
      report.push({ role: p.role, status: 'MISSING', path: p.path });
      continue;
    }
    try {
      const { glbBuffer, vfxSidecar } = convertMdxToGlb(p.res.buffer, resolver, { modelName: p.role });
      fs.writeFileSync(path.join(outDir, `${p.role}.glb`), glbBuffer);
      fs.writeFileSync(path.join(outDir, `${p.role}.vfx.json`), sidecarJson(vfxSidecar));
      report.push({
        role: p.role,
        name: p.name,
        sourcePath: p.path,
        glbBytes: glbBuffer.length,
        stats: vfxSidecar.stats,
        sequences: vfxSidecar.sequences.map(s => s.name).slice(0, 8),
        status: 'OK'
      });
    } catch (err) {
      report.push({ role: p.role, sourcePath: p.path, status: 'ERROR', error: err.message });
    }
  }

  fs.writeFileSync(path.join(outDir, 'spike-1-summary.json'), JSON.stringify(report, null, 2));
  console.log(JSON.stringify(report, null, 2));
  resolver.close();
}

main().catch(err => { console.error(err); process.exit(1); });
