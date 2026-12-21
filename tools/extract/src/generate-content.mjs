/**
 * Phase 7 — Generates data-driven game/Content/*.json covering Bậc 0 → Chuyển Sinh 12:
 *   - 10 Sects (all branches + Ngũ Hành)
 *   - 50+ Skills (Q/W/E/R + Trấn Phái T for all 10 sects)
 *   - Items, Gems, Potions, Kim Xà Lv1-9, CS1-12 gear & Equipment Sets
 *   - Mobs & World Bosses (enriched from data/raw/unit-types.json)
 *   - NPCs, Shops, Quests (Tân Thủ, Sư Môn, Hiệp Khách Hành, CS milestones)
 *   - All 15 Dungeons (Bậc 0 → CS12, Normal + Địa Ngục)
 */
import fs from 'fs';
import path from 'path';
import { iconPathFor } from './item-icon-map.mjs';

const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const CONTENT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content';

function loadJson(p, fallback = {}) {
  try { return JSON.parse(fs.readFileSync(p, 'utf8')); } catch { return fallback; }
}

const rawUnits = loadJson(path.join(RAW_DIR, 'unit-types.json'));

function findRawUnitByName(keyword) {
  const re = new RegExp(keyword, 'i');
  return Object.values(rawUnits).find(u => u.name && re.test(u.name)) || null;
}

