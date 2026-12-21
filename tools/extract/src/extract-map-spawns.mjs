/**
 * Extracts 100% map-accurate spawns, NPCs, Bosses, and Combat Stats from
 * data/raw/war3map.readable.j + data/raw/unit-types.json.
 *
 * Outputs:
 *   - data/raw/world-spawns.json  (npcs: 208, worldCreeps: 1138, worldBosses: 54)
 *   - data/raw/mob-catalog.json   (full stat & model catalog keyed by WC3 4cc unitId)
 *   - data/raw/spawns.json        (updated with accurate owner: neutral_passive vs neutral_hostile)
 */
import fs from 'fs';
import path from 'path';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const jassPath = path.join(RAW_DIR, 'war3map.readable.j');
const unitsPath = path.join(RAW_DIR, 'unit-types.json');

const jass = fs.readFileSync(jassPath, 'utf8');
const units = JSON.parse(fs.readFileSync(unitsPath, 'utf8'));
const lines = jass.split(/\r?\n/);

function parseJassNum(raw) {
  const s = raw.trim();
  if (s.startsWith('$')) return parseInt(s.slice(1), 16);
  if (s.startsWith('0x') || s.startsWith('0X')) return parseInt(s.slice(2), 16);
  return parseFloat(s);
}

function sanitizeGlbRel(modelPath) {
  if (!modelPath || modelPath === '_') return null;
  const clean = modelPath
    .replace(/\\/g, '/')
    .replace(/^\/+/, '')
    .replace(/\.md[lx]$/i, '')
    .replace(/[^a-zA-Z0-9._/\-\[\]\(\) ]/g, '_');
  return `${clean}.glb`;
}

function extractFunctionLines(funcName) {
  const start = lines.findIndex(l => l.startsWith(`function ${funcName} `));
  if (start < 0) return [];
  const out = [];
  for (let i = start + 1; i < lines.length; i++) {
    if (lines[i].startsWith('endfunction')) break;
    out.push(lines[i]);
  }
  return out;
}

// 1. Parse zLS() Boss/Elite stat table from eTepv()
// function zLS takes integer lw,real pU,real py,real DMO,real DMn,real DZU,real Vov,real VoP,real VoM,real VoI,real Vo4,integer ch,real q9
//   Ei = pU * 65               -> Base Damage (Attack)
//   EL = py * $64 * $258       -> Max HP (py * 60000)
//   EH = DMO                   -> Ngoai Phong (Armor)
//   E2 = DMn                   -> Noi Phong
//   cy = ch                    -> Chuyen Sinh (0..12)
const bossStatsByUnitId = {};
for (const l of extractFunctionLines('eTepv')) {
  const m = l.match(/call\s+zLS\s*\(\s*'([a-zA-Z0-9]{4})'(?:\/\*.*?\*\/)?\s*,\s*([^)]+)\)/);
  if (!m) continue;
  const unitId = m[1];
  const args = m[2].split(',').map(parseJassNum);
  if (args.length < 12) continue;
  const [pU, py, dmo, dmn, dzu, vov, vop, vom, voi, vo4, ch, q9] = args;
  bossStatsByUnitId[unitId] = {
    attack: Math.round(pU * 65),
    maxHp: Math.round(py * 100 * 600),
    ngoaiPhong: Math.round(dmo),
    noiPhong: Math.round(dmn),
    chuyenSinh: Math.round(ch || 0),
    rawZls: { pU, py, dmo, dmn, dzu, vov, vop, vom, voi, vo4, ch, q9 }
  };
}

// 2. Parse CreateUnit calls from iroz (neutral_hostile), nY3fg (neutral_passive), nfni (neutral_passive)
function parseCreateUnits(funcName, owner) {
  const results = [];
  for (const l of extractFunctionLines(funcName)) {
    const m = l.match(/CreateUnit\s*\([^,]+,\s*'([a-zA-Z0-9]{4})'(?:\/\*.*?\*\/)?\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*\)/);
    if (!m) continue;
    const [, unitId, xs, ys, fsStr] = m;
    const u = units[unitId] || {};
    results.push({
      unitId,
      name: u.name || unitId,
      model: u.model || null,
      glbRel: sanitizeGlbRel(u.model),
      modelScale: u.modelScale ?? 1.0,
      rgb: u.rgb || [255, 255, 255],
      level: u.level || 1,
      hp: bossStatsByUnitId[unitId]?.maxHp ?? u.hp ?? 240,
      isHero: !!u.isHero,
      owner,
      x: parseFloat(xs),
      y: parseFloat(ys),
      facingDeg: parseFloat(fsStr)
    });
  }
  return results;
}

