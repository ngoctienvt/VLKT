import fs from 'node:fs';
import path from 'node:path';

const root = process.env['VLKT_' + 'ROOT'] || 'E:/VoLamKyTruyen';
const raw = path.join(root, 'data/raw');
const load = file => JSON.parse(fs.readFileSync(path.join(root, file), 'utf8'));
const exists = rel => Boolean(rel) && fs.existsSync(path.join(raw, rel));
const items = load('game/Content/items.json');
const sandbox = load('game/Content/sandbox.json');
const all = [...items, ...sandbox.additions];
const missingIcons = all.filter(x => !exists(x.iconPath)).map(x => ({ id: x.id, name: x.name, iconPath: x.iconPath || '' }));
const missingModels = sandbox.additions.filter(x => !exists(path.join('models', x.dropModelPath || '')))
  .map(x => ({ id: x.id, name: x.name, dropModelPath: x.dropModelPath || '' }));
const report = {
  generatedAt: new Date().toISOString(),
  generatedItems: items.length,
  sandboxAdditions: sandbox.additions.length,
  missingIcons,
  missingDropModels: missingModels,
  status: missingIcons.length === 0 && missingModels.length === 0 ? 'PASS' : 'CONCERNS'
};
const output = process.argv[2] || 'plans/reports/item-icon-audit.log';
fs.mkdirSync(path.dirname(path.join(root, output)), { recursive: true });
fs.writeFileSync(path.join(root, output), JSON.stringify(report, null, 2) + '\n', 'utf8');
console.log(`[ItemIconAudit] ${report.status} items=${items.length} additions=${sandbox.additions.length} missingIcons=${missingIcons.length} missingDropModels=${missingModels.length}`);
if (missingIcons.length) console.log('[ItemIconAudit] missing icons:', missingIcons.map(x => `${x.id}:${x.name}`).join(' | '));