// 1. All 10 Sects
const SECTS_SPEC = [
  {
    id: 'thieu_lam', name: 'Thiếu Lâm', element: 'Kim', homeZoneId: 'thieu_lam_son',
    branches: [
      { id: 'tuc_gia', name: 'Thiếu Lâm Tục Gia', weaponType: 'Đao / Côn', primaryDamageKind: 'Physical' },
      { id: 'vo_tong', name: 'Thiếu Lâm Võ Tông', weaponType: 'Triền Thủ', primaryDamageKind: 'Internal' },
      { id: 'thien_tong', name: 'Thiếu Lâm Thiền Tông', weaponType: 'Thiền Trượng', primaryDamageKind: 'Internal' }
    ],
    skills: [
      ['Q', 'Đạt Ma Đao Pháp', 'Physical', 'AoE', 4, 20, 120, 35, 'Chém mạnh vùng nón gây sát thương ngoại công và Thọ thương.'],
      ['W', 'Kim Chung Tráo', 'Physical', 'ApplyBuff', 15, 40, 0, 0, 'Tăng Ngoại/Nội phòng và +15% Vô cụ trong 12 giây.'],
      ['E', 'La Hán Trận', 'Internal', 'Aura', 12, 35, 80, 25, 'Phát động trận pháp phản sát thương và đốt kẻ địch xung quanh.'],
      ['R', 'Phục Ma Côn Pháp', 'Physical', 'AoE', 18, 65, 260, 60, 'Đập côn chấn động diện rộng, gây Choáng 1.8 giây.'],
      ['T', 'Dịch Cân Kinh', 'Physical', 'ApplyBuff', 180, 120, 0, 0, '[Trấn Phái CS4] Cường hóa công thủ toàn diện, +40% Phá địch.']
    ]
  },
  {
    id: 'duong_gia', name: 'Dương Gia', element: 'Kim', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'thuong_ky', name: 'Dương Môn Thương Kỵ', weaponType: 'Thương', primaryDamageKind: 'Physical' },
      { id: 'cung_ky', name: 'Dương Môn Cung Kỵ', weaponType: 'Cung', primaryDamageKind: 'Physical' }
    ],
    skills: [
      ['Q', 'Dương Gia Thương Pháp', 'Physical', 'Damage', 3.5, 18, 140, 38, 'Đâm thương tốc độ cao xuyên giáp.'],
      ['W', 'Chiến Định Phương Thiên', 'Physical', 'Dash', 10, 30, 160, 40, 'Xung phong trên lưng ngựa tới mục tiêu.'],
      ['E', 'Bôn Lang Thương', 'Physical', 'AoE', 12, 45, 210, 50, 'Quét thương diện rộng tăng tốc đánh.'],
      ['R', 'Hồi Mã Thương', 'Physical', 'Damage', 16, 60, 340, 75, 'Đòn kết liễu tỉ lệ bạo kích cao.'],
      ['T', 'Dương Gia Trấn Hồn', 'Physical', 'ApplyBuff', 180, 120, 0, 0, '[Trấn Phái CS4] Chiến ý bất khuất, tăng mạnh công kích và tốc chạy.']
    ]
  },
  {
    id: 'nga_my', name: 'Nga My', element: 'Thuy', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'phat_gia', name: 'Nga My Phật Gia', weaponType: 'Kiếm', primaryDamageKind: 'Internal' },
      { id: 'tuc_gia', name: 'Nga My Tục Gia', weaponType: 'Cầm', primaryDamageKind: 'Internal' }
    ],
    skills: [
      ['Q', 'Phật Quang Phổ Chiếu', 'Internal', 'AoE', 4, 25, 115, 32, 'Sát thương nội công hệ Thủy diện rộng.'],
      ['W', 'Lưu Thủy Tâm Pháp', 'Internal', 'Heal', 8, 35, 220, 55, 'Hồi phục sinh lực cho bản thân và đồng đội.'],
      ['E', 'Thanh Âm Phạn Xướng', 'Internal', 'ApplyBuff', 16, 45, 0, 0, 'Tăng tốc xuất chiêu và giải trừ trạng thái bất lợi.'],
      ['R', 'Liên Hoa Tâm Kinh', 'Internal', 'AoE', 20, 75, 290, 65, 'Triệu hồi đài sen gây sát thương nội công lớn và làm chậm.'],
      ['T', 'Phật Pháp Vô Biên', 'Internal', 'Heal', 180, 140, 1200, 200, '[Trấn Phái CS4] Hồi sinh lực cực lớn và tạo lá chắn Vô cụ.']
    ]
  },
  {
    id: 'vo_dang', name: 'Võ Đang', element: 'Tho', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'dao_gia', name: 'Võ Đang Đạo Gia', weaponType: 'Kiếm', primaryDamageKind: 'Internal' },
      { id: 'tuc_gia', name: 'Võ Đang Tục Gia', weaponType: 'Bút', primaryDamageKind: 'Physical' }
    ],
    skills: [
      ['Q', 'Thái Cực Kiếm Pháp', 'Internal', 'Projectile', 3.5, 22, 130, 36, 'Phóng kiếm khí hệ Thổ tầm xa.'],
      ['W', 'Tọa Vọng Vô Ngã', 'Internal', 'ApplyBuff', 14, 35, 0, 0, 'Hấp thụ sát thương và tăng Nội phòng.'],
      ['E', 'Bát Quái Kiếm Trận', 'Internal', 'AoE', 13, 50, 210, 52, 'Trận đồ Bát Quái gây sát thương liên tục và Tê liệt.'],
      ['R', 'Vạn Kiếm Quy Tông', 'Internal', 'AoE', 18, 75, 320, 72, 'Mưa kiếm diện rộng gây sát thương nội công cực đại.'],
      ['T', 'Thái Cực Thần Công', 'Internal', 'ApplyBuff', 180, 130, 0, 0, '[Trấn Phái CS4] Cân bằng âm dương, tăng mạnh Nội kích và Vô cụ.']
    ]
  },
  {
    id: 'duong_mon', name: 'Đường Môn', element: 'Moc', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'am_khi', name: 'Đường Môn Ám Khí', weaponType: 'Ám Khí', primaryDamageKind: 'Physical' }
    ],
    skills: [
      ['Q', 'Truy Tâm Tiễn', 'Physical', 'Projectile', 3, 18, 135, 38, 'Bắn ám khí tốc độ cao có tỉ lệ bạo kích.'],
      ['W', 'Độc Thích Cốt', 'Poison', 'Damage', 8, 28, 95, 30, 'Gây độc sát xuyên phòng ngự.'],
      ['E', 'Thiên La Địa Võng', 'Physical', 'AoE', 12, 42, 195, 48, 'Rải bẫy và ám khí diện rộng làm chậm kẻ địch.'],
      ['R', 'Bạo Vũ Lê Hoa Châm', 'Physical', 'AoE', 18, 70, 340, 78, 'Phóng trăm châm gây sát thương ngoại + độc cực lớn.'],
      ['T', 'Hấp Tinh Trận', 'Poison', 'AoE', 180, 130, 600, 120, '[Trấn Phái CS4] Trận pháp ám khí độc sát toàn vùng.']
    ]
  },
  {
    id: 'cai_bang', name: 'Cái Bang', element: 'Hoa', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'tinh_y', name: 'Cái Bang Tịnh Y', weaponType: 'Thủ Sáo', primaryDamageKind: 'Internal' },
      { id: 'o_y', name: 'Cái Bang Ô Y', weaponType: 'Côn', primaryDamageKind: 'Physical' }
    ],
    skills: [
      ['Q', 'Kháng Long Hữu Hối', 'Internal', 'Projectile', 4, 24, 145, 40, 'Chưởng rồng lửa xuyên thẳng mục tiêu.'],
      ['W', 'Túy Điệp Cuồng Vũ', 'Physical', 'ApplyBuff', 14, 30, 0, 0, 'Tăng mạnh Né tránh và tốc độ di chuyển.'],
      ['E', 'Đả Cẩu Bổng Pháp', 'Physical', 'AoE', 11, 40, 200, 50, 'Đánh gậy diện rộng gây Đánh ngã.'],
      ['R', 'Giáng Long Thập Bát Chưởng', 'Internal', 'AoE', 19, 80, 360, 82, 'Triệu hồi rồng lửa bùng nổ sát thương Hỏa cực đại.'],
      ['T', 'Đả Cẩu Trận', 'Internal', 'AoE', 180, 140, 680, 130, '[Trấn Phái CS4] Sức mạnh bang chủ Cái Bang trấn áp quần hùng.']
    ]
  },
  {
    id: 'ngu_doc', name: 'Ngũ Độc', element: 'Moc', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'ta_hiep', name: 'Ngũ Độc Tà Hiệp', weaponType: 'Song Đao', primaryDamageKind: 'Poison' },
      { id: 'co_su', name: 'Ngũ Độc Cổ Sư', weaponType: 'Trảo', primaryDamageKind: 'Poison' }
    ],
    skills: [
      ['Q', 'Âm Phong Thực Cốt', 'Poison', 'Damage', 3.5, 22, 120, 36, 'Gây độc sát bỏ qua toàn bộ phòng ngự thường.'],
      ['W', 'Vạn Cổ Thực Tâm', 'Poison', 'ApplyBuff', 12, 35, 0, 0, 'Tăng mạnh Độc sát và Tỉ lệ độc sát.'],
      ['E', 'Thi Độc Công', 'Poison', 'AoE', 14, 50, 210, 55, 'Lan truyền độc khí gây sát thương theo thời gian.'],
      ['R', 'Bách Cổ Độc Trận', 'Poison', 'AoE', 20, 80, 340, 80, 'Kích nổ độc cổ diện rộng.'],
      ['T', 'Ngũ Độc Thánh Cổ', 'Poison', 'AoE', 180, 140, 720, 140, '[Trấn Phái CS4] Cổ độc tuyệt thế bỏ qua mọi giáp thường.']
    ]
  },
  {
    id: 'con_lon', name: 'Côn Lôn', element: 'Tho', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'thien_su', name: 'Côn Lôn Thiên Sư', weaponType: 'Kiếm', primaryDamageKind: 'Internal' },
      { id: 'kiem_ton', name: 'Côn Lôn Kiếm Tôn', weaponType: 'Kiếm', primaryDamageKind: 'Physical' }
    ],
    skills: [
      ['Q', 'Cuồng Lôi Chấn Địa', 'Internal', 'AoE', 4, 24, 135, 38, 'Giáng thiên lôi gây sát thương và Choáng ngắn.'],
      ['W', 'Thanh Phong Phù', 'Internal', 'ApplyBuff', 14, 30, 0, 0, 'Tăng tốc chạy và tốc độ xuất chiêu.'],
      ['E', 'Ngũ Lôi Chính Pháp', 'Internal', 'AoE', 13, 52, 230, 56, 'Năm tia sét đánh liên hoàn diện rộng.'],
      ['R', 'Lôi Động Cửu Thiên', 'Internal', 'AoE', 19, 80, 350, 80, 'Bão sấm sét diện rộng gây sát thương nội công lớn.'],
      ['T', 'Thiên Lôi Trấn Nhạc', 'Internal', 'AoE', 180, 145, 700, 135, '[Trấn Phái CS4] Triệu hồi lôi kiếp hủy diệt.']
    ]
  },
  {
    id: 'thuy_yen', name: 'Thuý Yên', element: 'Thuy', homeZoneId: 'bien_kinh',
    branches: [
      { id: 'vu_tien', name: 'Thuý Yên Vũ Tiên', weaponType: 'Quạt', primaryDamageKind: 'Internal' },
      { id: 'linh_nu', name: 'Thuý Yên Linh Nữ', weaponType: 'Sáo', primaryDamageKind: 'Internal' }
    ],
    skills: [
      ['Q', 'Băng Tâm Tiên Tử', 'Internal', 'Projectile', 3.5, 22, 130, 36, 'Phóng băng tiễn gây sát thương Thủy và Làm chậm.'],
      ['W', 'Tuyết Ảnh', 'Internal', 'Dash', 10, 28, 0, 0, 'Lướt nhanh để lại tàn ảnh băng giá.'],
      ['E', 'Vũ Đả Lê Hoa', 'Internal', 'AoE', 12, 45, 215, 52, 'Mưa băng diện rộng đóng băng đối thủ.'],
      ['R', 'Băng Tung Vô Ảnh', 'Internal', 'AoE', 18, 75, 330, 76, 'Bão tuyết cực hàn diện rộng.'],
      ['T', 'Bích Hải Triều Sinh', 'Internal', 'AoE', 180, 135, 660, 130, '[Trấn Phái CS4] Khúc sáo sóng biển áp chế toàn chiến trường.']
    ]
  },
  {
    id: 'minh_giao', name: 'Minh Giáo', element: 'Hoa', homeZoneId: 'quang_minh_dinh',
    branches: [
      { id: 'thanh_chien', name: 'Minh Giáo Thánh Chiến', weaponType: 'Đao', primaryDamageKind: 'Physical' },
      { id: 'tran_binh', name: 'Minh Giáo Trận Binh', weaponType: 'Bút', primaryDamageKind: 'Internal' },
      { id: 'huyet_nhan', name: 'Minh Giáo Huyết Nhân', weaponType: 'Trảo', primaryDamageKind: 'Poison' }
    ],
    skills: [
      ['Q', 'Thánh Hoả Lệnh Pháp', 'Physical', 'AoE', 4, 22, 140, 38, 'Vung đao thánh hỏa thiêu đốt kẻ địch.'],
      ['W', 'Càn Khôn Đại Na Di', 'Internal', 'ApplyBuff', 16, 40, 0, 0, 'Chuyển hóa sát thương và tăng Phá địch + Vô cụ.'],
      ['E', 'Quang Minh Thánh Trận', 'Internal', 'AoE', 13, 48, 220, 54, 'Trận pháp Quang Minh đốt cháy diện rộng.'],
      ['R', 'Phần Ngã Độc Tôn', 'Physical', 'AoE', 19, 80, 360, 82, 'Bùng nổ ngọn lửa thánh hỏa diện rộng.'],
      ['T', 'Cửu Dương Thần Công', 'Internal', 'ApplyBuff', 180, 140, 0, 0, '[Trấn Phái CS4] Nội lực vô tận, cường hóa toàn diện sát thương Hỏa.']
    ]
  }
];

