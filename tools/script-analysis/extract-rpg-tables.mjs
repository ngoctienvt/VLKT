/**
 * Extract missing RPG progression tables from war3map.deob.j + CampaignAbilityStrings.txt:
 *  - data/raw/sandbox-dump/quests-decoded.json  (19 quests from zof)
 *  - data/raw/sandbox-dump/sets-decoded.json    (95 equipment sets from zo4 + N7Sb names)
 *  - data/raw/sandbox-dump/outfits-decoded.json (41 outfits + 13 auras + sect variants from zou)
 */
import fs from 'fs';
import path from 'path';

const DEOB_FILE = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.deob.j';
const MAP_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map';
const OUT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/sandbox-dump';

const lines = fs.readFileSync(DEOB_FILE, 'utf8').split(/\r?\n/);
const stripColor = s => String(s ?? '').replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '').trim();

// Load multi-level Tip= from CampaignAbilityStrings.txt for N7Sb (-TB_BO_TRANG_BI_NAME)
function loadAbilityTips(rawcode) {
  const p = path.join(MAP_DIR, 'Units/CampaignAbilityStrings.txt');
  const txt = fs.readFileSync(p, 'utf8');
  const idx = txt.indexOf(`[${rawcode}]`);
  if (idx === -1) return [];
  const nextSec = txt.indexOf('\n[', idx + 6);
  const block = txt.slice(idx, nextSec === -1 ? txt.length : nextSec);
  const m = block.match(/^Tip=(.*)$/m);
  if (!m) return [];
  return m[1].split(',').map(s => stripColor(s.replace(/^"|"$/g, '')));
}

// 1. Extract 19 Quests from zof
const quests = [];
let inZof = false;
for (const [lineIndex, line] of lines.entries()) {
  const t = line.trim();
  if (t.startsWith('function zof ')) { inZof = true; continue; }
  if (inZof && t === 'endfunction') break;
  if (!inZof) continue;
  const m = t.match(/SaveStr\(la,z7w\(EY,lw\),(\d+),(.+)\)$/);
  if (m) {
    const id = Number(m[1]);
    // JASS concatenates the color-code variable Cu between string literals.
    // Decode the literal fragments without leaving source quote delimiters behind.
    const text = stripColor([...m[2].matchAll(/"((?:[^"\\]|\\.)*)"/g)]
      .map(x => x[1].replace(/\\n/g, ' ')).join(''));
    const lvlM = text.match(/cấp độ:\s*(\d+)/i);
    const csM = text.match(/chuyển sinh\s*(\d+)/i);
    const meeting = text.match(/Tới gặp\s+(.+?)\s+để tiếp nhận nhiệm vụ/i)?.[1] ?? null;
    const meetingParts = meeting?.split(/\s+ở\s+/i) ?? [];
    quests.push({
      questId: id,
      requiredLevel: lvlM ? Number(lvlM[1]) : 1,
      requiredChuyenSinh: csM ? Number(csM[1]) : 0,
      prerequisiteDescription: text.replace(/^Yêu cầu[^:]*:\s*\d+\s*/i, '').trim(),
      meetingNpc: meetingParts[0] ?? null,
      meetingLocation: meetingParts[1] ?? null,
      description: text,
      source: { function: 'zof', line: lineIndex + 1, expression: m[2] }
    });
  }
}
quests.sort((a, b) => a.questId - b.questId);
fs.writeFileSync(path.join(OUT_DIR, 'quests-decoded.json'), JSON.stringify(quests, null, 2), 'utf8');

// 2. Extract 95 Equipment Sets from zo4 + N7Sb
const setNames = loadAbilityTips('N7Sb');
const setBonuses = new Map(); // setId -> { tier1, tier2 }
let inZo4 = false;
let currentIds = [];
let curT1 = null, curT2 = null;

