// Kiểm tra mọi icon vật phẩm / ô shop / kỹ năng trong game/Content: thiếu đường dẫn, hoặc file không có trong data/raw.
// Chạy: node tools/extract/src/audit-item-icons.mjs [file báo cáo]. Thoát mã 1 nếu còn icon hỏng.
import fs from 'node:fs';
import path from 'node:path';

const root = process.env.VLKT_ROOT || path.resolve(import.meta.dirname, '../../..');
const raw = path.join(root, 'data/raw');
const load = file => JSON.parse(fs.readFileSync(path.join(root, 'game/Content', file), 'utf8'));
const PREFIX = 'war3mapImported_';
const GENERIC = 'icons/items/generic.png';

// Cùng quy tắc với UiAssets.ResolveFile: tên có hoặc không có tiền tố war3mapImported_.
function exists(rel) {
  if (!rel) return false;
  const dir = path.dirname(rel), name = path.basename(rel);
  const alt = name.startsWith(PREFIX) ? name.slice(PREFIX.length) : PREFIX + name;
  return [name, alt].some(n => fs.existsSync(path.join(raw, dir, n)));
}

const sandbox = load('sandbox.json'), gear = load('jass-gear.json');
const items = new Map(load('items.json').map(x => [x.id, x]));
for (const key of ['craftedGear', 'tierGear', 'assassinWeapons', 'thaiHu', 'rings', 'potions', 'additions'])
  for (const x of sandbox[key]) if (x.id) items.set(x.id, { ...items.get(x.id), ...x });
for (const x of gear.items) if (!items.has(x.id)) items.set(x.id, x);
for (const [code, iconPath] of Object.entries(gear.icons)) {
  const id = `map_equip_${code}`;
  if (items.has(id)) items.set(id, { ...items.get(id), iconPath });
}
const rows = [
  ...items.values(),
  ...Object.values(sandbox.npc.shopSlots).map(s => ({ id: `shop:${s.id}`, name: s.title, iconPath: s.iconPath })),
  ...load('skills.json').filter(s => s.iconPath),
];
const brief = x => ({ id: x.id, name: x.name, iconPath: x.iconPath || '' });
const missingIcons = rows.filter(x => !exists(x.iconPath)).map(brief);
const genericIcons = rows.filter(x => x.iconPath === GENERIC).map(brief);
const missingDropModels = sandbox.additions.filter(x => !exists(path.join('models', x.dropModelPath || '')))
  .map(x => ({ id: x.id, name: x.name, dropModelPath: x.dropModelPath || '' }));
const ok = missingIcons.length === 0 && missingDropModels.length === 0;
const report = { generatedAt: new Date().toISOString(), checked: rows.length, missingIcons, genericIcons, missingDropModels, status: ok ? 'PASS' : 'CONCERNS' };
const output = path.join(root, process.argv[2] || 'plans/reports/item-icon-audit.log');
fs.mkdirSync(path.dirname(output), { recursive: true });
fs.writeFileSync(output, JSON.stringify(report, null, 2) + '\n', 'utf8');
console.log(`[ItemIconAudit] ${report.status} checked=${rows.length} missingIcons=${missingIcons.length} generic=${genericIcons.length} missingDropModels=${missingDropModels.length}`);
for (const x of missingIcons) console.log(`  missing ${x.id}: ${x.name} -> ${x.iconPath || '(no path)'}`);
if (!ok) process.exitCode = 1;