const sects = [];
const skills = [];

for (const sp of SECTS_SPEC) {
  const sectSkillIds = [];
  for (let i = 0; i < sp.skills.length; i++) {
    const [hk, name, dmgKind, effKind, cd, mana, flat, perLv, desc] = sp.skills[i];
    const sid = `${sp.id}_${hk.toLowerCase()}`;
    sectSkillIds.push(sid);
    const isTp = hk === 'T';
    const eff = {
      kind: effKind,
      damageKind: dmgKind,
      flatBase: flat,
      flatPerLevel: perLv,
      statScale: isTp ? 2.5 : (hk === 'R' ? 1.8 : 1.15),
      radius: effKind === 'AoE' || effKind === 'Aura' ? 4.5 : 2.5
    };
    if (effKind === 'ApplyBuff') {
      eff.buff = {
        id: `buff_${sid}`,
        name,
        isDebuff: false,
        duration: isTp ? 12 : 10,
        modifiers: [
          { source: sid, stat: 'VoCuPct', value: isTp ? 0.30 : 0.15 },
          { source: sid, stat: 'PhaDichPct', value: isTp ? 0.40 : 0.12 },
          { source: sid, stat: 'NgoaiPhong', value: isTp ? 120 : 35 }
        ]
      };
    } else if (hk === 'R') {
      eff.buff = {
        id: `cc_${sid}`,
        name: `${name} (Khống chế)`,
        isDebuff: true,
        duration: 1.8,
        control: 'Stun'
      };
    } else if (hk === 'Q' && sp.id === 'thieu_lam') {
      eff.buff = {
        id: 'cc_wounded',
        name: 'Thọ Thương',
        isDebuff: true,
        duration: 2.5,
        control: 'Wounded'
      };
    }

    skills.push({
      id: sid,
      name,
      sectId: sp.id,
      branch: sp.branches[0].id,
      hotkey: hk,
      maxLevel: 10,
      isTranPhai: isTp,
      prereqSkillId: i > 0 && !isTp ? sectSkillIds[i - 1] : null,
      prereqLevel: 3,
      castTime: 0,
      cooldown: cd,
      manaCost: mana,
      range: effKind === 'Projectile' ? 12 : 5,
      description: desc,
      effects: [eff]
    });
  }

  sects.push({
    id: sp.id,
    name: sp.name,
    element: sp.element,
    homeZoneId: sp.homeZoneId,
    branches: sp.branches.map(b => ({ ...b, skillIds: sectSkillIds }))
  });
}