const irozBosses = parseCreateUnits('iroz', 'neutral_hostile');
const npcsMain = parseCreateUnits('nY3fg', 'neutral_passive');
const npcsExtra = parseCreateUnits('nfni', 'neutral_passive');
const npcs = [...npcsMain, ...npcsExtra];

// 2b. Parse ALL named Rects from CreateRegions() and ALL timed/event World Bosses
// spawned via VbN('unitId', GetRectCenterX(rect), ...) or CreateUnit(cY, 'unitId', GetRectCenterX(rect), ...)
const namedRects = {};
for (const l of extractFunctionLines('CreateRegions')) {
  const m = l.match(/^set\s+([a-zA-Z0-9_]+)\s*=\s*Rect\s*\(\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*\)/);
  if (!m) continue;
  const [, rName, x1, y1, x2, y2] = m;
  namedRects[rName] = {
    cx: (parseFloat(x1) + parseFloat(x2)) / 2,
    cy: (parseFloat(y1) + parseFloat(y2)) / 2
  };
}

// Resolve rect arrays VOB[1..8] (Nguyệt Lượng Thố) & VBE[1..8] (Hạ Vũ Tiên Tử)
const rectArrays = { VOB: [], VBE: [] };
for (const l of lines) {
  const m = l.match(/^set\s+(VOB|VBE)\[(\d+)\]\s*=\s*([a-zA-Z0-9_]+)/);
  if (m && namedRects[m[3]]) {
    rectArrays[m[1]].push(namedRects[m[3]]);
  }
}

const timedWorldBosses = [];
const seenTimedBossKey = new Set();
function addTimedBoss(unitId, cx, cy, sourceTag) {
  const key = `${unitId}_${Math.round(cx)}_${Math.round(cy)}`;
  if (seenTimedBossKey.has(key)) return;
  seenTimedBossKey.add(key);
  const u = units[unitId] || {};
  timedWorldBosses.push({
    unitId,
    name: u.name || unitId,
    model: u.model || null,
    glbRel: sanitizeGlbRel(u.model),
    modelScale: u.modelScale ?? 1.0,
    rgb: u.rgb || [255, 255, 255],
    level: u.level || 1,
    hp: bossStatsByUnitId[unitId]?.maxHp ?? u.hp ?? 60000,
    isHero: !!u.isHero,
    owner: 'neutral_hostile',
    x: cx,
    y: cy,
    facingDeg: 270.0,
    source: sourceTag
  });
}

