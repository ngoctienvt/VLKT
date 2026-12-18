import assert from 'node:assert/strict';

export function bindKimXa(slots,links,items,enhancements,source){
  const values=fn=>[...source.split(`function ${fn} takes`)[1].split('endfunction')[0].matchAll(/^return (\$?\w+)/gm)]
    .map(m=>Number(m[1].replace('$','0x')));
  const gold=values('zzA'), counts=values('zz9');
  assert.equal(counts.length,9);
  const meteor=['mat_manh_thien_thach','mat_thien_thach','mat_thien_thach_tinh_thach'];
  const item=id=>links.get(id).runtimeId;
  for(let id=401;id<=418;id++){
    const slot=slots[id], convert=id>=410;
    const offset=id-(convert?410:401);
    const costs=counts.map((qty,i)=>{
      const materials={[item(i===8?484:127+i)]:1};
      if(!convert){
        materials[item(i===8?483:119+i)]=1;
        materials[meteor[i<2?0:i<5?1:2]]=qty;
      }
      return {gold:convert?30*(i+1):gold[i],materials,minTier:convert?i+1:i};
    });
    bind(slot,convert?'convert':'upgrade',offset%3,1+Math.floor(offset/3),costs);
  }
  for(const row of enhancements.upgrades){
    const costs=row.levels.map(x=>{
      const key=meteor.find(k=>items.get(k).name===x.materialName);
      assert(key,x.materialName);
      return {gold:x.upgradeLevel*row.goldCostPerUpgradeLevel,materials:{[key]:x.materialCount},minTier:x.requiredKimXaLevelMin};
    });
    assert.equal(costs.length,15);
    bind(slots[row.shopSlotId],'enhance',row.shopSlotId-741,0,costs);
  }
  function bind(slot,operation,part,school,costs){
    assert(slot.title.includes(['Áo Choàng','Huy Chương','Giày'][part]));
    for(const cost of costs){
      assert(cost.gold>0);
      for(const [id,n] of Object.entries(cost.materials))assert(items.has(id)&&n>0,id);
    }
    Object.assign(slot,{kimXa:{operation,part,school,costs},actionKind:'kim_xa',outputItemId:'',reqMaterials:[],priceGold:0,priceSilver:0});
  }
}