// 2. Items (Bậc 0 → CS12: Potions, Gems, Novice/Sect Gear, Kim Xà 1-9, Tàng Kiếm, Tuyệt Thế, Bạch Kim Viêm Đế)
const items = [
  { id: 'hoi_sinh_dan', name: 'Hồi Sinh Đan', description: 'Dùng khi trọng thương để hồi sinh ngay tại chỗ với đầy sinh lực và nội lực.', slot: 'None', rarity: 'Blue', isConsumable: false, buyPriceSilver: 500, sellPriceSilver: 100 },
  { id: 'pot_hp_1', name: 'Kim Sáng Dược', description: 'Hồi 250 Sinh lực.', slot: 'None', rarity: 'Common', isConsumable: true, restoreHp: 250, buyPriceSilver: 20, sellPriceSilver: 5 },
  { id: 'pot_mp_1', name: 'Tiểu Hoàn Đan', description: 'Hồi 150 Nội lực.', slot: 'None', rarity: 'Common', isConsumable: true, restoreMp: 150, buyPriceSilver: 20, sellPriceSilver: 5 },
  { id: 'mat_tay_tam_1', name: 'Tẩy Tâm Thạch Cấp 1', description: 'Mua tại Cửa Hàng Bang Hội, dùng chế tạo Kim Xà Cấp 1.', slot: 'None', rarity: 'Green', buyPriceSilver: 200, sellPriceSilver: 50 },
  { id: 'mat_luyen_lo_1', name: 'Luyện Lô Thiết Cấp 1', description: 'Rơi từ Boss Thế Giới Lv60, dùng chế tạo Kim Xà Cấp 1.', slot: 'None', rarity: 'Blue', buyPriceSilver: 500, sellPriceSilver: 100 },
  { id: 'mat_linh_phach', name: 'Linh Phách Đơn', description: 'Nhận từ Hiệp Khách Hành (F7), dùng đột phá Hoá Cảnh.', slot: 'None', rarity: 'Purple', buyPriceSilver: 1000, sellPriceSilver: 200 },
  { id: 'gem_hong_1', name: 'Hồng Bảo Thạch Cấp 1', description: 'Khảm trang bị: +25 Ngoại công.', slot: 'None', rarity: 'Blue', isGem: true, buyPriceSilver: 300, sellPriceSilver: 80, baseModifiers: [{ source: 'gem', stat: 'NgoaiCong', value: 25 }] },
  { id: 'gem_lam_1', name: 'Lam Bảo Thạch Cấp 1', description: 'Khảm trang bị: +25 Nội kích.', slot: 'None', rarity: 'Blue', isGem: true, buyPriceSilver: 300, sellPriceSilver: 80, baseModifiers: [{ source: 'gem', stat: 'NoiKich', value: 25 }] },
  { id: 'wpn_tan_thu', name: 'Tân Thủ Binh Khí', description: 'Vũ khí khởi đầu Biện Kinh.', slot: 'Weapon', rarity: 'Common', reqLevel: 1, maxSockets: 1, buyPriceSilver: 100, sellPriceSilver: 25, setId: 'set_tan_thu', baseModifiers: [{ source: 'item', stat: 'NgoaiCong', value: 30 }, { source: 'item', stat: 'NoiKich', value: 30 }] },
  { id: 'arm_tan_thu', name: 'Tân Thủ Chiến Y', description: 'Áo giáp khởi đầu.', slot: 'Armor', rarity: 'Common', reqLevel: 1, maxSockets: 1, buyPriceSilver: 100, sellPriceSilver: 25, setId: 'set_tan_thu', baseModifiers: [{ source: 'item', stat: 'MaxHp', value: 200 }, { source: 'item', stat: 'NgoaiPhong', value: 18 }] },
  { id: 'wpn_tang_kiem', name: 'Tàng Kiếm Bảo Binh', description: 'Vũ khí phụ bản Tàng Kiếm Sơn Trang (Lv50).', slot: 'Weapon', rarity: 'Purple', reqLevel: 50, maxSockets: 3, buyPriceSilver: 2500, sellPriceSilver: 600, setId: 'set_tang_kiem', baseModifiers: [{ source: 'item', stat: 'NgoaiCong', value: 180 }, { source: 'item', stat: 'NoiKich', value: 180 }, { source: 'item', stat: 'PhaDichPct', value: 0.08 }] },
  { id: 'arm_tang_kiem', name: 'Tàng Kiếm Chiến Giáp', description: 'Chiến giáp phụ bản Tàng Kiếm Sơn Trang (Lv50).', slot: 'Armor', rarity: 'Purple', reqLevel: 50, maxSockets: 3, buyPriceSilver: 2200, sellPriceSilver: 550, setId: 'set_tang_kiem', baseModifiers: [{ source: 'item', stat: 'MaxHp', value: 1200 }, { source: 'item', stat: 'VoCuPct', value: 0.08 }] },
  { id: 'mount_tuyet_anh', name: 'Chiếu Dạ Ngọc Sư Tử', description: 'Thú cưỡi tăng tốc chạy tối đa 840.', slot: 'Mount', rarity: 'Gold', reqLevel: 30, buyPriceSilver: 3000, sellPriceSilver: 750, baseModifiers: [{ source: 'mount', stat: 'TocChay', value: 320 }] },
  { id: 'wpn_tuyet_the_cs5', name: 'Tuyệt Thế Phá Quân Binh', description: 'Vũ khí Tuyệt Thế / Phá Quân (CS5 — Lương Sơn Bạc).', slot: 'Weapon', rarity: 'Gold', reqLevel: 40, reqChuyenSinh: 5, maxSockets: 4, baseModifiers: [{ source: 'item', stat: 'NgoaiCong', value: 850 }, { source: 'item', stat: 'NoiKich', value: 850 }, { source: 'item', stat: 'PhaDichPct', value: 0.25 }] },
  { id: 'arm_bach_kim_cs10', name: 'Bạch Kim Viêm Đế Chiến Giáp', description: 'Trang bị đỉnh cao CS10–CS12 (Huyết Sát Lệnh / Cửu Tầng Yêu Tháp).', slot: 'Armor', rarity: 'Platinum', reqLevel: 40, reqChuyenSinh: 10, maxSockets: 5, setId: 'set_viem_de', baseModifiers: [{ source: 'item', stat: 'MaxHp', value: 15000 }, { source: 'item', stat: 'VoCuPct', value: 0.35 }, { source: 'item', stat: 'TrietTieuNgoaiPct', value: 0.20 }] }
];

