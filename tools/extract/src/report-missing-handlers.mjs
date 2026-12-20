import { loadMobSkillFunctions } from './mob-skill-functions-loader.mjs';
import fs from 'node:fs';

const auditPath = new URL('../../../plans/261218-skill-parity/assignment-audit.json', import.meta.url);
const jassPath = new URL('../../../VLKT v2.396_decoded.j', import.meta.url);
const audit = JSON.parse(fs.readFileSync(auditPath, 'utf8'));
const jass = fs.readFileSync(jassPath, 'utf8');
const specs = loadMobSkillFunctions();
const missing = audit.assignments.filter(x => x.issues?.includes('missing'));
const groups = Object.groupBy(missing, x => x.fn);
const handlers = new Map(
  [...jass.matchAll(/^function (\w+) takes[\s\S]*?^endfunction/gm)]
    .map(match => [match[1], match[0]])
);

const report = Object.entries(groups)
  .map(([fn, uses]) => {
    const source = handlers.get(fn) ?? '';
    const slots = [...new Set(uses.map(x => x.id))];
    return {
      fn,
      missingSlots: slots.length,
      slots,
      calls: uses.map(({ id, args, fe }) => ({ id, args, fe })),
      sourceBytes: Buffer.byteLength(source),
      hasDamage: /\b(VrK|VrA)\s*\(/.test(source),
      hasTimer: /\b(?:V5a|Vfw)\s*\(/.test(source),
      hasAreaScan: /\bGroupEnumUnitsInRange\s*\(/.test(source),
      hasVfx: /\b(AddSpecialEffect|BlzSetSpecialEffect)/.test(source),
      status: !source ? 'missing-source' : Object.hasOwn(specs, fn) ? 'review-assignment' : 'needs-spec'
    };
  })
  .sort((a, b) => b.missingSlots - a.missingSlots || a.fn.localeCompare(b.fn));

if (process.argv.includes('--json')) {
  process.stdout.write(`${JSON.stringify(report, null, 2)}\n`);
} else {
  for (const row of report)
    console.log(`${row.fn}\t${row.missingSlots}\t${row.sourceBytes}\t${row.status}\t${row.slots.join(',')}\t${row.calls.length} calls`);
}
