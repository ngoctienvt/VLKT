import fs from 'fs';
import path from 'path';

const RAW = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const CONTENT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content';
const realSkills = JSON.parse(fs.readFileSync(path.join(RAW, 'real-sect-skills.json'), 'utf8'));
const realVfx = JSON.parse(fs.readFileSync(path.join(RAW, 'real-vfx-models.json'), 'utf8'));
const skills = JSON.parse(fs.readFileSync(path.join(CONTENT, 'skills.json'), 'utf8'));
const sects = JSON.parse(fs.readFileSync(path.join(CONTENT, 'sects.json'), 'utf8'));

const SECT_TO_PREFIX = {
  thieu_lam: ['TLTG', 'TLVT', 'TLTT'],
  duong_gia: ['DGT', 'DGC'],
  nga_my: ['NMK', 'NMD'],
  vo_dang: ['VDK', 'VDB'],
  duong_mon: ['DMAK'],
  cai_bang: ['CBQ', 'CBB'],
  ngu_doc: ['NDTH', 'NDCS'],
  con_lon: ['CLTS'],
  thuy_yen: ['TYVT', 'TYLN'],
  minh_giao: ['MGTC', 'MGTB']
};

const HOTKEYS_10 = ['Q', 'W', 'E', 'R', 'D', 'F', 'Z', 'X', 'C', 'T'];
const newSkills = [];
let vfxIdx = 0;

for (const sect of sects) {
  const prefixes = SECT_TO_PREFIX[sect.id] || ['TLTG'];
  const existing = skills.filter(s => s.sectId === sect.id);
  const iconPool = [];
  for (const p of prefixes) {
    for (const item of (realSkills[p] || [])) {
      if (!iconPool.some(x => x.icon === item.icon)) iconPool.push(item);
    }
  }
  const sectSkillIds = [];
  for (let i = 0; i < 10; i++) {
    const base = existing[i % existing.length];
    const real = iconPool[i % Math.max(1, iconPool.length)];
    const isTp = i === 9;
    const hk = HOTKEYS_10[i];
    const sid = i < 4 ? base.id : (isTp ? existing[4].id : `${sect.id}_${hk.toLowerCase()}`);
    const cleanRealName = real?.name ? real.name.replace(/^[A-Z]{2,5}\d*_/i, '').replace(/_/g, ' ').trim() : null;
    const name = (i < 4 || isTp) ? (isTp ? existing[4].name : base.name) : (cleanRealName || `${sect.name} Tuyệt Kỹ ${i + 1}`);
    const vfx = realVfx.length > 0 ? realVfx[vfxIdx++ % realVfx.length].glb : '';

    sectSkillIds.push(sid);
    newSkills.push({
      ...base,
      id: sid,
      name,
      hotkey: hk,
      isTranPhai: isTp,
      branchIndex: isTp ? 3 : Math.floor(i / 3),
      prereqSkillId: (i % 3 !== 0 && !isTp) ? sectSkillIds[i - 1] : null,
      prereqLevel: 3,
      cooldown: isTp ? 180 : Math.max(2.5, base.cooldown),
      iconPath: real?.icon || '',
      vfxModelPath: vfx
    });
  }
  for (const b of sect.branches) b.skillIds = sectSkillIds;
}

fs.writeFileSync(path.join(CONTENT, 'skills.json'), JSON.stringify(newSkills, null, 2), 'utf8');
fs.writeFileSync(path.join(CONTENT, 'sects.json'), JSON.stringify(sects, null, 2), 'utf8');
console.log('Updated skills.json:', newSkills.length, 'skills (10 per sect) with real VLKT icons & VFX GLBs!');
console.log('Thieu Lam:', newSkills.filter(s => s.sectId === 'thieu_lam').map(s => ({ hk: s.hotkey, name: s.name, br: s.branchIndex, icon: s.iconPath, vfx: s.vfxModelPath })));