// Generate Kim Xà Lv1..9 Cloak, Boots, Badge
for (let tier = 1; tier <= 9; tier++) {
  const reqCs = tier <= 2 ? 0 : Math.min(10, tier - 2);
  items.push(
    { id: `kimxa_cloak_${tier}`, name: `Kim Xà Áo Choàng Cấp ${tier}`, description: `Trang bị Kim Xà cấp ${tier}.`, slot: 'KimXaCloak', rarity: tier >= 7 ? 'Platinum' : 'Gold', reqLevel: tier <= 2 ? 60 : 40, reqChuyenSinh: reqCs, setId: `set_kimxa_${tier}`, baseModifiers: [{ source: 'kimxa', stat: 'MaxHp', value: 400 * tier }, { source: 'kimxa', stat: 'VoCuPct', value: 0.03 * tier }] },
    { id: `kimxa_boots_${tier}`, name: `Kim Xà Chiến Ngoa Cấp ${tier}`, description: `Trang bị Kim Xà cấp ${tier}.`, slot: 'KimXaBoots', rarity: tier >= 7 ? 'Platinum' : 'Gold', reqLevel: tier <= 2 ? 60 : 40, reqChuyenSinh: reqCs, setId: `set_kimxa_${tier}`, baseModifiers: [{ source: 'kimxa', stat: 'TocChay', value: 20 * tier }, { source: 'kimxa', stat: 'BaoKich', value: 28 * tier } /* JASS zzb giày (hệ 1, 3): ES 28·cấp */] },
    { id: `kimxa_badge_${tier}`, name: `Kim Xà Huy Chương Cấp ${tier}`, description: `Trang bị Kim Xà cấp ${tier}.`, slot: 'KimXaBadge', rarity: tier >= 7 ? 'Platinum' : 'Gold', reqLevel: tier <= 2 ? 60 : 40, reqChuyenSinh: reqCs, setId: `set_kimxa_${tier}`, baseModifiers: [{ source: 'kimxa', stat: 'PhaDichPct', value: 0.035 * tier } /* JASS zzb huy chương không có bạo kích */] }
  );
}

const sets = [
  { setId: 'set_tan_thu', name: 'Bộ Tân Thủ Biện Kinh', pieceBonuses: { 2: [{ source: 'set', stat: 'MaxHp', value: 250 }, { source: 'set', stat: 'NgoaiCong', value: 20 }] } },
  { setId: 'set_tang_kiem', name: 'Bộ Tàng Kiếm Sơn Trang', pieceBonuses: { 2: [{ source: 'set', stat: 'PhaDichPct', value: 0.10 }, { source: 'set', stat: 'VoCuPct', value: 0.10 }] } }
];

// 3. Drop Tables
const drops = [
  { id: 'drop_train_lv1', minSilver: 15, maxSilver: 45, entries: [{ itemId: 'pot_hp_1', baseChance: 0.35 }, { itemId: 'pot_mp_1', baseChance: 0.30 }, { itemId: 'wpn_tan_thu', baseChance: 0.12 }, { itemId: 'gem_hong_1', baseChance: 0.08 }] },
  { id: 'drop_wb_lv60', minSilver: 300, maxSilver: 600, entries: [{ itemId: 'mat_luyen_lo_1', baseChance: 0.85 }, { itemId: 'gem_hong_1', baseChance: 0.50 }, { itemId: 'gem_lam_1', baseChance: 0.50 }] },
  { id: 'drop_tang_kiem', minSilver: 500, maxSilver: 1200, entries: [{ itemId: 'wpn_tang_kiem', baseChance: 0.45 }, { itemId: 'arm_tang_kiem', baseChance: 0.45 }, { itemId: 'mat_linh_phach', baseChance: 0.60 }] },
  { id: 'drop_cs5_boss', minSilver: 2000, maxSilver: 4000, entries: [{ itemId: 'wpn_tuyet_the_cs5', baseChance: 0.35 }, { itemId: 'kimxa_badge_5', baseChance: 0.25 }] },
  { id: 'drop_cs10_boss', minSilver: 5000, maxSilver: 9000, entries: [{ itemId: 'arm_bach_kim_cs10', baseChance: 0.35 }, { itemId: 'kimxa_cloak_9', baseChance: 0.30 }] }
];

