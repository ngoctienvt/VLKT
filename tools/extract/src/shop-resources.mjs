import assert from 'node:assert/strict';

// m3[1..5] maps each profession to its ordered list of gathering tiers.
export function bindShopResources(abilities,sects,links,jass){
  const meteorCosts=new Map();
  for(const [handler,first] of [['tPnqo',491],['okusn',494],['iXze',744]]){
    const body=jass.split(`function ${handler} takes nothing returns boolean`)[1]?.split('endfunction')[0];
    assert(body,handler);
    const costs=[...body.matchAll(/call SaveInteger\(la,z7w\(Xp,lk\),3,LoadInteger\(la,z7w\(Xp,lk\),3\)-(\d+)\)/g)];
    assert.equal(costs.length,3,handler);
    costs.forEach((m,i)=>meteorCosts.set(first+i,Number(m[1])));
  }
  const resources=new Map();
  for(const [,code] of jass.matchAll(/set m3\[\d+\]='(\w{4})'/g)){
    const names=abilities[code].tip.split(',').at(-1).split('\n').slice(1).map(s=>s.replace(/^- /,'').trim());
    assert.equal(names.length,10,code);
    names.forEach((name,i)=>resources.set(name,`${code}:${i+1}`));
  }
  assert.equal(resources.size,50);
  const branches=new Map(sects.flatMap(s=>s.branches.map(b=>[b.name,{sect:s.id,branch:b.id}])));
  return (slot,req,mat)=>{
    if(!mat)return false;
    const name=req.name;
    if(name==='Thiên Thạch Linh Thạch' && meteorCosts.has(slot.id)){
      assert.equal(mat.qty,meteorCosts.get(slot.id));
      mat.itemId='mat_thien_thach_tinh_thach';
      mat.name='Thiên Thạch Tinh Thạch';
      slot.tooltipBbcode=slot.tooltipBbcode.replace(name,mat.name);
      return true;
    }
    const remove=()=>slot.reqMaterials.splice(slot.reqMaterials.indexOf(mat),1);
    if(slot.id>=460 && slot.id<=465 && name==='Đông Phương Long Châu / Nhật Nguyệt Giới / Thiên Địa Giới'){
      slot.reqEquipmentName=name;remove();return true;
    }
    if(name==='Mảnh Long Châu'){
      const variants=slot.tooltipBbcode.replace(/\[.*?\]/g,'').match(/Mảnh Long Châu \([^)]+\)/g)??[];
      assert.equal(new Set(variants).size,6);
      const variant=variants.find(v=>!slot.reqMaterials.some(m=>m.name===v));
      const link=links.find(x=>x.name===variant);
      assert(link,`Missing fragment for ${slot.id}`);
      mat.name=link.name;mat.itemId=link.runtimeId;return true;
    }
    if(name==='Hắc Ô Kim' && slot.tooltipBbcode.includes('nguyên liệu chế tạo')){
      // Ring craft checks both mining and wood at tier 8, not Ô Kim Thạch (tier 3).
      assert.equal(resources.get('Hắc Ô Thạch'),'Eitn:8');
      assert.equal(req.qty,3);
      assert(slot.reqMaterials.some(m=>m.name==='Thiết Tuyến Mộc' && m.qty===3));
      assert(jass.includes('if LoadInteger(la,z7w(mU,lk),8)>=3 and LoadInteger(la,z7w(my,lk),8)>=3 then'));
      mat.resourceKey='Eitn:8';mat.itemId='';return true;
    }
    const branchName=name.replace(/^Thúy Yên /,'Thuý Yên ');
    if(branches.has(branchName)){
      const {sect,branch}=branches.get(branchName);
      Object.assign(slot,{requiredSect:sect,requiredBranch:branch,branchLabel:name});
      remove();return true;
    }
    if(name==='Ngũ Sắc Chi Tinh' && slot.pointType==='ngu_sac' && slot.pointCost===req.qty){
      remove();return true;
    }
    if(name==='Thảo Dược Quân Dụng' && slot.id>=684 && slot.id<=693){
      assert.equal(resources.get(slot.title),`KjFc:${slot.id-683}`);
      assert.equal(slot.priceSilver,500*(slot.id-683));
      Object.assign(slot,{resourceOutput:resources.get(slot.title),outputItemId:''});
      mat.resourceKey='military:3';mat.itemId='';return true;
    }
    if(resources.has(name) && slot.tooltipBbcode.includes('nguyên liệu chế tạo')){
      mat.resourceKey=resources.get(name);mat.itemId='';return true;
    }
    const category=slot.title.match(/^Nâng Cấp (Phòng Cụ|Trang Sức|Vũ Khí) /)?.[1];
    if(category && ['Cửu Châu Lệnh','Thông Thiên Lệnh','Huyết Sát Lệnh'].includes(name)){
      const link=links.find(x=>x.name===`${name} (${category})`);
      assert(link,`${name} ${category}`);
      mat.itemId=link.runtimeId;mat.name=link.name;return true;
    }
    return false;
  };
}
