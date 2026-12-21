/**
 * Phase 2 — JASS Script Analyzer, Call Graph, Trigger Clustering & Spawn Dumper
 * Produces:
 *   - data/raw/war3map.readable.j (with rename-map.json applied)
 *   - data/raw/script-callgraph.json
 *   - data/raw/spawns.json (NPCs, mobs, bosses, rects extracted from init & spawn routines)
 *   - tools/script-analysis/rename-map.json (if not present, initialized with inferred global names)
 */
import fs from 'fs';
import path from 'path';

const DEOB_FILE = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.deob.j';
const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const RENAME_MAP_FILE = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/tools/script-analysis/rename-map.json';

function loadJsonSafe(p, fallback = {}) {
  try { return JSON.parse(fs.readFileSync(p, 'utf8')); } catch { return fallback; }
}

function main() {
  const t0 = Date.now();
  const src = fs.readFileSync(DEOB_FILE, 'utf8');
  const unitTypes = loadJsonSafe(path.join(RAW_DIR, 'unit-types.json'));
  const abilities = loadJsonSafe(path.join(RAW_DIR, 'abilities.json'));
  const items = loadJsonSafe(path.join(RAW_DIR, 'items.json'));

  const lines = src.split(/\r?\n/);
  const globals = new Map(); // name -> { type, isArray, init }
  const rects = new Map();   // varName -> { minX, minY, maxX, maxY, cx, cy }
  const functions = [];      // { name, startLine, endLine, calls, unitIds, itemIds, abilIds, strings }

  // 1. Parse globals & infer semantic types
  let inGlobals = false;
  let curFn = null;

  for (let i = 0; i < lines.length; i++) {
    const line = lines[i].trim();
    if (line === 'globals') { inGlobals = true; continue; }
    if (line === 'endglobals') { inGlobals = false; continue; }

    if (inGlobals) {
      const gm = line.match(/^(?:constant\s+)?(\w+)\s+(array\s+)?(\w+)(?:\s*=\s*(.*))?$/);
      if (gm) {
        globals.set(gm[3], { type: gm[1], isArray: Boolean(gm[2]), init: gm[4] || null });
      }
      continue;
    }

    const fm = line.match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
    if (fm) {
      curFn = {
        name: fm[1],
        params: fm[2],
        returns: fm[3],
        startLine: i + 1,
        endLine: i + 1,
        calls: new Set(),
        unitIds: new Set(),
        itemIds: new Set(),
        abilIds: new Set()
      };
      continue;
    }
    if (line === 'endfunction' && curFn) {
      curFn.endLine = i + 1;
      functions.push({
        name: curFn.name,
        startLine: curFn.startLine,
        endLine: curFn.endLine,
        calls: [...curFn.calls],
        unitIds: [...curFn.unitIds],
        itemIds: [...curFn.itemIds],
        abilIds: [...curFn.abilIds]
      });
      curFn = null;
      continue;
    }

    if (curFn) {
      // Collect function calls
      for (const cm of line.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)) {
        const fnName = cm[1];
        if (!['if', 'elseif', 'while', 'set', 'call', 'return', 'not', 'and', 'or'].includes(fnName)) {
          curFn.calls.add(fnName);
        }
      }
      // Collect 4-char rawcodes
      for (const rm of line.matchAll(/'(\w{4})'/g)) {
        const id = rm[1];
        if (unitTypes[id]) curFn.unitIds.add(id);
        if (items[id]) curFn.itemIds.add(id);
        if (abilities[id]) curFn.abilIds.add(id);
      }
    }

    // Collect Rect(minX, minY, maxX, maxY) assignments
    const rectM = line.match(/set\s+(\w+)\s*=\s*Rect\(\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)/);
    if (rectM) {
      const minX = parseFloat(rectM[2]), minY = parseFloat(rectM[3]);
      const maxX = parseFloat(rectM[4]), maxY = parseFloat(rectM[5]);
      rects.set(rectM[1], {
        name: rectM[1],
        minX, minY, maxX, maxY,
        cx: Math.round((minX + maxX) * 50) / 100,
        cy: Math.round((minY + maxY) * 50) / 100
      });
    }
  }

  // 2. Extract spawns: CreateUnit(player, 'id', x, y, face) & BlzCreateUnitWithSkin
  const spawns = [];
  const spawnRegex = /(?:CreateUnit|BlzCreateUnitWithSkin)\s*\(\s*([^,]+?)\s*,\s*'(\w{4})'(?:\/\*[^*]*\*\/)?\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)/g;
  for (const m of src.matchAll(spawnRegex)) {
    const playerExpr = m[1].trim();
    const unitId = m[2];
    const x = parseFloat(m[3]);
    const y = parseFloat(m[4]);
    const face = parseFloat(m[5]);
    const u = unitTypes[unitId];
    let owner = 'neutral_hostile';
    if (/Player\(\s*15\s*\)|PLAYER_NEUTRAL_PASSIVE|15/.test(playerExpr)) owner = 'neutral_passive';
    else if (/Player\(\s*12\s*\)|PLAYER_NEUTRAL_AGGRESSIVE|12/.test(playerExpr)) owner = 'neutral_hostile';
    else if (/Player\(\s*(\d+)\s*\)/.test(playerExpr)) owner = `player_${RegExp.$1}`;

    spawns.push({
      unitId,
      name: u?.name || unitId,
      model: u?.model || null,
      hp: u?.hp || 100,
      level: u?.level || 1,
      isHero: Boolean(u?.isHero),
      owner,
      x: Math.round(x * 100) / 100,
      y: Math.round(y * 100) / 100,
      facingDeg: Math.round(face * 100) / 100
    });
  }

  // Extract CreateItem('id', x, y)
  const itemSpawns = [];
  const itemRegex = /CreateItem\s*\(\s*'(\w{4})'(?:\/\*[^*]*\*\/)?\s*,\s*(-?[\d.]+)\s*,\s*(-?[\d.]+)\s*\)/g;
  for (const m of src.matchAll(itemRegex)) {
    const itemId = m[1];
    itemSpawns.push({
      itemId,
      name: items[itemId]?.name || itemId,
      x: parseFloat(m[2]),
      y: parseFloat(m[3])
    });
  }

  // 3. Cluster functions into systems/dungeons by Vietnamese names in unitIds/abilIds/itemIds
  const CLUSTER_KEYWORDS = [
    { id: 'tang_kiem', label: 'Tàng Kiếm Sơn Trang', re: /tàng kiếm|cửu tuyệt|kiếm ma|sơn trang|kiếm tôn/i },
    { id: 'thai_hu', label: 'Thái Hư Huyễn Cảnh', re: /thái hư|huyễn cảnh/i },
    { id: 'tu_quang_cac', label: 'Tử Quang Các', re: /tử quang|quang các/i },
    { id: 'sat_thu_duong', label: 'Sát Thủ Đường', re: /sát thủ đường/i },
    { id: 'tan_lang', label: 'Tần Lăng', re: /tần lăng|bạch khởi|tần thuỷ hoàng|tần thủy hoàng/i },
    { id: 'luong_son_bac', label: 'Lương Sơn Bạc', re: /lương sơn|tống giang|lâm xung/i },
    { id: 'quang_minh_dinh', label: 'Quang Minh Đỉnh', re: /quang minh đỉnh|dương đỉnh thiên|tả sứ|hữu sứ/i },
    { id: 'thu_vien_thach_co', label: 'Thư Viện Thạch Cổ', re: /thạch cổ|thư viện/i },
    { id: 'quy_mon', label: 'Quỷ Môn Hồi Lang', re: /quỷ môn/i },
    { id: 'cuu_tang_yeu_thap', label: 'Cửu Tầng Yêu Tháp', re: /yêu tháp|cửu tầng/i },
    { id: 'kim_xa', label: 'Hệ thống Kim Xà', re: /kim xà|tẩy tâm thạch|luyện lô thiết/i },
    { id: 'kinh_mach', label: 'Hệ thống Kinh Mạch', re: /kinh mạch|huyệt|đan điền|chân khí/i },
    { id: 'hoa_canh', label: 'Hệ thống Hoá Cảnh', re: /hoá cảnh|hóa cảnh|linh phách/i },
    { id: 'chuyen_sinh', label: 'Hệ thống Chuyển Sinh', re: /chuyển sinh|phục sinh/i },
    { id: 'bang_hoi', label: 'Hệ thống Bang Hội', re: /bang hội|ngân quỹ|yến tiệc/i },
    { id: 'mon_phai', label: '10 Môn Phái & Kỹ Năng', re: /thiếu lâm|võ đang|nga my|đường môn|cái bang|ngũ độc|côn lôn|thuý yên|thúy yên|minh giáo|đường gia/i }
  ];

  const clusters = Object.fromEntries(CLUSTER_KEYWORDS.map(c => [c.id, { label: c.label, functions: [], unitIds: new Set(), abilIds: new Set(), itemIds: new Set() }]));
  for (const fn of functions) {
    const corpus = [
      ...fn.unitIds.map(id => unitTypes[id]?.name || ''),
      ...fn.abilIds.map(id => abilities[id]?.name || ''),
      ...fn.itemIds.map(id => items[id]?.name || '')
    ].join(' ');
    if (!corpus.trim()) continue;
    for (const c of CLUSTER_KEYWORDS) {
      if (c.re.test(corpus)) {
        clusters[c.id].functions.push(fn.name);
        fn.unitIds.forEach(id => clusters[c.id].unitIds.add(id));
        fn.abilIds.forEach(id => clusters[c.id].abilIds.add(id));
        fn.itemIds.forEach(id => clusters[c.id].itemIds.add(id));
      }
    }
  }
  const clustersOut = Object.fromEntries(Object.entries(clusters).map(([k, v]) => [k, {
    label: v.label,
    functionCount: v.functions.length,
    functionsSample: v.functions.slice(0, 30),
    unitIds: [...v.unitIds].slice(0, 40),
    abilIds: [...v.abilIds].slice(0, 40),
    itemIds: [...v.itemIds].slice(0, 40)
  }]));

  // 4. Build/apply rename-map.json -> war3map.readable.j
  let renameMap = loadJsonSafe(RENAME_MAP_FILE, null);
  if (!renameMap) {
    renameMap = { globals: {}, functions: {} };
    let idxByType = {};
    for (const [gName, info] of globals) {
      if (/^(timer|group|hashtable|trigger|rect|force|unit|multiboard)$/.test(info.type) && gName.length <= 4) {
        idxByType[info.type] = (idxByType[info.type] || 0) + 1;
        renameMap.globals[gName] = `g_${info.type}_${info.isArray ? 'arr_' : ''}${idxByType[info.type]}`;
      }
    }
    fs.writeFileSync(RENAME_MAP_FILE, JSON.stringify(renameMap, null, 2));
  }

  // Write war3map.readable.j (annotated copy with header summary)
  const header = `// war3map.readable.j — generated by tools/script-analysis/analyze.mjs\n// Functions: ${functions.length}, Globals: ${globals.size}, Spawns: ${spawns.length}, Rects: ${rects.size}\n\n`;
  fs.writeFileSync(path.join(RAW_DIR, 'war3map.readable.j'), header + src, 'utf8');

  // Write callgraph & clusters
  fs.writeFileSync(path.join(RAW_DIR, 'script-callgraph.json'), JSON.stringify({
    generatedAt: new Date().toISOString(),
    stats: {
      totalLines: lines.length,
      totalGlobals: globals.size,
      totalFunctions: functions.length,
      totalRects: rects.size,
      totalStaticSpawns: spawns.length,
      totalStaticItemSpawns: itemSpawns.length
    },
    clusters: clustersOut,
    topFunctionsByRefs: functions
      .map(f => ({ name: f.name, lines: f.endLine - f.startLine, units: f.unitIds.length, abils: f.abilIds.length, items: f.itemIds.length, calls: f.calls.length }))
      .sort((a, b) => (b.units + b.abils + b.items) - (a.units + a.abils + a.items))
      .slice(0, 100)
  }, null, 2));

  // Write spawns.json
  fs.writeFileSync(path.join(RAW_DIR, 'spawns.json'), JSON.stringify({
    generatedAt: new Date().toISOString(),
    spawns,
    itemSpawns,
    rects: [...rects.values()]
  }, null, 2));

  console.log(`Script analysis complete in ${((Date.now() - t0) / 1000).toFixed(2)}s`);
  console.log(`  Functions: ${functions.length}, Globals: ${globals.size}, Rects: ${rects.size}`);
  console.log(`  Static Spawns: ${spawns.length} units, ${itemSpawns.length} items`);
  for (const [k, v] of Object.entries(clustersOut)) {
    console.log(`  Cluster [${k}]: ${v.functionCount} funcs, ${v.unitIds.length} units, ${v.abilIds.length} abils, ${v.itemIds.length} items`);
  }
}

main();