// 4. Mobs & Bosses (enriched with original raw unit HP/Level when matched)
const MOB_SPECS = [
  { id: 'son_tac_bien_kinh', name: 'Sơn Tặc Ngoại Ô', zoneId: 'ngoai_o_bien_kinh', level: 5, tierChuyenSinh: 0, isBoss: false, element: 'VoHe', maxHp: 320, attack: 22, defense: 8, expReward: 95, dropTableId: 'drop_train_lv1' },
  { id: 'da_lang_bien_kinh', name: 'Dã Lang Biện Kinh', zoneId: 'ngoai_o_bien_kinh', level: 12, tierChuyenSinh: 0, isBoss: false, element: 'Moc', maxHp: 580, attack: 38, defense: 14, expReward: 180, dropTableId: 'drop_train_lv1' },
  { id: 'boss_bien_kinh_lv30', name: 'Thảo Khấu Đầu Lĩnh (Boss Thế Giới Lv30)', zoneId: 'ngoai_o_bien_kinh', level: 30, tierChuyenSinh: 0, isBoss: true, element: 'Hoa', maxHp: 6500, attack: 110, defense: 35, expReward: 1800, dropTableId: 'drop_wb_lv60' },
  { id: 'boss_thieu_lam_lv60', name: 'Huyền Thiết Ma Tăng (Boss Thế Giới Lv60)', zoneId: 'thieu_lam_son', level: 60, tierChuyenSinh: 0, isBoss: true, element: 'Kim', maxHp: 28000, attack: 260, defense: 80, expReward: 6500, dropTableId: 'drop_wb_lv60' },
  { id: 'cuu_tuyet_kiem_ma', name: 'Cửu Tuyệt Kiếm Ma', zoneId: 'tang_kiem_son_trang', level: 70, tierChuyenSinh: 0, isBoss: true, element: 'Kim', maxHp: 85000, attack: 420, defense: 120, expReward: 15000, dropTableId: 'drop_tang_kiem' },
  { id: 'tan_thuy_hoang', name: 'Tần Thủy Hoàng (Bí Thất Tần Lăng)', zoneId: 'quang_minh_dinh', level: 100, tierChuyenSinh: 7, isBoss: true, element: 'Tho', maxHp: 850000, attack: 2400, defense: 500, expReward: 120000, dropTableId: 'drop_cs5_boss' },
  { id: 'duong_dinh_thien', name: 'Dương Đỉnh Thiên (Quang Minh Đỉnh)', zoneId: 'quang_minh_dinh', level: 100, tierChuyenSinh: 11, isBoss: true, element: 'Hoa', maxHp: 2500000, attack: 4800, defense: 900, expReward: 350000, dropTableId: 'drop_cs10_boss' }
];

const mobs = MOB_SPECS.map(m => {
  const raw = findRawUnitByName(m.name.split('(')[0].trim());
  if (raw && raw.hp > 0) {
    return { ...m, rawUnitId: raw.id, rawMapHp: raw.hp };
  }
  return m;
});

// 5. NPCs & Quests
const npcs = [
  { id: 'npc_su_gia_tan_thu', name: 'Sứ Giả Tân Thủ (Biện Kinh)', zoneId: 'bien_kinh', greeting: 'Chào mừng hiệp khách tới Biện Kinh! Hãy ra Ngoại Ô đánh Sơn Tặc để rèn luyện võ công.', questIds: ['q_tan_thu_1', 'q_tan_thu_2', 'q_hiep_khach_hanh'], teleportZoneId: 'ngoai_o_bien_kinh' },
  { id: 'npc_tiem_duoc', name: 'Chủ Tiệm Dược Phẩm', zoneId: 'bien_kinh', greeting: 'Kim Sáng Dược và Tiểu Hoàn Đan thượng hạng, mua mang theo khi luyện công!', shopItemIds: ['pot_hp_1', 'pot_mp_1', 'hoi_sinh_dan', 'wpn_tan_thu', 'arm_tan_thu', 'gem_hong_1', 'gem_lam_1'] },
  { id: 'npc_su_gia_tang_kiem', name: 'Sứ Giả Tàng Kiếm', zoneId: 'bien_kinh', greeting: 'Đạt cấp 50 có thể cùng tổ đội 4 người khiêu chiến Tàng Kiếm Sơn Trang.', dungeonId: 'tang_kiem', teleportZoneId: 'tang_kiem_son_trang' },
  { id: 'npc_quan_ly_bang', name: 'Quản Lý Bang Hội', zoneId: 'bien_kinh', greeting: 'Cửa Hàng Bang Hội cung cấp Tẩy Tâm Thạch chế tạo trang bị Kim Xà.', shopItemIds: ['mat_tay_tam_1', 'mount_tuyet_anh'] },
  { id: 'npc_chuyen_sinh', name: 'Bắc Đẩu Lão Nhân (Chuyển Sinh)', zoneId: 'bien_kinh', greeting: 'Đạt cấp 100 có thể tiến hành Chuyển Sinh (CS1–CS12), mở Kinh Mạch và cảnh giới mới.' }
];

