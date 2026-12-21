import fs from 'node:fs';
import { pathToFileURL } from 'node:url';

const overrides = JSON.parse(fs.readFileSync(new URL('./item-category-overrides.json', import.meta.url)));

// Leave inferred types unset: sandbox and gear imports finalize potion and slot metadata later.
export function withItemCategory(item) {
  const category = overrides[item.id];
  const { category: previous, ...base } = item;
  return category ? { ...base, category } : base;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const file = new URL('../../../game/Content/items.json', import.meta.url);
  const items = JSON.parse(fs.readFileSync(file));
  const ids = new Set(items.map(i => i.id));
  for (const [id, category] of Object.entries(overrides)) {
    if (!ids.has(id) || !['Equipment', 'Consumable', 'Material', 'Special'].includes(category))
      throw new Error(`Invalid category override: ${id} -> ${category}`);
  }
  const output = items.map(withItemCategory);
  fs.writeFileSync(file, JSON.stringify(output, null, 2) + '\n');
  console.log(`[items] ${output.length} definitions, ${Object.keys(overrides).length} overrides`);
}
