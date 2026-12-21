// Gán iconPath, dropModelPath và dropModelScale chuẩn VLKT cho game/Content/items.json.
import fs from 'fs';
import { iconPathFor, dropModelFor } from './item-icon-map.mjs';

const file = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content/items.json';
const items = JSON.parse(fs.readFileSync(file, 'utf8'));
for (const it of items) {
  it.iconPath = iconPathFor(it);
  const drop = dropModelFor(it);
  it.dropModelPath = drop.dropModelPath;
  it.dropModelScale = drop.dropModelScale;
}
fs.writeFileSync(file, JSON.stringify(items, null, 2));
console.log(`Updated iconPath + dropModelPath for ${items.length} items`);
