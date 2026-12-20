/** Create source-faithful inventories and extracted system tables from deobfuscated JASS. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const SRC = path.join(ROOT, 'data/_spike/war3map.deob.j');
const OUT = path.join(ROOT, 'data/raw/sandbox-dump');
const src = fs.readFileSync(SRC, 'utf8');
const lines = src.split(/\r?\n/);
const functions = [];
const globalDeclarations = [];
let cur = null;
let inGlobals = false;
for (let i = 0; i < lines.length; i++) {
  if (lines[i].trim() === 'globals') inGlobals = true;
  else if (lines[i].trim() === 'endglobals') inGlobals = false;
  else if (inGlobals) {
    const global = lines[i].trim().match(/^(?:constant\s+)?([A-Za-z_]\w*)\s+(array\s+)?([A-Za-z_]\w*)(?:\s*=\s*(.*))?$/);
    if (global) globalDeclarations.push({ name: global[3], type: global[1], isArray: Boolean(global[2]), initializer: global[4] ?? null, source: lines[i], line: i + 1 });
  }
  const m = lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
  if (m) cur = { name: m[1], params: m[2], returns: m[3], startLine: i + 1, source: [] };
  if (!cur) continue;
  cur.source.push(lines[i]);
  if (lines[i].trim() === 'endfunction') {
    cur.endLine = i + 1;
    cur.calls = [...new Set([...cur.source.join('\n').matchAll(/\b([A-Za-z_]\w*)\s*\(/g)].map(x => x[1]))];
    cur.sourceText = cur.source.join('\n');
    functions.push(cur); cur = null;
  }
}
const byName = new Map(functions.map(f => [f.name, f]));

// Full cross-reference index makes unclassified systems discoverable without
// copying all source bodies into another file. The deobfuscated JASS remains canonical.
const globalNames = globalDeclarations.map(x => x.name).sort((a,b) => b.length-a.length);
const globalNameSet = new Set(globalNames);
const functionIndex = functions.map(f => {
  const localNames = new Set([...f.sourceText.matchAll(/^local\s+\w+\s+(?:array\s+)?(\w+)/gm)].map(x => x[1]));
  const globalRefs = new Set();
  const globalWrites = new Set();
  for (const line of f.sourceText.split(/\r?\n/)) {
    for (const name of line.match(/[A-Za-z_]\w*/g) ?? []) if (globalNameSet.has(name) && !localNames.has(name)) globalRefs.add(name);
    const write = line.match(/^\s*set\s+(\w+)(?:\s*\[[^\]]+\])?\s*=/);
    if (write && globalNameSet.has(write[1]) && !localNames.has(write[1])) globalWrites.add(write[1]);
  }
  const stringLiterals = [...f.sourceText.matchAll(/"((?:\\.|[^"\\])*)"/g)].map(x => x[1]);
  return {
    name: f.name, params: f.params, returns: f.returns,
    startLine: f.startLine, endLine: f.endLine,
    calls: f.calls, callsToJassFunctions: f.calls.filter(name => byName.has(name)),
    globalsReferenced: [...globalRefs].sort(), globalsWritten: [...globalWrites].sort(),
    stringLiterals
  };
});
fs.writeFileSync(path.join(OUT, 'jass-function-index.json'), JSON.stringify({
  source: 'data/_spike/war3map.deob.j', method: 'all function declarations; source line references; call/global/literal cross-reference',
  functionCount: functionIndex.length, globalDeclarations, functions: functionIndex
}, null, 2) + '\n');

// System targets are explicit so the report remains useful even when a table is computed indirectly.
const targets = {
  quests: ['zof'], sets: ['zo4'], outfits: ['zou'], kinh_mach: ['VNH'],
  npc_shop_services: [], mobs_and_bosses: ['cU'], item_catalog: ['dm'], corpse_summons: ['cX']
};
function closure(names) {
  const found = new Set(), queue = [...names];
  while (queue.length) {
    const name = queue.pop();
    if (found.has(name) || !byName.has(name)) continue;
    found.add(name);
    for (const call of byName.get(name).calls) if (byName.has(call)) queue.push(call);
  }
  return [...found].map(n => byName.get(n));
}
const groups = {};
for (const [system, names] of Object.entries(targets)) {
  const fsys = names.length ? closure(names) : functions.filter(f => /shop|NPC|nhiem|nhiệm|kinh mach|khảm|cường hóa/i.test(f.sourceText));
  groups[system] = fsys.map(f => ({ name: f.name, params: f.params, returns: f.returns, startLine: f.startLine, endLine: f.endLine, calls: f.calls }));
}
fs.writeFileSync(path.join(OUT, 'jass-system-functions.json'), JSON.stringify({ source: 'data/_spike/war3map.deob.j', functionCount: functions.length, systems: groups }, null, 2) + '\n');

// Preserve exact function bodies for systems whose values depend on runtime arguments or trigger state.
const sourceSystems = {};
for (const [system, names] of Object.entries(targets)) {
  const fsys = names.length ? closure(names) : functions.filter(f => groups[system].some(x => x.name === f.name));
  sourceSystems[system] = fsys.map(f => ({ name: f.name, startLine: f.startLine, endLine: f.endLine, source: f.sourceText }));
}
fs.writeFileSync(path.join(OUT, 'jass-system-source.json'), JSON.stringify({ source: 'data/_spike/war3map.deob.j', systems: sourceSystems }, null, 2) + '\n');

// Exact literal SaveStr entries in zof, retaining sparse quest keys and cleaned display text.
const zof = byName.get('zof');
const quests = [];
for (const m of zof.sourceText.matchAll(/SaveStr\(la,z7w\(EY,lw\),(\d+),(.+)\)/g)) {
  const id = Number(m[1]);
  const parts = [...m[2].matchAll(/"((?:\\.|[^"\\])*)"/g)].map(x => x[1]);
  const description = parts.join('').replace(/\\n/g, ' ').replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '').trim();
  quests.push({ questId: id, description, sourceFunction: 'zof', sourceLine: zof.startLine });
}
quests.sort((a, b) => a.questId - b.questId);
fs.writeFileSync(path.join(OUT, 'quests-jass-literals.json'), JSON.stringify(quests, null, 2) + '\n');

console.log(JSON.stringify({ functions: functions.length, questLiterals: quests.length, systems: Object.fromEntries(Object.entries(groups).map(([k,v]) => [k,v.length])) }, null, 2));
