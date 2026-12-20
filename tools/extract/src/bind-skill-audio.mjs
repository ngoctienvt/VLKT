import fs from 'fs';
import path from 'path';

const ROOT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '';
const SKILLS_PATH = path.join(ROOT, 'game/Content/skills.json');
const AUDIO_ROOT = path.join(ROOT, 'data/raw/audio');

// Verified 1-to-1 mappings from war3map.readable.j (V5Z 3D unit-attached & CreateSound 2D stoppable channels)
// Note: In JASS, for 2-phase skills (e.g. vanloi1/vanloi2, tichduongsound1/2, manthiensound1/2, etc.),
// phase 1 plays at cast/launch and phase 2 plays at impact/explosion.
const SKILL_AUDIO_MAP = {
  // === Cái Bang ===
  cai_bang_03: { castSound: 'skills/khuxaconsound.mp3' },
  cai_bang_05: { castSound: 'skills/nethusound.mp3' },
  cai_bang_10: { castSound: 'skills/bavuongsound.mp3' },
  cai_bang_11: { castSound: 'skills/daucaubongsound.mp3' },
  cai_bang_12: { castSound: 'skills/thauthiensound.mp3' },
  cai_bang_13: { castSound: 'skills/dacautran.mp3' },

  // === Côn Lôn ===
  con_lon_03: { castSound: 'skills/thienloiphu.mp3' },
  con_lon_05: { castSound: 'skills/cuongloiphu.mp3' },
  con_lon_11: { castSound: 'skills/vanloi1.mp3', impactSound: 'skills/vanloi2.mp3' },

  // === Dương Gia ===
  duong_gia_03: { castSound: 'skills/phaphongthuongsound.mp3' },
  duong_gia_04: { castSound: 'skills/bonlangthuongsound.mp3' },
  duong_gia_06: { castSound: 'skills/thienhoanhsound1.mp3', impactSound: 'skills/thienhoanhsound2.mp3' },
  duong_gia_08: { castSound: 'skills/chiendinhsound.mp3' },
  duong_gia_09: { castSound: 'skills/daohaisound.mp3' },
  duong_gia_11: { castSound: 'skills/ngumasound.mp3' },
  duong_gia_12: { castSound: 'skills/bichnguyetsound1.mp3', impactSound: 'skills/bichnguyetsound2.mp3' },
  duong_gia_13: { castSound: 'skills/toanlongthuong.mp3' },

  // === Đường Môn ===
  duong_mon_12: { castSound: 'skills/manthiensound1.mp3', impactSound: 'skills/manthiensound2.mp3' },
  duong_mon_13: { castSound: 'skills/haptinhtran.mp3' },

  // === Minh Giáo ===
  minh_giao_04: { castSound: 'skills/kimlohothesound.mp3' },
  minh_giao_05: { castSound: 'skills/thienkiepphansound.mp3' },
  minh_giao_07: { castSound: 'skills/chichphongtuyensound.mp3' },
  minh_giao_09: { castSound: 'skills/cuongdiembonsound.mp3' },
  minh_giao_10: { castSound: 'skills/baosatkinhsound.mp3' },

  // === Ngũ Độc ===
  ngu_doc_07: { castSound: 'skills/vandocsound.mp3' },
  ngu_doc_13: { castSound: 'skills/vothien1.mp3', impactSound: 'skills/vothien2.mp3' },

  // === Nga My ===
  nga_my_02: { castSound: 'skills/ngocnusound.mp3' },
  nga_my_12: { castSound: 'skills/daitudichuongsound.mp3' },
  nga_my_13: { castSound: 'skills/vantuong.mp3' },

  // === Thiếu Lâm ===
  thieu_lam_03: { castSound: 'skills/trammasound.mp3' },
  thieu_lam_08: { castSound: 'skills/phongmacp.mp3' },
  thieu_lam_10: { castSound: 'skills/vothuongcp.mp3' },
  thieu_lam_11: { castSound: 'skills/datmavk.mp3' },

  // === Thúy Yên (7 kỹ năng 2D stoppable channels trong JASS) ===
  thuy_yen_03: { castSound: 'skills/linhmieuvan.mp3', isChannel2D: true },
  thuy_yen_05: { castSound: 'skills/mihoa.mp3', isChannel2D: true },
  thuy_yen_07: { castSound: 'skills/thunguyetphu.mp3', isChannel2D: true },
  thuy_yen_08: { castSound: 'skills/diepoan.mp3', isChannel2D: true },
  thuy_yen_10: { castSound: 'skills/mongxa.mp3', isChannel2D: true },
  thuy_yen_11: { castSound: 'skills/thienhoadiem.mp3', isChannel2D: true },
  thuy_yen_13: { castSound: 'skills/loanphuong.mp3', isChannel2D: true },

  // === Võ Đang ===
  vo_dang_03: { castSound: 'skills/thaithanhsound.mp3' },
  vo_dang_04: { castSound: 'skills/tichduongsound1.mp3', impactSound: 'skills/tichduongsound2.mp3' },
  vo_dang_10: { castSound: 'skills/batquaisound1.mp3', impactSound: 'skills/batquaisound2.mp3' },
  vo_dang_11: { castSound: 'skills/tamthanhkiemsound1.mp3', impactSound: 'skills/tamthanhkiemsound2.mp3' },
  vo_dang_13: { castSound: 'skills/vothuongkiem.mp3' }
};

// Verify all mapped files exist on disk
for (const [id, spec] of Object.entries(SKILL_AUDIO_MAP)) {
  for (const field of ['castSound', 'impactSound']) {
    if (spec[field]) {
      const full = path.join(AUDIO_ROOT, spec[field]);
      if (!fs.existsSync(full)) {
        throw new Error(`Missing extracted audio for ${id}.${field}: ${full}`);
      }
    }
  }
}

const skills = JSON.parse(fs.readFileSync(SKILLS_PATH, 'utf8'));
let bound = 0, twoPhase = 0, chan2d = 0;

for (const s of skills) {
  const m = SKILL_AUDIO_MAP[s.id];
  if (m) {
    s.audio = {
      castSound: m.castSound || '',
      impactSound: m.impactSound || '',
      isChannel2D: Boolean(m.isChannel2D),
      volume: 1.0
    };
    bound++;
    if (m.impactSound) twoPhase++;
    if (m.isChannel2D) chan2d++;
  } else {
    s.audio = {
      castSound: '',
      impactSound: '',
      isChannel2D: false,
      volume: 1.0
    };
  }
}

fs.writeFileSync(SKILLS_PATH, JSON.stringify(skills, null, 2) + '\n', 'utf8');
console.log(`Updated skills.json: ${bound} skills bound to original MP3s (${twoPhase} two-phase, ${chan2d} 2D channels).`);