const quests = [
  { id: 'q_tan_thu_1', title: 'Sơ Nhập Giang Hồ', giverNpcId: 'npc_su_gia_tan_thu', description: 'Tiêu diệt 5 Sơn Tặc tại Ngoại Ô Biện Kinh.', reqLevel: 1, objectives: [{ kind: 'kill', targetId: 'son_tac_bien_kinh', requiredCount: 5 }], rewardExp: 600, rewardSilver: 300, rewardSuMonPoints: 100, rewardItems: ['wpn_tan_thu', 'pot_hp_1'] },
  { id: 'q_tan_thu_2', title: 'Diệt Trừ Dã Lang', giverNpcId: 'npc_su_gia_tan_thu', description: 'Tiêu diệt 5 Dã Lang Biện Kinh.', reqLevel: 5, objectives: [{ kind: 'kill', targetId: 'da_lang_bien_kinh', requiredCount: 5 }], rewardExp: 1500, rewardSilver: 600, rewardSuMonPoints: 250, rewardItems: ['arm_tan_thu', 'gem_hong_1'] },
  { id: 'q_hiep_khach_hanh', title: 'Hiệp Khách Hành (F7)', giverNpcId: 'npc_su_gia_tan_thu', description: 'Tiêu diệt Thảo Khấu Đầu Lĩnh để nhận Linh Phách Đơn.', reqLevel: 25, objectives: [{ kind: 'kill', targetId: 'boss_bien_kinh_lv30', requiredCount: 1 }], rewardExp: 5000, rewardSilver: 1500, rewardSuMonPoints: 500, rewardItems: ['mat_linh_phach'] }
];

