/** Decode the exact +1..+15 Kim Xà upgrade table from the map's shop tooltips. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR = path.join(ROOT, 'data/raw/sandbox-dump');
const npc = JSON.parse(fs.readFileSync(path.join(DIR, 'npc-catalog-decoded.json'), 'utf8'));
const slotIds = [741, 742, 743];
const upgrades = [];
for (const id of slotIds) {
  const slot = npc.shopSlots[String(id)];
  if (!slot) throw new Error(`Missing shop slot ${id}`);
  const text = slot.tooltipBbcode.replace(/\[color=[^\]]+\]|\[\/color\]/gi, '');
  const levels = [...text.matchAll(/\[\+(\d+)\]:\s*(\d+)\s+(.+?),\s*Kim Xà cấp\s+(\d+)(?:\s+(\d+))?/gi)].map(m => ({
    upgradeLevel: Number(m[1]), materialCount: Number(m[2]), materialName: m[3].trim(),
    requiredKimXaLevelMin: Number(m[4]), ...(m[5] ? { requiredKimXaLevelMax: Number(m[5]) } : {}),
  }));
  const goldMatch = text.match(/Vàng tiêu hao\s*=\s*cấp cường hóa\s*x\s*(\d+)/i);
  if (levels.length !== 15 || levels.some((x, i) => x.upgradeLevel !== i + 1) || !goldMatch)
    throw new Error(`Incomplete Kim Xà upgrade tooltip at shop slot ${id}: levels=${levels.length}`);
  upgrades.push({ shopSlotId: id, title: slot.title, goldCostPerUpgradeLevel: Number(goldMatch[1]), levels, source: 'npc-catalog-decoded.json.shopSlots.' + id + '.tooltipBbcode' });
}
const result = { source: 'data/raw/sandbox-dump/npc-catalog-decoded.json', equipmentSlots: upgrades.length,
  upgradesPerSlot: upgrades.map(x => x.levels.length), upgrades };
fs.writeFileSync(path.join(DIR, 'kim-xa-upgrades-decoded.json'), JSON.stringify(result, null, 2) + '\n');
console.log(JSON.stringify({ equipmentSlots: result.equipmentSlots, levelsEach: result.upgradesPerSlot }));
