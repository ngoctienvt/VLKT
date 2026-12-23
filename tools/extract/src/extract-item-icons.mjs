/**
 * Trích icon vật phẩm CHUẨN CỦA MAP VLKT v2.396 từ VLKT v2.396.w3x (không dùng icon WC3 mặc định)
 * sang data/raw/icons/items/*.png.
 * Toàn bộ chỉ số đã kiểm chứng chính xác theo bảng XVAW (400 mục) + JSrA (102 mục) và kiểm tra ảnh trực quan.
 */
import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';

const OUT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/icons/items';

const EXACT_ICONS = {
  // Dược phẩm chuẩn VLKT (zzK #1 Kim Sáng Tán, #6 Tiểu Hoàn Đơn)
  pot_hp_1:        'war3mapImported\\BTNvatpham_1.blp',
  potion_hp:       'war3mapImported\\BTNvatpham_1.blp',
  pot_mp_1:        'war3mapImported\\BTNvatpham_6.blp',
  potion_mp:       'war3mapImported\\BTNvatpham_6.blp',

  // Nguyên liệu chuẩn VLKT (zzK #119 Luyện Lô Thiết 1, #127 Tẩy Tâm Thạch 1, #493 Linh Phách Đơn)
  mat_luyen_lo_1:  'war3mapImported\\BTNvatpham_119.blp',
  mat_tay_tam_1:   'war3mapImported\\BTNvatpham_127.blp',
  mat_linh_phach:  'war3mapImported\\BTNvatpham_493.blp',
  material:        'war3mapImported\\BTNvatpham_119.blp',

  // Đá quý khảm trang bị (daquy{type}_{lv}.tga)
  gem_hong_1:      'war3mapImported\\daquy1_1.tga',
  gem_red:         'war3mapImported\\daquy1_1.tga',
  gem_lam_1:       'war3mapImported\\daquy4_1.tga',
  gem_blue:        'war3mapImported\\daquy4_1.tga',

  // Vũ khí chuẩn VLKT (VK_kiem_58 đồng khởi đầu, 63 tím Tàng Kiếm, 69 hoàng kim Tuyệt Thế)
  wpn_tan_thu:       'war3mapImported\\VK_kiem_58.tga',
  wpn_tang_kiem:     'war3mapImported\\VK_kiem_63.tga',
  wpn_tuyet_the_cs5: 'war3mapImported\\VK_kiem_69.tga',
  weapon:            'war3mapImported\\VK_kiem_58.tga',

  // Áo giáp chuẩn VLKT (TB_ao_10 giáp thường, TB_ao_140 giáp cao cấp viền tím)
  arm_tan_thu:       'war3mapImported\\TB_ao_10.tga',
  arm_tang_kiem:     'war3mapImported\\TB_ao_140.tga',
  arm_bach_kim_cs10: 'war3mapImported\\TB_ao_140.tga',
  armor:             'war3mapImported\\TB_ao_10.tga',

  helm:              'war3mapImported\\TB_non_21.tga',
  pants:             'war3mapImported\\TB_quan_41.tga',
  ring:              'war3mapImported\\BTNvatpham_301.blp',
  book:              'war3mapImported\\mattich_item_1_1.blp',
  generic:           'war3mapImported\\BTNvatpham_362.blp', // Bảo Rương Thần Nông

  // Thú cưỡi (Chiếu Dạ Ngọc Sư Tử)
  mount_tuyet_anh:   'war3mapImported\\thucuoi5.tga',
  mount:             'war3mapImported\\thucuoi5.tga',

  // Kim Xà fallback
  cloak:             'war3mapImported\\KX_aochoang1.tga',
  boots:             'war3mapImported\\KX_giay1.tga',
  badge:             'war3mapImported\\KX_huychuong1.tga',
};

// Kim Xà cấp 1..9 (chính xác từng cấp từ war3map.readable.j dòng 43279-43295)
for (let lv = 1; lv <= 9; lv++) {
  const suffix = lv <= 2 ? `${lv}.tga` : `${lv}_1.tga`;
  EXACT_ICONS[`kimxa_cloak_${lv}`] = `war3mapImported\\KX_aochoang${suffix}`;
  EXACT_ICONS[`kimxa_boots_${lv}`] = `war3mapImported\\KX_giay${suffix}`;
  EXACT_ICONS[`kimxa_badge_${lv}`] = `war3mapImported\\KX_huychuong${suffix}`;
}
// Từ cấp 3 icon đổi theo hệ (SSu: 1 Sức mạnh, 2 Phòng ngự, 3 Nội công); hệ 1 đã nằm ở tên không hậu tố.
for (let lv = 3; lv <= 9; lv++) for (const school of [2, 3]) {
  EXACT_ICONS[`kimxa_cloak_${lv}_${school}`] = `war3mapImported\\KX_aochoang${lv}_${school}.tga`;
  EXACT_ICONS[`kimxa_boots_${lv}_${school}`] = `war3mapImported\\KX_giay${lv}_${school}.tga`;
  EXACT_ICONS[`kimxa_badge_${lv}_${school}`] = `war3mapImported\\KX_huychuong${lv}_${school}.tga`;
}
// Mật tịch ở ô trang bị: mattich_item_<cấp sách>_<B2>.
for (const tier of [1, 2]) for (let b2 = 1; b2 <= 19; b2++) EXACT_ICONS[`mattich_${tier}_${b2}`] = `war3mapImported\\mattich_item_${tier}_${b2}.blp`;
// Thú cưỡi ở ô trang bị.
for (let id = 1; id <= 21; id++) EXACT_ICONS[`thucuoi_${id}`] = `war3mapImported\\thucuoi${id}.tga`;

const r = new AssetResolver();
await r.open();
fs.mkdirSync(OUT, { recursive: true });

const map = {};
let ok = 0;
let miss = 0;

for (const [key, assetPath] of Object.entries(EXACT_ICONS)) {
  const res = r.read(assetPath, { trackMissing: false });
  if (!res) {
    console.error(`MISSING ${key} <- ${assetPath}`);
    miss++;
    continue;
  }
  try {
    const ext = path.extname(assetPath).toLowerCase();
    const { pngBuffer } = textureToPngBuffer(res.buffer, ext);
    fs.writeFileSync(path.join(OUT, `${key}.png`), pngBuffer);
    map[key] = `icons/items/${key}.png`;
    ok++;
  } catch (err) {
    console.error(`FAILED ${key} <- ${assetPath}: ${err.message}`);
    miss++;
  }
}

fs.writeFileSync(path.join(OUT, 'item-icons.json'), JSON.stringify(map, null, 2));
r.close();
console.log(`=== extract-item-icons.mjs DONE: ${ok} ok, ${miss} failed/missing ===`);
