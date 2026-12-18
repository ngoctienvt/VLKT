import assert from 'node:assert/strict';

const stats = new Map(Object.entries({
  'Bạo kích':'BaoKich','Sát thương bạo kích':'StBaoKichPct','Tốc độ xuất chiêu':'TocDoXuatChieuPct',
  'Chính xác':'ChinhXac','Độc sát gây ra':'TiLeDocSatPct','Sát thương':'PhaDichPct',
  'Phòng thủ bạo kích':'PhongThuBaoKich','Chịu sát thương bạo kích':'GiamStBaoKichPct',
  'Sát thương phải chịu':'GiamStPhaiChiuPct','Né tránh':'NeTranh','Kháng độc':'KhangDocPct',
  'Hiệu lực thuốc':'HieuLucThuocPct','Thời gian bị trạng thái xấu':'ControlDurationReducePct',
  'Tất cả thuộc tính':['SucManh','NoiCong','ThanPhap','GanCot']
}));

// Keep the old ID for the first variant. A name is not a unique equipment key.
export function buildRings(slots,items){
  const rings=[];
  for(const first of [99,460,463]){
    const base=items.get(slots[first].outputItemId);
    for(let i=first;i<first+3;i++){
      const slot=slots[i];
      const id=i===first?base.id:`ring_slot_${i}`;
      const text=slot.tooltipBbcode.replace(/\[.*?\]/g,'').split('Loại: nhẫn').at(1);
      const rows=[...text.matchAll(/^- (.+?) [+-] (\d+)(%?)/gm)];
      assert.equal(rows.length,4,`ring ${i}`);
      const baseModifiers=rows.flatMap(([,label,value,pct])=>{
        assert(stats.has(label),label);
        return [stats.get(label)].flat().map(stat=>({source:`shop:${i}`,stat,value:Number(value)/(pct?100:1),isPercent:!!pct}));
      });
      rings.push({...base,id,name:slot.title.replace(/^Chế Tạo /,''),slot:'Ring1',maxSockets:2,
        description:text.trim(),reqChuyenSinh:slot.reqChuyenSinh,baseModifiers,iconPath:slot.iconPath||base.iconPath});
      slot.outputItemId=id;
    }
  }
  // zXq selects the first eligible ring, not all three ingredients.
  for(let i=460;i<=465;i++)slots[i].eligibleRingIds=rings.map(r=>r.id);
  return rings;
}
