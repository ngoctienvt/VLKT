/**
 * Rawcode -> { name, kind } catalog from a map's extracted object data.
 * Generic sources: `*AbilityStrings.txt`, `*UnitStrings.txt`, `ItemStrings.txt`,
 * `AbilityBuffData.slk`/`UpgradeData.slk` (Name columns), plus optional JSON files
 * shaped as { code: name }, { code: { name } } or [ { id|code, name } ].
 */
import fs from 'fs';
import path from 'path';

const stripColor = s => String(s || '').replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '').replace(/\|n/g, ' ').trim();

function kindOfFile(file) {
  if (/Ability/i.test(file) && /Buff/i.test(file)) return 'buff';
  if (/Ability/i.test(file)) return 'ability';
  if (/Item/i.test(file)) return 'item';
  if (/Upgrade/i.test(file)) return 'upgrade';
  if (/Unit/i.test(file)) return 'unit';
  return 'object';
}

function addEntry(catalog, code, name, kind) {
  if (!code || code.length !== 4 || !name) return;
  const clean = stripColor(name);
  if (!clean || catalog.has(code)) return;
  catalog.set(code, { name: clean, kind });
}

/** Read `[code]` sections of a WC3 strings .txt file (Name=, then Tip= fallback). */
function loadStringsTxt(catalog, file, kind) {
  let id = null;
  const tips = new Map();
  for (const line of fs.readFileSync(file, 'utf8').split(/\r?\n/)) {
    const sec = line.match(/^\[(\w{4})\]/);
    if (sec) { id = sec[1]; continue; }
    if (!id) continue;
    const n = line.match(/^Name=(.*)/);
    if (n) addEntry(catalog, id, n[1].replace(/^"|"$/g, ''), kind);
    const t = line.match(/^Tip=(.*)/);
    if (t && !tips.has(id)) tips.set(id, t[1].split(',')[0].replace(/^"|"$/g, ''));
  }
  for (const [code, tip] of tips) addEntry(catalog, code, tip, kind);
}

/** Read code + Name/comments column of a SLK table. */
function loadSlk(catalog, file, kind) {
  const rows = new Map();
  let y = 0;
  let x = 0;
  for (const line of fs.readFileSync(file, 'latin1').split(/\r?\n/)) {
    if (!line.startsWith('C;')) continue;
    let v = null;
    for (const part of line.split(';').slice(1)) {
      if (part[0] === 'Y') y = +part.slice(1);
      else if (part[0] === 'X') x = +part.slice(1);
      else if (part[0] === 'K') v = part.slice(1).replace(/^"|"$/g, '');
    }
    if (v === null) continue;
    if (!rows.has(y)) rows.set(y, []);
    rows.get(y)[x] = v;
  }
  const header = rows.get(1) || [];
  const nameCol = header.findIndex(h => /^(name|editorname|comments)$/i.test(h || ''));
  if (nameCol < 0) return;
  for (const [r, arr] of rows) if (r > 1) addEntry(catalog, arr[1], arr[nameCol], kind);
}

/** Merge a JSON name file. Accepts several common shapes. */
function loadJsonNames(catalog, file, kind) {
  const data = JSON.parse(fs.readFileSync(file, 'utf8'));
  const entries = Array.isArray(data) ? data.map(e => [e.id || e.code, e]) : Object.entries(data);
  for (const [code, v] of entries) {
    const name = typeof v === 'string' ? v : (v?.name || v?.tip || v?.Name);
    addEntry(catalog, code, name, v?.kind || kind);
  }
}

/**
 * @param {object} opts
 * @param {string} [opts.mapDir] extracted map folder (searched recursively one level for Units/ etc.)
 * @param {Array<{file: string, kind?: string}>} [opts.jsonFiles] extra name sources, loaded first (highest priority)
 * @returns {Map<string, {name: string, kind: string}>}
 */
export function loadObjectNameCatalog({ mapDir, jsonFiles = [] } = {}) {
  const catalog = new Map();
  for (const j of jsonFiles) if (fs.existsSync(j.file)) loadJsonNames(catalog, j.file, j.kind || 'object');
  if (mapDir && fs.existsSync(mapDir)) {
    const files = [];
    for (const d of [mapDir, path.join(mapDir, 'Units'), path.join(mapDir, 'units')]) {
      if (fs.existsSync(d)) for (const f of fs.readdirSync(d)) files.push(path.join(d, f));
    }
    for (const f of files.filter(f => /Strings\.txt$/i.test(f))) loadStringsTxt(catalog, f, kindOfFile(path.basename(f)));
    for (const f of files.filter(f => /\.slk$/i.test(f))) loadSlk(catalog, f, kindOfFile(path.basename(f)));
  }
  return catalog;
}

/** Vietnamese-safe ASCII PascalCase slug, capped in length. */
export function nameSlug(name, maxLen = 40) {
  const ascii = String(name)
    .replace(/[đĐ]/g, c => (c === 'đ' ? 'd' : 'D'))
    .normalize('NFD').replace(/[\u0300-\u036f]/g, '');
  const words = ascii.split(/[^A-Za-z0-9]+/).filter(Boolean);
  return words.map(w => w[0].toUpperCase() + w.slice(1)).join('').slice(0, maxLen);
}

export const KIND_PREFIX = { ability: 'ABIL', unit: 'UNIT', item: 'ITEM', buff: 'BUFF', upgrade: 'UPG', object: 'OBJ' };
