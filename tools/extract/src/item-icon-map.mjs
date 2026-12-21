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
  typeof item.iconPath === 'string' && item.iconPath.length > 0
    ? item.iconPath
    : `icons/items/${iconKindFor(item)}.png`;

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
