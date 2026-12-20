/**
 * Thêm vật phẩm "Hồi Sinh Đan" (hồi sinh tại chỗ khi trọng thương) vào game/Content mà không chạy lại cả chuỗi sinh nội dung
 * (generate-content.mjs ghi đè các bước bind-real-skills về sau). Chạy lặp lại an toàn: không thêm trùng.
 * Dòng tương ứng cũng đã có trong generate-content.mjs để lần sinh lại từ đầu vẫn có vật phẩm này.
 */
import fs from 'fs';
import path from 'path';
import { iconPathFor } from './item-icon-map.mjs';

const CONTENT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/game/Content';
const read = f => JSON.parse(fs.readFileSync(path.join(CONTENT_DIR, f), 'utf8'));
const write = (f, d) => fs.writeFileSync(path.join(CONTENT_DIR, f), JSON.stringify(d, null, 2), 'utf8');

const item = { id: 'hoi_sinh_dan', name: 'Hồi Sinh Đan', description: 'Dùng khi trọng thương để hồi sinh ngay tại chỗ với đầy sinh lực và nội lực.', slot: 'None', rarity: 'Blue', isConsumable: false, buyPriceSilver: 500, sellPriceSilver: 100 };
const items = read('items.json');
if (!items.some(i => i.id === item.id)) { items.push({ ...item, iconPath: iconPathFor(item) }); write('items.json', items); console.log('đã thêm vật phẩm', item.id); }

const npcs = read('npcs.json');
const shop = npcs.find(n => n.id === 'npc_tiem_duoc');
if (shop && !shop.shopItemIds.includes(item.id)) { shop.shopItemIds.splice(2, 0, item.id); write('npcs.json', npcs); console.log('đã thêm vào tiệm dược'); }
