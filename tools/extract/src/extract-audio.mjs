import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';

const ROOT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '';
const JASS_PATH = path.join(ROOT, 'data/raw/war3map.readable.j');
const OUT_ROOT = path.join(ROOT, 'data/raw/audio');
const OUT_SKILLS = path.join(OUT_ROOT, 'skills');
const OUT_MUSIC = path.join(OUT_ROOT, 'music');
const OUT_UI = path.join(OUT_ROOT, 'ui');
const OUT_COMBAT = path.join(OUT_ROOT, 'combat');

for (const dir of [OUT_ROOT, OUT_SKILLS, OUT_MUSIC, OUT_UI, OUT_COMBAT]) {
  fs.mkdirSync(dir, { recursive: true });
}

const jass = fs.readFileSync(JASS_PATH, 'utf8');

// 1. Collect all custom MP3 sound paths from war3map.readable.j
const skillSounds = new Map(); // lower basename -> { mp3Path, isChannel2D }
const re2D = /CreateSound\("([^"]+\.mp3)",\s*false,\s*false,\s*false/gi;
const channel2DSet = new Set();
let m;
while ((m = re2D.exec(jass)) !== null) {
  channel2DSet.add(m[1].replace(/\\\\/g, '\\').toLowerCase());
}

const reAll = /"([^"]+\.mp3)"/gi;
while ((m = reAll.exec(jass)) !== null) {
  const mp3Path = m[1].replace(/\\\\/g, '\\');
  if (mp3Path.toLowerCase().includes('vlktmusic')) continue;
  const base = path.win32.basename(mp3Path).toLowerCase();
  if (!skillSounds.has(base)) {
    skillSounds.set(base, {
      mp3Path,
      fileName: base,
      isChannel2D: channel2DSet.has(mp3Path.toLowerCase())
    });
  }
}

// 2. WC3 built-in UI & Combat sounds from CASC (matching WC3 defaults used by the map)
const wc3UiSounds = [
  { key: 'error', src: 'Sound\\Interface\\Error.wav', out: 'error.wav' },
  { key: 'click', src: 'Sound\\Interface\\MouseClick1.wav', out: 'click.wav' },
  { key: 'button', src: 'Sound\\Interface\\BigButtonClick.wav', out: 'button.wav' },
  { key: 'pickup', src: 'Sound\\Interface\\PickUpItem.wav', out: 'pickup.wav' },
  { key: 'item_received', src: 'Sound\\Interface\\ItemReceived.wav', out: 'item_received.wav' },
  { key: 'gold', src: 'Sound\\Interface\\ReceiveGold.wav', out: 'gold.wav' },
  { key: 'quest_complete', src: 'Sound\\Interface\\QuestCompleted.wav', out: 'quest_complete.wav' },
  { key: 'quest_new', src: 'Sound\\Interface\\QuestNew.wav', out: 'quest_new.wav' },
  { key: 'levelup', src: 'Sound\\Interface\\GoodJob.wav', out: 'levelup.wav' },
  { key: 'hint', src: 'Sound\\Interface\\Hint.wav', out: 'hint.wav' }
];

const wc3CombatSounds = [
  { key: 'metal_slice_1', src: 'Sound\\Units\\Combat\\MetalHeavySliceFlesh1.wav', out: 'metal_slice_1.wav' },
  { key: 'metal_slice_2', src: 'Sound\\Units\\Combat\\MetalHeavySliceFlesh2.wav', out: 'metal_slice_2.wav' },
  { key: 'metal_slice_3', src: 'Sound\\Units\\Combat\\MetalHeavySliceFlesh3.wav', out: 'metal_slice_3.wav' },
  { key: 'metal_med_1', src: 'Sound\\Units\\Combat\\MetalMediumSliceFlesh1.wav', out: 'metal_med_1.wav' },
  { key: 'metal_med_2', src: 'Sound\\Units\\Combat\\MetalMediumSliceFlesh2.wav', out: 'metal_med_2.wav' },
  { key: 'metal_bash_1', src: 'Sound\\Units\\Combat\\MetalHeavyBashFlesh1.wav', out: 'metal_bash_1.wav' },
  { key: 'wood_bash_1', src: 'Sound\\Units\\Combat\\WoodHeavyBashFlesh1.wav', out: 'wood_bash_1.wav' },
  { key: 'wood_bash_2', src: 'Sound\\Units\\Combat\\WoodHeavyBashFlesh2.wav', out: 'wood_bash_2.wav' },
  { key: 'rock_bash_1', src: 'Sound\\Units\\Combat\\RockHeavyBashFlesh1.wav', out: 'rock_bash_1.wav' }
];

