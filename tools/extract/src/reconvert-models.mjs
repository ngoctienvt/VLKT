/**
 * Dựng lại toàn bộ model nhân vật/quái/công trình/vật phẩm đã có trong data/raw/models (.glb + .vfx.json) từ file gốc,
 * dùng cùng tham số với các script trích ban đầu (modelName = tên file). Dùng khi bộ chuyển đổi được sửa lỗi.
 * Chạy: node tools/extract/src/reconvert-models.mjs [--only=<chuỗi trong đường dẫn>]
 */
import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { convertMdxToGlb, sidecarJson } from './parsers/mdx2glb.mjs';

const ROOT = path.resolve(import.meta.dirname, '../../../data/raw/models');
const olderMin = +(process.argv.find(a => a.startsWith('--older-min='))?.slice(12) || 0); // chỉ dựng lại file cũ hơn N phút (chạy tiếp sau khi bị ngắt)
const only = process.argv.find(a => a.startsWith('--only='))?.slice(7)?.toLowerCase();
const walk = d => fs.readdirSync(d, { withFileTypes: true })
  .flatMap(e => e.isDirectory() ? walk(path.join(d, e.name)) : e.name.endsWith('.glb') ? [path.join(d, e.name)] : []);

const resolver = new AssetResolver();
await resolver.open();
const report = { ok: 0, missing: [], failed: [] };
for (const glb of walk(ROOT)) {
  const rel = path.relative(ROOT, glb).replace(/\.glb$/, '').replace(/\//g, '\\');
  if (only && !rel.toLowerCase().includes(only)) continue;
  if (olderMin && Date.now() - fs.statSync(glb).mtimeMs < olderMin * 60000) continue;
  const res = resolver.readModel(rel + '.mdx') || resolver.readModel(rel + '.mdl') || resolver.readModel(rel);
  if (!res) { report.missing.push(rel); continue; }
  try {
    const { glbBuffer, vfxSidecar } = convertMdxToGlb(res.buffer, resolver, { modelName: path.win32.basename(rel) });
    fs.writeFileSync(glb, glbBuffer);
    fs.writeFileSync(glb.replace(/\.glb$/, '.vfx.json'), sidecarJson(vfxSidecar));
    report.ok++;
  } catch (e) { report.failed.push(`${rel}: ${e.message}`); }
}
resolver.close();
console.log(JSON.stringify(report, null, 1));
