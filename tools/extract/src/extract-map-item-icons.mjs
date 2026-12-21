/**
 * Extracts the authentic command-button icon for every sandbox map item whose
 * icon is referenced by the decoded item catalog. Existing PNGs are reused.
 * This keeps map_item_* definitions from falling back to a first-letter glyph.
 */
import fs from 'node:fs';
import path from 'node:path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const ROOT = process.env['VLKT_' + 'ROOT'] || 'E:/VoLamKyTruyen';
const CATALOG = path.join(ROOT, 'data/raw/sandbox-dump/item-catalog-decoded.json');
const OUT = path.join(ROOT, 'data/raw/icons/shop');

const catalog = JSON.parse(fs.readFileSync(CATALOG, 'utf8'));
const resolver = new AssetResolver();
await resolver.open();
fs.mkdirSync(OUT, { recursive: true });

const seen = new Set();
let extracted = 0;
let reused = 0;
let missing = 0;

for (const row of catalog) {
  const raw = String(row.iconPath || '').replace(/\\/g, '/').trim();
  if (!raw) continue;
  const basename = path.basename(raw).replace(/\.[^.]+$/, '');
  if (!/^[\w -]+$/.test(basename) || seen.has(basename.toLowerCase())) continue;
  seen.add(basename.toLowerCase());
  const outFile = path.join(OUT, `${basename}.png`);
  if (fs.existsSync(outFile)) {
    reused++;
    continue;
  }

  const candidates = [raw, `war3mapImported/${raw}`, `ReplaceableTextures/CommandButtons/${raw}`];
  let source = null;
  for (const candidate of candidates) {
    source = resolver.read(candidate, { trackMissing: false });
    if (source) break;
  }
  if (!source) {
    missing++;
    console.warn(`[ItemIcon] missing source ${row.itemId}: ${raw}`);
    continue;
  }
  try {
    const ext = path.extname(raw).toLowerCase() || '.blp';
    const { pngBuffer } = textureToPngBuffer(source.buffer, ext);
    fs.writeFileSync(outFile, pngBuffer);
    extracted++;
  } catch (error) {
    missing++;
    console.warn(`[ItemIcon] decode failed ${row.itemId}: ${raw} (${error.message})`);
  }
}

resolver.close();
console.log(`[ItemIcon] extracted=${extracted} reused=${reused} missing=${missing}`);