const ar = new AssetResolver();
await ar.open();

const manifest = {
  generatedAt: new Date().toISOString(),
  music: null,
  skills: [],
  ui: {},
  combat: {}
};

// Extract BGM: VLKT_Data\VLKTMusic.mp3
const bgmRes = ar.read('VLKT_Data\\VLKTMusic.mp3', { trackMissing: false });
if (bgmRes) {
  const dest = path.join(OUT_MUSIC, 'VLKTMusic.mp3');
  fs.writeFileSync(dest, bgmRes.buffer);
  manifest.music = { file: 'music/VLKTMusic.mp3', source: bgmRes.source, bytes: bgmRes.buffer.length };
  console.log(`[BGM] Extracted VLKTMusic.mp3 (${bgmRes.buffer.length} bytes) from ${bgmRes.source}`);
} else {
  console.error('[BGM] MISSING VLKT_Data\\VLKTMusic.mp3');
}

// Extract all 115 skill MP3s
let okSkills = 0, missSkills = 0;
for (const info of [...skillSounds.values()].sort((a, b) => a.fileName.localeCompare(b.fileName))) {
  const res = ar.read(info.mp3Path, { trackMissing: false });
  if (res) {
    const dest = path.join(OUT_SKILLS, info.fileName);
    fs.writeFileSync(dest, res.buffer);
    manifest.skills.push({
      file: `skills/${info.fileName}`,
      originalPath: info.mp3Path,
      isChannel2D: info.isChannel2D,
      source: res.source,
      bytes: res.buffer.length
    });
    okSkills++;
  } else {
    console.warn(`[SKILL] MISSING ${info.mp3Path}`);
    missSkills++;
  }
}
console.log(`[SKILLS] Extracted ${okSkills}/${skillSounds.size} (missing: ${missSkills})`);

// Extract UI WAVs
let okUi = 0;
for (const u of wc3UiSounds) {
  const res = ar.read(u.src, { trackMissing: false });
  if (res) {
    fs.writeFileSync(path.join(OUT_UI, u.out), res.buffer);
    manifest.ui[u.key] = { file: `ui/${u.out}`, source: res.source, bytes: res.buffer.length };
    okUi++;
  } else {
    console.warn(`[UI] MISSING ${u.src}`);
  }
}
console.log(`[UI] Extracted ${okUi}/${wc3UiSounds.length}`);

// Extract Combat WAVs
let okCombat = 0;
for (const c of wc3CombatSounds) {
  const res = ar.read(c.src, { trackMissing: false });
  if (res) {
    fs.writeFileSync(path.join(OUT_COMBAT, c.out), res.buffer);
    manifest.combat[c.key] = { file: `combat/${c.out}`, source: res.source, bytes: res.buffer.length };
    okCombat++;
  } else {
    console.warn(`[COMBAT] MISSING ${c.src}`);
  }
}
console.log(`[COMBAT] Extracted ${okCombat}/${wc3CombatSounds.length}`);

fs.writeFileSync(path.join(OUT_ROOT, 'audio-manifest.json'), JSON.stringify(manifest, null, 2));
console.log('Wrote data/raw/audio/audio-manifest.json');

ar.close();
