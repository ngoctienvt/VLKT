// Hai chỗ mô tả chuyển sinh khác map gốc.
// Bản Godot không có giới hạn chuyển sinh theo trận: phổ luôn rơi, nên bỏ câu cảnh báo đó của map gốc.
import assert from 'node:assert/strict';

const capLine=/\n+\[color=#[0-9a-f]{6}\]\(Thái Dịch Hỗn Nguyên Công Phổ không rơi ra khi trò chơi chưa mở giới hạn chuyển sinh \d+\)\[\/color\]/;

export function removeRebirthCapTexts(npc){
  const slots=Object.values(npc.shopSlots).filter(slot=>slot.rebirthTier>0);
  assert.equal(slots.length,12);
  for(const slot of slots){
    assert.match(slot.tooltipBbcode,capLine,`Thiếu câu giới hạn ở slot ${slot.id}`);
    slot.tooltipBbcode=slot.tooltipBbcode.replace(capLine,'');
  }
  // Đổi hướng chuyển sinh miễn phí (người chơi yêu cầu), nên mô tả và giá không còn 100 vàng.
  const pathCost='Sau khi chuyển sinh có thể sử dụng [color=#ffff00]100 vàng[/color] để thay đổi hướng chuyển sinh';
  for(const id of [395,396,397,398]){
    const slot=npc.shopSlots[id];
    assert(slot.tooltipBbcode.includes(pathCost),`Thiếu câu phí đổi hướng ở slot ${id}`);
    slot.tooltipBbcode=slot.tooltipBbcode.replace(pathCost,'Có thể đổi hướng chuyển sinh bất cứ lúc nào, không tốn vàng');
    slot.priceGold=0;
  }
  assert(!JSON.stringify(npc).includes('mở giới hạn chuyển sinh'),'Còn sót câu giới hạn chuyển sinh');
}
