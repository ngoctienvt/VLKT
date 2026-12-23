import fs from 'fs';

const ICON_MANIFEST = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/icons/items/item-icons.json';
let extractedIcons = null;
function getExtractedIcons() {
  if (!extractedIcons) {
    extractedIcons = fs.existsSync(ICON_MANIFEST)
      ? JSON.parse(fs.readFileSync(ICON_MANIFEST, 'utf8'))
      : {};
  }
  return extractedIcons;
}

/** Icon gốc trong map cho vật phẩm mà bảng trích cũ đang mượn hình của món khác (chạy extract-gear-icons.mjs để có file). */
const ORIGINAL_ICONS = {
  mat_manh_thien_thach: 'icons/shop/thienthach1.png',
  mat_thien_thach: 'icons/shop/thienthach2.png',
  mat_thien_thach_tinh_thach: 'icons/shop/thienthach3.png',
  mat_da_gau: 'icons/shop/BTNvatpham_18.png',
  mat_da_su_tinh: 'icons/shop/BTNvatpham_164.png',
  mat_tang_kiem_lenh: 'icons/shop/BTNvatpham_176.png',
  mat_linh_chu_to: 'icons/lifeskill/BTNnguyenlieu_to1.png',
  gem_hong_2: 'icons/shop/daquy1_2.png',
  gem_lam_2: 'icons/shop/daquy4_2.png',
  gem_luc_1: 'icons/shop/daquy2_1.png',
  gem_hoang_1: 'icons/shop/daquy3_1.png',
  arm_hao_hiep: 'icons/shop/TB_ao_3.png',
  arm_kim_ngoc: 'icons/shop/TB_ao_4.png',
  mount_xich_tho: 'icons/cosmetics/BTNicon_thucuoi7.png',
};

/** Chọn khoá icon (data/raw/icons/items/<khoá>.png) ưu tiên icon chuẩn riêng từng vật phẩm VLKT. */
export function iconKindFor(item) {
  const icons = getExtractedIcons();
  if (item.id && icons[item.id]) return item.id;

  if (item.isConsumable) return item.restoreMp && !item.restoreHp ? 'potion_mp' : 'potion_hp';
  if (item.isGem) return item.baseModifiers?.[0]?.stat === 'NoiKich' ? 'gem_blue' : 'gem_red';
  switch (item.slot) {
    case 'Weapon': return 'weapon';
    case 'Armor': return 'armor';
    case 'Helm': return 'helm';
    case 'Pants': return 'pants';
    case 'Ring1': case 'Ring2': return 'ring';
    case 'KimXaCloak': return 'cloak';
    case 'KimXaBoots': return 'boots';
    case 'KimXaBadge': return 'badge';
    case 'Mount': return 'mount';
    case 'Book': return 'book';
    default: return String(item.id).startsWith('mat_') ? 'material' : 'generic';
  }
}

export const iconPathFor = (item) =>
  ORIGINAL_ICONS[item.id]
    ?? (typeof item.iconPath === 'string' && item.iconPath.length > 0 ? item.iconPath : null)
    ?? `icons/items/${iconKindFor(item)}.png`;

/** Chọn model 3D rơi đất chuẩn VLKT v2.396 (data/raw/models/...) theo đúng chủng loại và chiều cao chuẩn trong map. */
export function dropModelFor(item) {
  if (item.isConsumable) {
    if (item.restoreMp && !item.restoreHp) {
      return { dropModelPath: 'war3mapImported/Item_PotionBlue.glb', dropModelScale: 0.45 };
    }
    return { dropModelPath: 'war3mapImported/Item_PotionGreen.glb', dropModelScale: 0.45 };
  }
  if (item.isGem) {
    return { dropModelPath: 'war3mapImported/Item_ruongvatpham.glb', dropModelScale: 0.85 };
  }
  switch (item.slot) {
    case 'Weapon':
    case 'Armor':
    case 'Helm':
    case 'Pants':
    case 'Ring1':
    case 'Ring2':
    case 'KimXaCloak':
    case 'KimXaBoots':
    case 'KimXaBadge':
      return { dropModelPath: 'war3mapImported/Item_trangbi.glb', dropModelScale: 1.0 };
    case 'Mount':
      return { dropModelPath: 'war3mapImported/Item_trunglinhthu.glb', dropModelScale: 0.42 };
    case 'Book':
      return { dropModelPath: 'war3mapImported/Item_yeuquyet.glb', dropModelScale: 0.42 };
    default:
      return { dropModelPath: 'war3mapImported/Item_ruongvatpham.glb', dropModelScale: 0.85 };
  }
}
