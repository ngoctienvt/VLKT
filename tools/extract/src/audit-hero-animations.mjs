import fs from 'node:fs';
import {parseW3o} from '../../script-analysis/w3a.mjs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {saveDefinition} from './save-definition.mjs';

// Run without --write to audit the generated game against the extracted map.
const root = fileURLToPath(new URL('../../../', import.meta.url));
const read = file => fs.readFileSync(path.join(root, file), 'utf8');
const dir = path.join(root, 'tools/extract/data/skill-overrides');
const {sects} = JSON.parse(read('data/raw/skill-sources.json'));
const game = new Map(JSON.parse(read('game/Content/skills.json')).map(s => [s.id, s]));
const anims = new Map();
let ability;
for (const line of read('data/_spike/map/Units/CampaignAbilityStrings.txt').split(/\r?\n/)) {
  const header = /^\[(....)\]$/.exec(line);
  if (header) ability = header[1];
  const names = /^Animnames=(.+)$/i.exec(line);
  if (ability && names) anims.set(ability, names[1].split(',').map(s => s.trim().toLowerCase()).join(' '));
}
const normalize = name => name.toLowerCase().replace(/[\s-]+/g, ' ').trim();
const {objects} = parseW3o(fs.readFileSync(path.join(root, 'data/_spike/map/war3map.w3a')));
for (const [id, obj] of Object.entries(objects)) {
  const tag = obj.mods.find(m => m.field === 'aani')?.value;
  if (tag) anims.set(id, tag.replaceAll(',', ' ').toLowerCase());
}
const write = process.argv.includes('--write');
let checked = 0, mismatches = 0;
for (const sect of sects) {
  const file = sect.prefix + '.json';
  const previous = fs.readFileSync(path.join(dir, file), 'utf8');
  const def = JSON.parse(previous);
  if (def.prefix !== sect.prefix) throw Error(file);
  const model = sect.heroModel.replace(/\\+/g, '/').replace(/\.mdl$/i, '.glb');
  const bytes = fs.readFileSync(path.join(root, 'data/raw/models', model));
  const clips = JSON.parse(bytes.toString('utf8', 20, 20 + bytes.readUInt32LE(12))).animations.map(a => a.name.trim());
  let changed = false, count = 0;
  const issues = [];
  for (const slot of sect.slots) {
    const data = def.slots[slot.slot];
    if (!data || data.passive || data.unlearnable) continue;
    const id = (def.idPrefix ?? def.sectId) + '_' + String(slot.slot).padStart(2, '0');
    const skill = game.get(id);
    if (!skill || skill.slot !== slot.slot || skill.isPassive) throw Error(id);
    checked++; count++;
    const tag = anims.get(slot.abilityId);
    if (!tag) { issues.push(slot.slot + ':no-Animnames'); continue; }
    const exact = clips.find(c => normalize(c) === tag);
    const variant = clips.find(c => normalize(c) === tag + ' 1');
    const family = clips.filter(c => normalize(c).startsWith(tag + ' '));
    const clip = exact ?? variant ?? (family.length === 1 ? family[0] : null);
    if (!clip) { issues.push(slot.slot + ':no-clip(' + tag + ')'); continue; }
    if (data.cast?.anim !== clip) {
      if (!data.cast) throw Error('missing cast ' + id);
      data.cast.anim = clip;
      changed = true;
    }
    if (skill.cast?.anim !== clip) { mismatches++; issues.push(slot.slot + ':expected-' + clip); }
  }
  if (changed && write) saveDefinition(dir, file, 'prefix', sect.prefix, def, previous);
  console.log(sect.prefix, count, issues.join(' '));
}
console.log({checked, mismatches});
if (mismatches && !write) process.exitCode = 1;