for (const l of lines) {
  let m = l.match(/call\s+VbN\s*\(\s*'([a-zA-Z0-9]{4})'(?:\/\*.*?\*\/)?\s*,\s*GetRectCenterX\s*\(\s*([a-zA-Z0-9_\[\]]+)\s*\)/);
  if (m) {
    const [, uid, rExpr] = m;
    if (rExpr.startsWith('VOB[')) {
      for (const pt of rectArrays.VOB.slice(0, 1)) addTimedBoss(uid, pt.cx, pt.cy, 'VbN_VOB');
    } else if (namedRects[rExpr]) {
      addTimedBoss(uid, namedRects[rExpr].cx, namedRects[rExpr].cy, 'VbN');
    }
    continue;
  }
  m = l.match(/CreateUnit\s*\([^,]+,\s*'([a-zA-Z0-9]{4})'(?:\/\*.*?\*\/)?\s*,\s*GetRectCenterX\s*\(\s*([a-zA-Z0-9_\[\]]+)\s*\)/);
  if (m) {
    const [, uid, rExpr] = m;
    if (rExpr.startsWith('VBE[')) {
      for (const pt of rectArrays.VBE.slice(0, 1)) addTimedBoss(uid, pt.cx, pt.cy, 'CreateUnit_VBE');
    } else if (namedRects[rExpr]) {
      addTimedBoss(uid, namedRects[rExpr].cx, namedRects[rExpr].cy, 'CreateUnit_Rect');
    }
  }
}

const allWorldBosses = [...irozBosses, ...timedWorldBosses];

// 3. Parse ALL 1,138 open-world creeps from dfvn() -> call zqo('unitId', x, y, facing)
const worldCreeps = [];
for (const l of extractFunctionLines('dfvn')) {
  const m = l.match(/call\s+zqo\s*\(\s*'([a-zA-Z0-9]{4})'(?:\/\*.*?\*\/)?\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*,\s*([-0-9.]+)\s*\)/);
  if (!m) continue;
  const [, unitId, xs, ys, fsStr] = m;
  const u = units[unitId] || {};
  worldCreeps.push({
    unitId,
    name: u.name || unitId,
    model: u.model || null,
    glbRel: sanitizeGlbRel(u.model),
    modelScale: u.modelScale ?? 1.0,
    rgb: u.rgb || [255, 255, 255],
    level: u.level || 1,
    owner: 'neutral_hostile',
    x: parseFloat(xs),
    y: parseFloat(ys),
    facingDeg: parseFloat(fsStr)
  });
}

// 4. Build complete Mob Catalog using exact original map formulas (z85 for creeps, zLS for bosses)
const STATIC_DUMMY_IDS = new Set([
  'n0FN', // Cọc Gỗ
  'n0A2', 'n0A3', 'n0A4', 'n0A5', 'n0A6', // Cơ Quan Mộc Nhân
  'n037', // Tháp Canh
  'n038'  // Kho Lương Thực
]);

const catalogUnitIds = new Set([
  ...worldCreeps.map(c => c.unitId),
  ...allWorldBosses.map(b => b.unitId),
  ...Object.keys(bossStatsByUnitId)
]);
for (const u of Object.values(units)) {
  if (u.model && /Boss_|Creep_/i.test(u.model)) catalogUnitIds.add(u.id);
}

const mobCatalog = {};
for (const unitId of catalogUnitIds) {
  const u = units[unitId];
  if (!u) continue;
  const zls = bossStatsByUnitId[unitId] || null;
  const abilities = u.abilities || [];
  const rawLevel = u.level || 1;

  // Exact z85() level/CS decoding for creeps (war3map.readable.j L40958-40964)
  let chuyenSinh = 0;
  let displayLevel = rawLevel;
  if (zls) {
    chuyenSinh = zls.chuyenSinh;
    displayLevel = rawLevel;
  } else if (rawLevel <= 100) {
    chuyenSinh = 0;
    displayLevel = rawLevel;
  } else {
    chuyenSinh = Math.floor((rawLevel - 100) / 30) + 1;
    displayLevel = Math.max(1, (rawLevel - (100 + (chuyenSinh - 1) * 30)) * 3);
  }

  // Exact z85() armor / internal attack passives (L40967-40977)
  const baseArmor = u.armor ?? 0;
  let ngoaiPhong = zls ? zls.ngoaiPhong : baseArmor;
  let noiPhong = zls ? zls.noiPhong : baseArmor;
  if (!zls) {
    if (abilities.includes('KlrJ')) noiPhong = Math.round(baseArmor * 2);      // CREEP_NOI_PHONG_X2
    else if (abilities.includes('D4ZF')) noiPhong = Math.round(baseArmor / 2); // CREEP_NGOAI_PHONG_X2
  }
  const isInternalAttack = !zls && abilities.includes('Sy1B'); // CREEP_NOI_CONG
  const attack = zls ? zls.attack : Math.max(10, (u.attackBase || 10) + (u.attackDice || 0) * Math.ceil((u.attackSides || 1) / 2));
  const maxHp = zls ? zls.maxHp : Math.max(100, u.hp || 300);
  const isStaticDummy = STATIC_DUMMY_IDS.has(unitId);
  const isBoss = !!zls && !isStaticDummy;

  // Drop table & EXP tier based on mob role (dummy / creep / dungeon boss / world boss), CS and Level
  const TANG_KIEM_BOSS_IDS = new Set(['n05S', 'n05T', 'n05U', 'n05V', 'n05W', 'n05X']);
  let dropTableId = '';
  if (isStaticDummy) {
    dropTableId = '';
  } else if (isBoss) {
    if (TANG_KIEM_BOSS_IDS.has(unitId)) dropTableId = 'drop_tang_kiem';
    else if (chuyenSinh >= 10) dropTableId = 'drop_wb_cs10';
    else if (chuyenSinh >= 5) dropTableId = 'drop_wb_cs5';
    else if (chuyenSinh >= 1) dropTableId = 'drop_wb_cs1';
    else if (displayLevel >= 55) dropTableId = 'drop_wb_lv60';
    else dropTableId = 'drop_wb_lv30';
  } else {
    if (chuyenSinh >= 4) dropTableId = 'drop_train_cs4';
    else if (chuyenSinh >= 1) dropTableId = 'drop_train_cs1';
    else if (displayLevel >= 55) dropTableId = 'drop_train_lv60';
    else if (displayLevel >= 25) dropTableId = 'drop_train_lv30';
    else dropTableId = 'drop_train_lv1';
  }
  const expReward = isStaticDummy
    ? 0
    : isBoss
      ? Math.round((1500 + displayLevel * 120) * (1 + chuyenSinh * 2.5))
      : Math.round((40 + rawLevel * 18) * (1 + chuyenSinh * 1.5));

  mobCatalog[unitId] = {
    unitId,
    name: u.name || unitId,
    model: u.model || null,
    glbRel: sanitizeGlbRel(u.model),
    modelScale: u.modelScale ?? 1.0,
    rgb: u.rgb || [255, 255, 255],
    rawLevel,
    level: displayLevel,
    chuyenSinh,
    isBoss,
    isStaticDummy,
    maxHp,
    attack,
    isInternalAttack,
    ngoaiPhong,
    noiPhong,
    moveSpeed: isStaticDummy ? 0 : Math.max(180, u.moveSpeed || 240),
    attackRange: Math.max(1.8, (u.attackRange || 128) / 64.0),
    attackCooldown: Math.max(0.5, u.attackCooldown || 1.35),
    acquireRange: Math.min(14.0, Math.max(6.0, (u.acquireRange || 600) / 64.0)),
    collisionRadius: Math.max(0.4, (u.collision || 31) / 64.0),
    expReward,
    dropTableId,
    respawnSeconds: isBoss ? 180.0 : isStaticDummy ? 30.0 : 12.0
  };
}

// 5. Write outputs
const worldSpawns = {
  generatedAt: new Date().toISOString(),
  source: 'war3map.readable.j (nY3fg + nfni + iroz + VbN/CreateUnit(Rect) + dfvn/zqo)',
  counts: {
    npcs: npcs.length,
    worldCreeps: worldCreeps.length,
    worldBosses: allWorldBosses.length,
    irozBosses: irozBosses.length,
    timedWorldBosses: timedWorldBosses.length
  },
  npcs,
  worldCreeps,
  worldBosses: allWorldBosses
};

fs.writeFileSync(path.join(RAW_DIR, 'world-spawns.json'), JSON.stringify(worldSpawns, null, 2), 'utf8');
fs.writeFileSync(path.join(RAW_DIR, 'mob-catalog.json'), JSON.stringify(mobCatalog, null, 2), 'utf8');

// Also fix spawns.json so owner is accurate (neutral_passive vs neutral_hostile)
const fixedSpawns = { spawns: [...allWorldBosses, ...npcs] };
fs.writeFileSync(path.join(RAW_DIR, 'spawns.json'), JSON.stringify(fixedSpawns, null, 2), 'utf8');

console.log('=== extract-map-spawns.mjs DONE ===');
console.log('NPCs (nY3fg + nfni):', npcs.length);
console.log('World Creeps (dfvn/zqo):', worldCreeps.length, '| distinct types:', new Set(worldCreeps.map(c => c.unitId)).size);
console.log('World Bosses (iroz + VbN/Rect):', allWorldBosses.length, `(${irozBosses.length} iroz + ${timedWorldBosses.length} timed/event)`);
console.log('zLS Boss stat entries:', Object.keys(bossStatsByUnitId).length);
console.log('Total Mob Catalog entries:', Object.keys(mobCatalog).length);
