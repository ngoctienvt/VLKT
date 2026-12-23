/**
 * Trích xuất 100% icon thật của toàn bộ 753 ô shop 5x4 trong VLKT v2.396
 * từ trường ActivatedTooltip (Untip / auut / aut1) của Q3cj và QUHf trong war3map.w3a / AbilityStrings,
 * giải mã BLP/TGA -> PNG vào data/raw/icons/shop/, và cập nhật iconPath trong
 * game/Content/npc-catalog.json + game/Content/items.json.
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { parseObjectMod, parseIniTxt } from './parsers/objects.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const ROOT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '';
const OUT_DIR = path.join(ROOT, 'data/raw/icons/shop');
const CATALOG_PATH = path.join(ROOT, 'game/Content/npc-catalog.json');
const ITEMS_PATH = path.join(ROOT, 'game/Content/items.json');

function splitWc3Slk(s) {
  const out = [];
  let cur = '';
  let inQ = false;
  for (let i = 0; i < s.length; i++) {
    const ch = s[i];
    if (ch === '"') {
      if (inQ && i + 1 < s.length && s[i + 1] === '"') {
        cur += '"';
        i++;
        continue;
      }
      inQ = !inQ;
    } else if (ch === ',' && !inQ) {
      out.push(cur);
      cur = '';
    } else {
      cur += ch;
    }
  }
  out.push(cur);
  return out;
}

const r = new AssetResolver();
await r.open();
fs.mkdirSync(OUT_DIR, { recursive: true });

// 1. Tìm danh sách ActivatedTooltip (Untip) cho Q3cj (1..400) và QUHf (401..800)
const iconPathsBySlot = new Map(); // slotId (1..800) -> wc3 asset path

// Kiểm tra trong các file AbilityStrings / CommandFunc / w3a
const stringFiles = [
  'units\\CampaignAbilityStrings.txt',
  'units\\CommonAbilityStrings.txt',
  'units\\HumanAbilityStrings.txt',
  'units\\ItemAbilityStrings.txt',
  'units\\NeutralAbilityStrings.txt',
  'units\\NightElfAbilityStrings.txt',
  'units\\OrcAbilityStrings.txt',
  'units\\UndeadAbilityStrings.txt',
  'war3map.wts',
];

for (const sf of stringFiles) {
  const res = r.read(sf, { trackMissing: false });
  if (!res || sf.endsWith('.wts')) continue;
  const ini = parseIniTxt(res.buffer);
  for (const [abilId, base] of [['Q3cj', 0], ['QUHf', 400]]) {
    const sec = ini[abilId];
    if (!sec) continue;
    const raw = sec.Untip || sec.untip || sec.Art || '';
    if (!raw) continue;
    const list = splitWc3Slk(raw);
    for (let i = 0; i < list.length; i++) {
      const p = list[i].trim();
      if (p) iconPathsBySlot.set(base + i + 1, p);
    }
  }
}

// Kiểm tra thêm trong war3map.w3a (override object editor)
const w3aRes = r.read('war3map.w3a', { trackMissing: false });
if (w3aRes) {
  const w3a = parseObjectMod(w3aRes.buffer, true);
  for (const [abilId, base] of [['Q3cj', 0], ['QUHf', 400]]) {
    const obj = w3a[abilId];
    if (!obj || !obj.mods) continue;
    for (const [fid, val] of Object.entries(obj.mods)) {
      // aut1 = Untip (ActivatedTooltip) per level
      if (fid === 'aut1' || fid === 'auut') {
        if (typeof val === 'object' && val !== null) {
          for (const [lvStr, pVal] of Object.entries(val)) {
            const lv = parseInt(lvStr, 10);
            if (!Number.isNaN(lv) && lv > 0 && typeof pVal === 'string' && pVal.trim()) {
              iconPathsBySlot.set(base + lv, pVal.trim());
            }
          }
        } else if (typeof val === 'string' && val.trim()) {
          const list = splitWc3Slk(val);
          for (let i = 0; i < list.length; i++) {
            const p = list[i].trim();
            if (p) iconPathsBySlot.set(base + i + 1, p);
          }
        }
      }
    }
  }
}

console.log(`Found ${iconPathsBySlot.size} raw shop icon paths from map data.`);
for (const sampleId of [17, 22, 324, 349, 576, 754]) {
  console.log(`  sample [${sampleId}] -> ${iconPathsBySlot.get(sampleId) || '(missing)'}`);
}

// 2. Giải mã tất cả icon độc nhất sang data/raw/icons/shop/*.png
const assetToRelPng = new Map();
let extracted = 0;
let missing = 0;

function safeFileName(wc3Path) {
  const base = path.basename(wc3Path).replace(/\.[^.]+$/, '');
  return base.replace(/[^a-zA-Z0-9_\-]/g, '_');
}

for (const rawPath of new Set(iconPathsBySlot.values())) {
  const norm = rawPath.replace(/\//g, '\\').trim();
  const key = norm.toLowerCase();
  if (assetToRelPng.has(key)) continue;

  // Thử đọc trực tiếp hoặc với prefix war3mapImported\
  let res = r.read(norm, { trackMissing: false });
  if (!res && !norm.toLowerCase().startsWith('war3mapimported\\')) {
    res = r.read(`war3mapImported\\${norm}`, { trackMissing: false });
  }
  if (!res && !norm.includes('\\')) {
    res = r.read(`ReplaceableTextures\\CommandButtons\\${norm}`, { trackMissing: false });
  }
  // Map ghi .tga nhưng có texture chỉ đóng gói .blp (VK_quat_515, TB_non_402...).
  if (!res && /\.tga$/i.test(norm)) {
    const blp = norm.replace(/\.tga$/i, '.blp');
    res = r.read(blp, { trackMissing: false }) ?? r.read(`war3mapImported\\${blp}`, { trackMissing: false });
  }
  if (!res) {
    missing++;
    console.warn(`  missing shop icon: ${norm}`);
    continue;
  }

  try {
    const ext = path.extname(res.resolvedPath || norm).toLowerCase() || '.blp';
    const { pngBuffer } = textureToPngBuffer(res.buffer, ext);
    const fname = `${safeFileName(norm)}.png`;
    fs.writeFileSync(path.join(OUT_DIR, fname), pngBuffer);
    assetToRelPng.set(key, `icons/shop/${fname}`);
    extracted++;
  } catch (err) {
    missing++;
  }
}

console.log(`Extracted ${extracted} unique shop icons to data/raw/icons/shop/ (${missing} missing/failed).`);

// 3. Cập nhật game/Content/npc-catalog.json và game/Content/items.json
const catalog = JSON.parse(fs.readFileSync(CATALOG_PATH, 'utf8'));
const items = JSON.parse(fs.readFileSync(ITEMS_PATH, 'utf8'));
const itemsById = new Map(items.map(it => [it.id, it]));

let updatedSlots = 0;
let updatedItems = 0;

for (const [sidStr, slot] of Object.entries(catalog.shopSlots)) {
  const sid = parseInt(sidStr, 10);
  const rawPath = iconPathsBySlot.get(sid);
  if (!rawPath) continue;
  const relPng = assetToRelPng.get(rawPath.replace(/\//g, '\\').trim().toLowerCase());
  if (!relPng) continue;

  slot.iconPath = relPng;
  updatedSlots++;

  if (slot.outputItemId && itemsById.has(slot.outputItemId)) {
    itemsById.get(slot.outputItemId).iconPath = relPng;
    updatedItems++;
  }
}

// Bảo đảm không còn slot/item nào trỏ tới đường dẫn icon không tồn tại trên đĩa
const rawDataRoot = path.join(ROOT, 'data/raw');
const fallbackIcon = 'icons/items/generic.png';
let fixedBroken = 0;
for (const slot of Object.values(catalog.shopSlots)) {
  if (!slot.iconPath || !fs.existsSync(path.join(rawDataRoot, slot.iconPath))) {
    slot.iconPath = fallbackIcon;
    fixedBroken++;
  }
}
for (const it of items) {
  if (!it.iconPath || !fs.existsSync(path.join(rawDataRoot, it.iconPath))) {
    it.iconPath = fallbackIcon;
    fixedBroken++;
  }
}

fs.writeFileSync(CATALOG_PATH, JSON.stringify(catalog, null, 2), 'utf8');
fs.writeFileSync(ITEMS_PATH, JSON.stringify(items, null, 2), 'utf8');
r.close();

console.log(`Updated ${updatedSlots} shop slots, ${updatedItems} items, fixed ${fixedBroken} broken paths.`);