function flushSetBranch() {
  for (const id of currentIds) {
    setBonuses.set(id, { tier1: curT1 || '', tier2: curT2 || '' });
  }
  currentIds = [];
  curT1 = null;
  curT2 = null;
}

for (const line of lines) {
  const t = line.trim();
  if (t.startsWith('function zo4 ')) { inZo4 = true; continue; }
  if (inZo4 && t === 'endfunction') { flushSetBranch(); break; }
  if (!inZo4) continue;

  const condM = t.match(/^(?:if|elseif)\s+(.+)\s+then$/);
  if (condM) {
    flushSetBranch();
    const cond = condM[1];
    // Range: OK>=a and OK<=b
    const rangeM = cond.match(/OK>=(\d+)\s+and\s+OK<=(\d+)/);
    if (rangeM) {
      for (let k = Number(rangeM[1]); k <= Number(rangeM[2]); k++) currentIds.push(k);
    } else {
      for (const em of cond.matchAll(/OK==(\d+)/g)) {
        currentIds.push(Number(em[1]));
      }
    }
    continue;
  }
  const t1m = t.match(/\+O9\+"([^"]+)"/);
  if (t1m) curT1 = t1m[1].replace(/^-\s*/, '').trim();
  const t2m = t.match(/\+Ox\+"([^"]+)"/);
  if (t2m) curT2 = t2m[1].replace(/^-\s*/, '').trim();
}

const maxSetId = Math.max(setNames.length, ...setBonuses.keys());
const sets = [];
for (let id = 1; id <= maxSetId; id++) {
  const b = setBonuses.get(id);
  if (!b && !setNames[id - 1]) continue;
  sets.push({
    setId: id,
    name: setNames[id - 1] || `Set #${id}`,
    tier1Bonus: b?.tier1 || '',
    tier2Bonus: b?.tier2 || ''
  });
}
fs.writeFileSync(path.join(OUT_DIR, 'sets-decoded.json'), JSON.stringify(sets, null, 2), 'utf8');

// 3. Extract 41 Outfits + 13 Auras + Per-Sect overrides from zou
const outfits = { defaultOutfits: {}, defaultAuras: {}, bySect: {} };
let inZou = false;
let curSect = null;
for (const line of lines) {
  const t = line.trim();
  if (t.startsWith('function zou ')) { inZou = true; continue; }
  if (inZou && t === 'endfunction') break;
  if (!inZou) continue;

  const sm = t.match(/^if\s+B2\[lk\]==(\d+)\s+then$/);
  if (sm) { curSect = sm[1]; if (!outfits.bySect[curSect]) outfits.bySect[curSect] = { outfits: {}, auras: {} }; continue; }
  if (t === 'endif') { curSect = null; continue; }

  const om = t.match(/SaveInteger\(la,z7w\((SVn|SVo),lk\),(\d+),'(\w{4})'(?:\/\*([^*]*)\*\/)?\)/);
  if (om) {
    const [, tbl, idx, code, label] = om;
    const entry = { code, label: (label || '').trim() };
    if (curSect === null) {
      if (tbl === 'SVn') outfits.defaultOutfits[idx] = entry;
      else outfits.defaultAuras[idx] = entry;
    } else {
      if (tbl === 'SVn') outfits.bySect[curSect].outfits[idx] = entry;
      else outfits.bySect[curSect].auras[idx] = entry;
    }
  }
}
fs.writeFileSync(path.join(OUT_DIR, 'outfits-decoded.json'), JSON.stringify(outfits, null, 2), 'utf8');

console.log('Extracted RPG tables:');
console.log('  quests-decoded.json:', quests.length, 'quests');
console.log('  sets-decoded.json:', sets.length, 'equipment sets (named:', sets.filter(s => !s.name.startsWith('Set #')).length + ')');
console.log('  outfits-decoded.json:', Object.keys(outfits.defaultOutfits).length, 'outfits,', Object.keys(outfits.defaultAuras).length, 'auras,', Object.keys(outfits.bySect).length, 'sect variants');
