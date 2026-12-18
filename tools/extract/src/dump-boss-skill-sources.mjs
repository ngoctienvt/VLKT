/** Dump source bodies for every boss skill function referenced by the JASS dispatch inventory. */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadJass } from './jass/jass-functions.mjs';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const RAW = path.join(ROOT, 'data/raw');
const OUT = path.join(RAW, 'sandbox-dump');
const inventory = JSON.parse(fs.readFileSync(path.join(RAW, 'boss-skill-functions.json'), 'utf8'));
const jass = loadJass(path.join(RAW, 'war3map.readable.j'));
const missing = [];
const functions = inventory.list.map(row => {
  const fn = jass.functions.get(row.fn);
  if (!fn) { missing.push(row.fn); return { ...row, source: null }; }
  return { ...row, endLine: fn.endLine, source: `function ${fn.name} takes ${fn.params} returns ${fn.ret}\n${fn.body}\nendfunction` };
});
const coveredUnits = new Set(functions.flatMap(fn => fn.uses.map(use => use.unitId)));
const result = {
  source: 'data/raw/war3map.readable.j',
  dispatchers: ['z0X', 'z0K', 'z0C', 'tUknf'],
  inventoryCounts: { functions: inventory.functions, units: inventory.units, sharedWithSectSkills: inventory.sharedWithSectSkills },
  dumpCounts: { functions: functions.length, functionsWithSource: functions.filter(fn => fn.source !== null).length, units: coveredUnits.size },
  missingFunctions: missing,
  functions,
};
fs.mkdirSync(OUT, { recursive: true });
fs.writeFileSync(path.join(OUT, 'boss-skill-functions-source.json'), JSON.stringify(result, null, 2) + '\n', 'utf8');
const catalog = JSON.parse(fs.readFileSync(path.join(RAW, 'mob-catalog.json'), 'utf8'));
const assignments = functions.flatMap(fn => fn.uses.map(use => ({
  ...use,
  fn: fn.fn,
  unitName: catalog[use.unitId]?.name ?? use.name,
  dispatcherFunction: ({ instant: 'z0X', line: 'z0K', point: 'z0C', attack: 'tUknf' })[use.slot] ?? '',
  functionParams: fn.params,
  functionSourceLine: fn.startLine,
  sectSkill: fn.sectSkill,
})));
assignments.sort((a, b) => a.unitId.localeCompare(b.unitId) || a.slot.localeCompare(b.slot) || a.fn.localeCompare(b.fn));
const assignmentUnits = [...new Set(assignments.map(row => row.unitId))];
fs.writeFileSync(path.join(OUT, 'boss-skill-assignments.json'), JSON.stringify({
  source: 'data/raw/boss-skill-functions.json; dispatchers z0X/z0K/z0C/tUknf',
  count: assignments.length,
  unitCount: assignmentUnits.length,
  unitsWithoutAssignment: Object.keys(catalog).filter(id => !assignmentUnits.includes(id)),
  assignments,
}, null, 2) + '\n', 'utf8');
console.log(JSON.stringify(result.dumpCounts));
if (missing.length) process.exitCode = 1;
