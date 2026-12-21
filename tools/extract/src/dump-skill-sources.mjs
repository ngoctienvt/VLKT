/**
 * Xuất data/raw/skill-sources.json: nguồn số liệu gốc cho từng kỹ năng của 19 phái con.
 * Nguồn: war3map.readable.j (roster, tiên quyết, mana/hồi chiêu/giá trị theo cấp, handler cast),
 *        data/raw/abilities.json (object data: mô tả đầy đủ, tầm, vùng).
 * Chạy: node tools/extract/src/dump-skill-sources.mjs [--show PREFIX SLOT]
 */
import fs from 'fs';
import { parseW3o } from '../../script-analysis/w3a.mjs';
import { loadJass, loadConstants } from './jass/jass-functions.mjs';
import { parseSects, parseSkillRq } from './jass/sect-roster-parser.mjs';
import { digestHandler } from './jass/handler-digest.mjs';
import { buildRefCounts, traceHandler, extractFacts, functionsWithString } from './jass/handler-tracer.mjs';

const RAW = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const abilities = JSON.parse(fs.readFileSync(`${RAW}/abilities.json`, 'utf8'));
// Một số ability chỉ nằm trong bảng object nhị phân (C4B3, AisA).
const {objects} = parseW3o(fs.readFileSync(RAW + '/../_spike/map/war3map.w3a'));
for (const [id, {base, mods}] of Object.entries(objects)) {
  if (abilities[id]) continue;
  const f = Object.fromEntries(mods.filter(m => m.level <= 1).map(m => [m.field, m.value]));
  if (!f.aret) continue;
  abilities[id] = { code: base, art: f.aart, hotkey: f.ahky, researchTip: f.aret,
    researchUbertip: f.arut?.replace(/\r\n/g, '\n'), levels: f.alev, levelData: [{cooldown: f.acdn, manaCost: f.amcs,
      range: f.aran, area: f.aare, duration: f.adur, dataA: f.Ncl1}] };
}
const jass = loadJass();
const consts = loadConstants(jass.lines);
const refCounts = buildRefCounts(jass);
const rq = parseSkillRq(abilities);
const sects = parseSects(jass);

const cleanText = s => String(s || '').replace(/^"|"$/g, '').replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '').replace(/\|n/g, '\n').trim();

/** Điền ! @ # $ vào mô tả mẫu theo giá trị znr ở cấp L. */
function fillTemplate(tpl, znr, L) {
  if (!tpl) return '';
  const vals = (znr || []).map(z => z.perLevel?.[L - 1]);
  const map = { '!': vals[0], '@': vals[1], '#': vals[2], '$': vals[3] };
  return tpl.replace(/[!@#$]/g, ch => (map[ch] != null ? String(map[ch]) : ch));
}

/** Hàm tiện ích/boilerplate không cần đọc khi duyệt handler. */
function isBoilerplate(f) {
  return /\$3FFE/.test(f.body) || /^if lr==null then\nreturn/.test(f.body) || f.name === 'zoN'
    || (f.lines.length <= 12 && /TriggerAddCondition/.test(f.body) && /CreateTrigger/.test(f.body));
}

const out = { generatedFrom: 'war3map.readable.j + abilities.json', skillRq: rq, sects: [] };
for (const s of sects) {
  const sectOut = {
    prefix: s.prefix, displayName: s.displayName, b2: s.b2, initFn: s.initFn, levelFn: s.levelFn,
    heroModel: s.heroModel, bonusNotes: s.bonusNotes, zoN: s.zoN, slots: []
  };
  for (const slot of Object.values(s.slots).sort((a, b) => a.slot - b.slot)) {
    const ab = abilities[slot.abilityId] || {};
    const tpl = cleanText(ab.researchUbertip);
    const procNames = [...tpl.matchAll(/^([^\n:]{3,40}):\s*[!@#$]%?\s*phát động/gm)].map(m => m[1].trim());
    const extraRoots = procNames.flatMap(n => functionsWithString(jass, n)).filter(n => n !== s.initFn && n !== s.levelFn);
    const trace = traceHandler(jass, consts, refCounts, slot.abilityId, { extraRoots });
    const fns = trace.fns.filter(n => n !== s.initFn && n !== s.levelFn && !isBoilerplate(jass.functions.get(n) || { body: '', lines: [], name: n }));
    const facts = extractFacts(jass, consts, fns);
    const znr = slot.levelUp?.znr;
    const lvl = ab.levelData?.[0] || {};
    sectOut.slots.push({
      slot: slot.slot,
      abilityId: slot.abilityId,
      abilityName: slot.abilityName,
      name: cleanText(ab.researchTip).replace(/\s*\([A-Z]\)\s*$/, ''),
      hotkey: (cleanText(ab.researchTip).match(/\(([A-Z])\)\s*$/) || [])[1] || (ab.hotkey || ''),
      baseCode: ab.code || '',
      icon: slot.abilityId && ab.art ? ab.art : '',
      rq: rq[slot.slot - 1] || null,
      coef: slot.coef ?? null,
      znr0: slot.znr0 ?? null,
      levelUp: slot.levelUp || null,
      descriptionTemplate: tpl,
      descriptionL1: fillTemplate(tpl, znr, 1),
      descriptionL10: fillTemplate(tpl, znr, 10),
      objectData: { range: lvl.range ?? null, area: lvl.area ?? null, cooldown: lvl.cooldown ?? null, manaCost: lvl.manaCost ?? null, duration: lvl.duration ?? null, levels: ab.levels ?? null, targetDataA: lvl.dataA ?? null },
      procNames,
      digest: digestHandler(jass, fns, slot.slot),
      handler: { constNames: trace.constNames, fns, models: facts.models, sounds: facts.sounds }
    });
  }
  out.sects.push(sectOut);
}

if (process.argv[2] === '--digest') {
  const sect = out.sects.find(x => x.prefix === process.argv[3]);
  for (const k of sect.slots) {
    console.log(`#${k.slot} ${k.name} [${k.hotkey}] mana ${k.levelUp?.mana?.expr ?? '-'} cd ${k.levelUp?.cooldown?.expr ?? k.objectData.cooldown} models ${k.handler.models.filter(m => !/hero_/.test(m)).map(m => m.split('\\').pop()).join(',')}`);
    console.log('   ' + k.descriptionL1.replace(/\n+/g, ' | ').slice(0, 600));
    const dg = Object.entries(k.digest).filter(([, v]) => v.length).map(([a, v]) => `${a}=[${v.join('; ')}]`).join('  ');
    console.log('   DIGEST ' + dg);
  }
} else if (process.argv[2] === '--show') {
  const [, , , prefix, slotN] = process.argv;
  const s = sects.find(x => x.prefix === prefix);
  const slot = out.sects.find(x => x.prefix === prefix).slots.find(x => x.slot === +slotN);
  console.log(JSON.stringify({ ...slot, handler: slot.handler }, null, 1).slice(0, 3500));
  for (const n of slot.handler.fns) {
    const f = jass.functions.get(n);
    if (f) console.log(`--- ${n} (${f.startLine}) takes ${f.params}\n${f.body}`);
  }
} else {
  fs.writeFileSync(`${RAW}/skill-sources.json`, JSON.stringify(out, null, 1), 'utf8');
  const n = out.sects.reduce((a, s) => a + s.slots.length, 0);
  console.log(`skill-sources.json: ${out.sects.length} phái con, ${n} kỹ năng`);
}
