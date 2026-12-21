/**
 * Feature Slicer for VLKT war3map.deob.j
 *
 * Cuts the 147k-line war3map.deob.j into clean, focused per-feature .j files:
 *  - data/raw/sandbox-dump/slices/sects/<SECT>.j        (all 20 sects)
 *  - data/raw/sandbox-dump/slices/bosses/boss-skills.j  (boss AI & skills)
 *  - data/raw/sandbox-dump/slices/systems/damage-engine.j
 *  - data/raw/sandbox-dump/slices/systems/character-stats.j
 *  - data/raw/sandbox-dump/slices/systems/equipment-and-items.j
 *  - data/raw/sandbox-dump/slices/index.json
 */
import fs from 'fs';
import path from 'path';

const DEOB_FILE = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.deob.j';
const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const OUT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/sandbox-dump/slices';

const lines = fs.readFileSync(DEOB_FILE, 'utf8').split(/\r?\n/);
const sectSkills = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'real-sect-skills.json'), 'utf8'));
const bossSkillData = JSON.parse(fs.readFileSync(path.join(RAW_DIR, 'boss-skill-functions.json'), 'utf8'));

// 1. Parse all functions in war3map.deob.j
const funcs = new Map(); // name -> { name, startLine, endLine, text, calls: Set, rawcodes: Set }
let cur = null;
for (let i = 0; i < lines.length; i++) {
  const line = lines[i];
  const t = line.trim();
  if (!cur) {
    const m = t.match(/^(?:constant\s+)?function\s+(\w+)\s+takes\s+/);
    if (m) {
      cur = { name: m[1], startLine: i + 1, endLine: i + 1, body: [line], calls: new Set(), rawcodes: new Set() };
    }
    continue;
  }
  cur.body.push(line);
  if (t === 'endfunction') {
    cur.endLine = i + 1;
    funcs.set(cur.name, cur);
    cur = null;
    continue;
  }
  // Collect calls & `function foo` callbacks
  for (const cm of line.matchAll(/\b([A-Za-z_]\w*)\s*\(/g)) {
    const fn = cm[1];
    if (!['if','elseif','while','set','call','return','not','and','or'].includes(fn)) cur.calls.add(fn);
  }
  for (const fm of line.matchAll(/\bfunction\s+([A-Za-z_]\w*)\b/g)) {
    cur.calls.add(fm[1]);
  }
  for (const rm of line.matchAll(/'(\w{4})'/g)) {
    cur.rawcodes.add(rm[1]);
  }
}

// 2. Compute in-degree so we don't pull generic utility functions (called >35 times) into feature slices
const inDegree = new Map();
for (const f of funcs.values()) {
  for (const c of f.calls) {
    if (funcs.has(c)) inDegree.set(c, (inDegree.get(c) || 0) + 1);
  }
}
const isUtility = (fnName) => (inDegree.get(fnName) || 0) > 35;

// Build reverse rawcode -> functions index
const rawcodeToFuncs = new Map();
for (const f of funcs.values()) {
  for (const rc of f.rawcodes) {
    if (!rawcodeToFuncs.has(rc)) rawcodeToFuncs.set(rc, new Set());
    rawcodeToFuncs.get(rc).add(f.name);
  }
}

function expandClosure(seedNames, maxDepth = 2) {
  const visited = new Set();
  const queue = [];
  for (const n of seedNames) {
    if (funcs.has(n) && !visited.has(n)) {
      visited.add(n);
      queue.push({ name: n, depth: 0 });
    }
  }
  while (queue.length > 0) {
    const { name, depth } = queue.shift();
    if (depth >= maxDepth) continue;
    const f = funcs.get(name);
    if (!f) continue;
    for (const c of f.calls) {
      if (funcs.has(c) && !visited.has(c) && !isUtility(c)) {
        visited.add(c);
        queue.push({ name: c, depth: depth + 1 });
      }
    }
  }
  return [...visited].sort((a, b) => funcs.get(a).startLine - funcs.get(b).startLine);
}

function writeSlice(relPath, headerLines, fnNames) {
  const fullPath = path.join(OUT_DIR, relPath);
  fs.mkdirSync(path.dirname(fullPath), { recursive: true });
  const parts = [
    ...headerLines.map(h => `// ${h}`),
    `// Functions included: ${fnNames.length}`,
    '',
  ];
  let totalLines = 0;
  for (const name of fnNames) {
    const f = funcs.get(name);
    if (!f) continue;
    parts.push(`// --- ${name} (war3map.deob.j L${f.startLine}-L${f.endLine}) ---`);
    parts.push(f.body.join('\n'));
    parts.push('');
    totalLines += f.body.length;
  }
  fs.writeFileSync(fullPath, parts.join('\n'), 'utf8');
  return { file: relPath, functions: fnNames.length, lines: totalLines };
}

const manifest = { sects: {}, bosses: {}, systems: {} };

// 3. Slice all 20 sects
for (const [sectCode, skills] of Object.entries(sectSkills)) {
  const seeds = new Set();
  const skillSummary = [];
  for (const sk of skills) {
    const matched = rawcodeToFuncs.get(sk.id);
    skillSummary.push(`${sk.id} (${sk.name}) -> ${matched ? matched.size : 0} funcs`);
    if (matched) {
      for (const fn of matched) {
        // Skip huge global init tables like main/eTepv/wz3pg
        if (fn === 'main' || funcs.get(fn).body.length > 450) continue;
        seeds.add(fn);
      }
    }
  }
  const closure = expandClosure(seeds, 2);
  manifest.sects[sectCode] = writeSlice(
    `sects/${sectCode}.j`,
    [
      `SECT SLICE: ${sectCode} (${skills.length} skills)`,
      ...skillSummary.slice(0, 20)
    ],
    closure
  );
}

// 4. Slice Boss skills & AI
const bossSeeds = new Set();
if (Array.isArray(bossSkillData.list)) {
  for (const item of bossSkillData.list) {
    const fn = typeof item === 'string' ? item : (item.func || item.name || item.fn);
    if (fn && funcs.has(fn)) bossSeeds.add(fn);
  }
}
if (bossSkillData.functions && typeof bossSkillData.functions === 'object') {
  for (const fn of Object.keys(bossSkillData.functions)) {
    if (funcs.has(fn)) bossSeeds.add(fn);
  }
}
// Add boss scaling/leash functions
for (const extra of ['z8T', 'z84', 'zAG']) {
  if (funcs.has(extra)) bossSeeds.add(extra);
}
const bossClosure = expandClosure(bossSeeds, 2);
manifest.bosses['boss-skills-and-ai'] = writeSlice(
  'bosses/boss-skills-and-ai.j',
  [`BOSS SKILLS & AI SLICE (${bossSeeds.size} seed functions)`],
  bossClosure
);

// 5. Slice Core Systems
const damageSeeds = ['zqV','zqz','zqL','zqH','zq2','zqi','zqg','zql','zqF','zqc','zqE','zqd','zqm','zqB','bIfx8','hRrq'];
manifest.systems['damage-engine'] = writeSlice(
  'systems/damage-engine.j',
  ['CORE SYSTEM: Damage Engine (EVENT_PLAYER_UNIT_DAMAGED -> bIfx8)'],
  damageSeeds.filter(n => funcs.has(n))
);

const statFuncs = [...funcs.values()]
  .filter(f => (f.startLine >= 40460 && f.endLine <= 40980) || f.name === 'zop' || f.name === 'zbV')
  .map(f => f.name);
manifest.systems['character-stats'] = writeSlice(
  'systems/character-stats.j',
  ['CORE SYSTEM: Character 4-Stat Scaling (STR/AGI/INT/BH), Boss Scaling & Stats Panel'],
  statFuncs
);

const itemSeeds = ['zoJ', 'zzK'];
for (const f of funcs.values()) {
  if (f.body.length <= 300 && f.body.some(l => /\bLoadInteger\(dm,|\bSaveInteger\(dm,/.test(l))) {
    itemSeeds.push(f.name);
  }
}
manifest.systems['equipment-and-items'] = writeSlice(
  'systems/equipment-and-items.j',
  ['CORE SYSTEM: Equipment Stats, Gems, Crafting & Item Handlers (dm hashtable)'],
  [...new Set(itemSeeds)].sort((a, b) => funcs.get(a).startLine - funcs.get(b).startLine)
);

fs.writeFileSync(path.join(OUT_DIR, 'index.json'), JSON.stringify(manifest, null, 2), 'utf8');

console.log('=== FEATURE SLICING COMPLETE ===');
console.log('Sects:', Object.keys(manifest.sects).length);
for (const [k, v] of Object.entries(manifest.sects)) {
  console.log(`  ${k.padEnd(8)} -> ${String(v.functions).padStart(3)} funcs, ${String(v.lines).padStart(5)} lines`);
}
console.log('Bosses:', manifest.bosses);
console.log('Systems:', manifest.systems);
