/**
 * Export decoded, Godot-ready JSON catalogs from sandbox-dump/hashtables.json
 *
 * Produces:
 *  - data/raw/sandbox-dump/boss-mob-stats.json      (173 bosses/mobs from cU)
 *  - data/raw/sandbox-dump/corpse-summon-stats.json (corpse summons from cX)
 *  - data/raw/sandbox-dump/item-catalog-decoded.json (501 items from dm)
 */
import fs from 'fs';
import path from 'path';

const DUMP_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/sandbox-dump';
const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';

const ht = JSON.parse(fs.readFileSync(path.join(DUMP_DIR, 'hashtables.json'), 'utf8'));
const unitTypes = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'unit-types.json'), 'utf8'));

// The map creates custom items from two ability string tables. `dn` is the
// one-based level index into XVAW (1..400) or JSrA (401..501).
const abilityStringsPath = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map/Units/CampaignAbilityStrings.txt';
const abilityStrings = fs.readFileSync(abilityStringsPath, 'utf8');
function splitCsv(value) {
  const result = []; let current = ''; let quoted = false;
  for (const ch of value) {
    if (ch === '"') quoted = !quoted;
    else if (ch === ',' && !quoted) { result.push(current); current = ''; }
    else current += ch;
  }
  result.push(current);
  return result;
}
function abilityLevels(rawcode, key) {
  const start = abilityStrings.indexOf(`[${rawcode}]`);
  if (start < 0) return [];
  const next = abilityStrings.indexOf('\n[', start + rawcode.length + 2);
  const block = abilityStrings.slice(start, next < 0 ? undefined : next);
  const line = block.match(new RegExp(`^${key}=(.*)$`, 'm'))?.[1];
  return line ? splitCsv(line).map(value => value.replace(/^"|"$/g, '')) : [];
}
// XVAW lists fewer tooltips than names (399 of 400). Pad it so JSrA still starts at 401;
// a level past the end of a list shows the last listed text.
const FIRST_TABLE_LEVELS = 400;
const itemTexts = key => {
  const first = abilityLevels('XVAW', key);
  while (first.length < FIRST_TABLE_LEVELS) first.push(first.at(-1));
  if (first.length !== FIRST_TABLE_LEVELS) throw new Error(`XVAW ${key}: ${first.length} levels`);
  return ['', ...first, ...abilityLevels('JSrA', key)];
};
const itemNames = itemTexts('Tip');
const itemTooltips = itemTexts('Ubertip');

// 1. Decode cU -> boss-mob-stats.json
const bossMobStats = [];
for (const [label, fields] of Object.entries(ht.cU?.data || {})) {
  const m = label.match(/^(\w{4})(?:\s*\((.*)\))?$/);
  const code = m ? m[1] : label;
  const name = m?.[2] || unitTypes[code]?.name || code;
  bossMobStats.push({
    code,
    name,
    baseDamage: fields['105'] ?? 0,          // Ei
    maxHp: fields['87'] ?? 0,                // EL
    physDefense: fields['38'] ?? 0,          // EH (Ngoại phòng)
    magicDefense: fields['39'] ?? 0,         // E2 (Nội phòng)
    accuracy: fields['25'] ?? 0,             // E6 (Chính xác)
    dodge: fields['27'] ?? 0,                // ED (Né tránh)
    crit: fields['31'] ?? 0,                 // ES (Bạo kích)
    critDamage: fields['36'] ?? 0,           // E7 (ST bạo kích)
    critDefense: fields['33'] ?? 0,          // E8 (PT bạo kích)
    critDamageReduction: fields['37'] ?? 0,  // EV (Giảm ST bạo kích)
    rebirthTier: fields['122'] ?? 0,         // cy (Chuyển sinh)
    extraParam: fields['136'] ?? 0           // DUm
  });
}
bossMobStats.sort((a, b) => a.rebirthTier - b.rebirthTier || a.maxHp - b.maxHp);
fs.writeFileSync(path.join(DUMP_DIR, 'boss-mob-stats.json'), JSON.stringify(bossMobStats, null, 2), 'utf8');

// 2. Decode cX ([Thi] corpse summons) -> corpse-summon-stats.json
const corpseSummons = [];
for (const [label, fields] of Object.entries(ht.cX?.data || {})) {
  if (!('208' in fields)) continue;
  const m = label.match(/^(\w{4})(?:\s*\((.*)\))?$/);
  const code = m ? m[1] : label;
  const name = m?.[2] || unitTypes[code]?.name || code;
  corpseSummons.push({
    tier: fields['208'],                     // Sk9
    code,
    name,
    hpFactor: fields['203'] ?? 0,            // Dk1
    physDefense: fields['204'] ?? 0,         // Dkn
    magicDefense: fields['205'] ?? 0,        // Dko
    baseDamage: fields['206'] ?? 0,          // DkO
    requiredStat: fields['207'] ?? 0         // SkG
  });
}
corpseSummons.sort((a, b) => a.tier - b.tier);
fs.writeFileSync(path.join(DUMP_DIR, 'corpse-summon-stats.json'), JSON.stringify(corpseSummons, null, 2), 'utf8');

// 3. Decode dm -> item-catalog-decoded.json
const itemCatalog = [];
for (const [parentKey, fields] of Object.entries(ht.dm?.data || {})) {
  const numKey = Number(parentKey);
  const itemId = numKey >= 20000 ? numKey - 20000 : numKey;
  const baseObj = fields['157'];
  const baseCode = typeof baseObj === 'object' && baseObj ? baseObj.code : String(baseObj ?? '');
  const baseName = typeof baseObj === 'object' && baseObj ? baseObj.name : '';
  const iconIndex = fields['151'] ?? 0;
  itemCatalog.push({
    itemId,
    dmKey: numKey,
    nameIndex: fields['150'] ?? 0,           // dn
    name: itemNames[fields['150'] ?? 0] ?? '',
    tooltip: itemTooltips[fields['150'] ?? 0] ?? '',
    iconIndex,                               // dq
    iconPath: iconIndex ? `war3mapImported\\BTNvatpham_${iconIndex}.blp` : null,
    itemType: fields['156'] ?? 0,            // dK
    baseItemCode: baseCode,                  // dB
    baseItemName: baseName,
    priceOrValue: fields['154'] ?? 0,        // C5
    tooltipHeight: fields['158'] ?? 0,       // dk
    bindOrFlag: fields['160'] ?? 0,          // AS
    recipeOrAttrs: [
      fields['191'] ?? 0,                    // ScL
      fields['192'] ?? 0,                    // Sc2
      fields['193'] ?? 0,                    // Scg
      fields['194'] ?? 0                     // ScF
    ]
  });
}
itemCatalog.sort((a, b) => a.itemId - b.itemId);
fs.writeFileSync(path.join(DUMP_DIR, 'item-catalog-decoded.json'), JSON.stringify(itemCatalog, null, 2), 'utf8');

if (itemCatalog.some(item => !item.name)) throw new Error('Some custom item names did not resolve from XVAW/JSrA');

console.log('Exported decoded tables:');
console.log('  boss-mob-stats.json:', bossMobStats.length, 'entries');
console.log('  corpse-summon-stats.json:', corpseSummons.length, 'entries');
console.log('  item-catalog-decoded.json:', itemCatalog.length, 'entries');