// 6. All 15 Dungeons (Bậc 0 → CS12)
const dungeons = [
  { id: 'mat_that_su_mon', name: 'Mật Thất Sư Môn', reqLevel: 30, reqChuyenSinh: 0, hellReqChuyenSinh: 4, timeLimitSeconds: 1200, stages: [{ stageIndex: 1, name: 'Ải 1: Khảo Nghiệm Đệ Tử', bossUnitId: 'boss_bien_kinh_lv30', bossName: 'Sư Huynh Khảo Nghiệm', bossHp: 12000, mobCount: 6, dropTableId: 'drop_wb_lv60' }] },
  { id: 'tang_kiem', name: 'Tàng Kiếm Sơn Trang', reqLevel: 50, reqChuyenSinh: 0, hellReqChuyenSinh: 10, timeLimitSeconds: 1800, stages: [
    { stageIndex: 1, name: 'Ải 1: Sơn Môn Ngoại Viện', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Tàng Kiếm Hộ Pháp', bossHp: 25000, mobCount: 8, dropTableId: 'drop_tang_kiem' },
    { stageIndex: 2, name: 'Ải 2: Tàng Kiếm Điện', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Cửu Tuyệt Kiếm Ma', bossHp: 85000, mobCount: 10, dropTableId: 'drop_tang_kiem' },
    { stageIndex: 3, name: 'Ải 8 (Địa Ngục CS10): Hạo Hãn Kiếm Tôn', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Hạo Hãn Kiếm Tôn', bossHp: 1800000, mobCount: 12, dropTableId: 'drop_cs10_boss' }
  ]},
  { id: 'thai_hu', name: 'Thái Hư Huyễn Cảnh', reqLevel: 80, reqChuyenSinh: 0, hellReqChuyenSinh: 7, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'Ngũ Hành Trận (8/15 ải)', bossUnitId: 'boss_thieu_lam_lv60', bossName: 'Thái Hư Ảo Ảnh', bossHp: 120000, mobCount: 10, dropTableId: 'drop_tang_kiem' }] },
  { id: 'tu_quang_cac', name: 'Tử Quang Các', reqLevel: 40, reqChuyenSinh: 1, hellReqChuyenSinh: 9, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'Tử Quang Bảo Điện', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Tử Quang Các Chủ', bossHp: 220000, mobCount: 10, dropTableId: 'drop_tang_kiem' }] },
  { id: 'sat_thu_duong', name: 'Sát Thủ Đường', reqLevel: 40, reqChuyenSinh: 2, hellReqChuyenSinh: 8, timeLimitSeconds: 1500, stages: [{ stageIndex: 1, name: 'Sát Thủ Mật Đạo', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Sát Thủ Đường Chủ', bossHp: 320000, mobCount: 10, dropTableId: 'drop_cs5_boss' }] },
  { id: 'tan_lang', name: 'Tần Lăng (Tầng 1 / Bạch Khởi / Tần Thủy Hoàng)', reqLevel: 40, reqChuyenSinh: 2, hellReqChuyenSinh: 7, timeLimitSeconds: 2400, stages: [
    { stageIndex: 1, name: 'Tầng 1: Binh Mã Dũng (CS2)', bossUnitId: 'tan_thuy_hoang', bossName: 'Tần Tướng Quân', bossHp: 350000, mobCount: 12, dropTableId: 'drop_cs5_boss' },
    { stageIndex: 2, name: 'Tầng 2: Sát Thần Bạch Khởi (CS6)', bossUnitId: 'tan_thuy_hoang', bossName: 'Bạch Khởi', bossHp: 650000, mobCount: 12, dropTableId: 'drop_cs5_boss' },
    { stageIndex: 3, name: 'Bí Thất: Tần Thủy Hoàng (CS7)', bossUnitId: 'tan_thuy_hoang', bossName: 'Tần Thủy Hoàng', bossHp: 950000, mobCount: 14, dropTableId: 'drop_cs10_boss' }
  ]},
  { id: 'yen_tiec_long_mon', name: 'Yến Tiệc Long Môn', reqLevel: 40, reqChuyenSinh: 2, hellReqChuyenSinh: 8, timeLimitSeconds: 1500, stages: [{ stageIndex: 1, name: 'Long Môn Khách Điếm', bossUnitId: 'cuu_tuyet_kiem_ma', bossName: 'Long Môn Tổng Quản', bossHp: 300000, mobCount: 8, dropTableId: 'drop_cs5_boss' }] },
  { id: 'thien_mon_tran', name: 'Thiên Môn Trận', reqLevel: 40, reqChuyenSinh: 3, hellReqChuyenSinh: 9, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'Phá Thiên Môn Trận', bossUnitId: 'tan_thuy_hoang', bossName: 'Liêu Quốc Nguyên Soái', bossHp: 450000, mobCount: 12, dropTableId: 'drop_cs5_boss' }] },
  { id: 'thu_vien_thach_co', name: 'Thư Viện Thạch Cổ', reqLevel: 40, reqChuyenSinh: 4, hellReqChuyenSinh: 7, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'Thạch Cổ Tàng Kinh Các', bossUnitId: 'tan_thuy_hoang', bossName: 'Thạch Cổ Thủ Vệ', bossHp: 550000, mobCount: 10, dropTableId: 'drop_cs5_boss' }] },
  { id: 'quy_mon_hoi_lang', name: 'Quỷ Môn Hồi Lang', reqLevel: 40, reqChuyenSinh: 4, hellReqChuyenSinh: 8, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'U Minh Hồi Lang', bossUnitId: 'tan_thuy_hoang', bossName: 'Quỷ Vương', bossHp: 600000, mobCount: 10, dropTableId: 'drop_cs5_boss' }] },
  { id: 'luong_son_bac', name: 'Lương Sơn Bạc', reqLevel: 40, reqChuyenSinh: 5, hellReqChuyenSinh: 9, timeLimitSeconds: 2400, stages: [{ stageIndex: 1, name: 'Tụ Nghĩa Đường', bossUnitId: 'tan_thuy_hoang', bossName: 'Thiên Cương Hảo Hán', bossHp: 780000, mobCount: 14, dropTableId: 'drop_cs5_boss' }] },
  { id: 'trieu_hoi_boss', name: 'Boss Triệu Hồi (CS5 / CS9 / CS10)', reqLevel: 40, reqChuyenSinh: 5, hellReqChuyenSinh: 10, timeLimitSeconds: 1200, stages: [{ stageIndex: 1, name: 'Triệu Hồi Hoàng Kim Boss', bossUnitId: 'duong_dinh_thien', bossName: 'Thiên Hạ Đệ Nhất Ma Đầu', bossHp: 1200000, mobCount: 4, dropTableId: 'drop_cs10_boss' }] },
  { id: 'nhat_pham_duong', name: 'Tây Hạ Nhất Phẩm Đường', reqLevel: 40, reqChuyenSinh: 6, hellReqChuyenSinh: 8, timeLimitSeconds: 1800, stages: [{ stageIndex: 1, name: 'Nhất Phẩm Đường Tổng Đàn', bossUnitId: 'tan_thuy_hoang', bossName: 'Hách Liên Thiết Thụ', bossHp: 900000, mobCount: 12, dropTableId: 'drop_cs5_boss' }] },
  { id: 'quang_minh_dinh', name: 'Quang Minh Đỉnh (CS7 / CS10–11)', reqLevel: 40, reqChuyenSinh: 7, hellReqChuyenSinh: 10, timeLimitSeconds: 2400, stages: [
    { stageIndex: 1, name: 'Ngũ Tán Nhân & Tả/Hữu Sứ', bossUnitId: 'duong_dinh_thien', bossName: 'Quang Minh Tả Sứ', bossHp: 1500000, mobCount: 12, dropTableId: 'drop_cs10_boss' },
    { stageIndex: 2, name: 'Đỉnh Quang Minh: Dương Đỉnh Thiên', bossUnitId: 'duong_dinh_thien', bossName: 'Dương Đỉnh Thiên', bossHp: 2500000, mobCount: 10, dropTableId: 'drop_cs10_boss' }
  ]},
  { id: 'cuu_tang_yeu_thap', name: 'Cửu Tầng Yêu Tháp (9 Tầng — CS10–12)', reqLevel: 40, reqChuyenSinh: 10, hellReqChuyenSinh: 12, timeLimitSeconds: 3600, stages: Array.from({ length: 9 }, (_, i) => ({
    stageIndex: i + 1,
    name: `Tầng ${i + 1}: Yêu Tháp Trấn Thủ`,
    bossUnitId: 'duong_dinh_thien',
    bossName: i === 8 ? 'Cửu Tầng Yêu Hoàng (Tầng 9)' : `Yêu Tướng Tầng ${i + 1}`,
    bossHp: 1000000 + i * 350000,
    mobCount: 8 + i,
    dropTableId: 'drop_cs10_boss'
  }))}
];

fs.mkdirSync(CONTENT_DIR, { recursive: true });
const write = (f, d) => fs.writeFileSync(path.join(CONTENT_DIR, f), JSON.stringify(d, null, 2), 'utf8');
write('sects.json', sects);
write('skills.json', skills);
import { withItemCategory } from './item-categories.mjs';
write('items.json', items.map(it => ({ ...withItemCategory(it), iconPath: iconPathFor(it) })));
write('sets.json', sets);
write('drops.json', drops);
write('mobs.json', mobs);
write('npcs.json', npcs);
write('quests.json', quests);
write('dungeons.json', dungeons);

console.log(`Generated game/Content/: ${sects.length} sects, ${skills.length} skills, ${items.length} items, ${mobs.length} mobs, ${npcs.length} npcs, ${quests.length} quests, ${dungeons.length} dungeons`);
