import assert from 'node:assert/strict';

// zpa stores a group and an offset. zbu preserves that offset across tiers.
export function buildTierGear(source,abilities,names,slots){
  const gear=[], armor=abilities.RYb9.tip.split(',');
  const groups=[67,68,69,85];
  for(const [,line] of source.matchAll(/^call zpa\(((?:10|51|80|67|68|69|85|52|88|89),[^)]*)\)/gm)){
    const row=line.split(',');
    const group=+row[0], index=+row[1], grade=+row[5], kk=Number(row[4].replace('$','0x')), cs=Math.max(0,kk-100);
    const quest=[10,51,80].includes(group);
    const slot=({ob:'Helm',oN:'Armor',op:'Pants',of:'Ring1',ou:'Ring2'})[row[2]]??'Weapon';
    assert.equal(slot==='Weapon',index>(group===10?5:10));
    const name=(slot==='Weapon'?names:armor)[Number(row[12].replace('$','0x'))-1];
    const jewel=[52,88,89].includes(group);
    const shop=quest?null:jewel?slots[82+index]:slots[index<=25?465+index:[632,633,735,736][index-26]];
    assert(name && (quest || (shop && cs>0)),line);
    const id=`map_equip_${100*group+index}`;
    if(group===67){assert.equal(shop.title,name);shop.outputItemId=id;}
    const level=(kk<=100?Math.floor(kk/10):10+cs*3)+grade, power=2*grade+level, attr=10*grade+4*level+6;
    const attack=40*grade+20*level, crit=5*grade+3*level+6;
    const stats={B1:['MaxMp',300*grade+150*level],ED:['NeTranh',50*grade+25*level],
      Bf:['TocDanh',8*grade+2*level],EV:['GiamStBaoKichPct',3*grade+level+6],BA:['MaxMpPct',power+3],
      cn:['PhaDichPct',5+3*grade],oj:['TiLePhatDongPhuPct',4*grade],Bt:['HieuLucThuocPct',5*grade+level+8],
      oe:['AttackBuffDurationPct',5*grade+level+8],X6:['DefenseBuffDurationPct',5*grade+level+8],
      EE:['WoundDurationReducePct',power+8],Em:['RootDurationReducePct',power+8],
      OO:['TiLeDocSatPct',power+8],oQ:['KhangDocPct',power+3],EB:['StunDurationReducePct',power+8],
      Ed:['SlowDurationReducePct',power+8],X7:['MayMan',33],Xz:['ControlRateReducePct',grade+level+3],
      XD:['SucManh NoiCong ThanPhap GanCot',7*grade+2*level+3],OH:['ControlDurationReducePct',power+3],
      Bu:['TocDoXuatChieuPct',power+8],BU:['MaxHpPct',power+3],Ei:['NgoaiCong NoiKich',attack],
      E6:['ChinhXac',50*grade+25*level],XL:['TangStNoiPct TangStNgoaiPct',power+2],EL:['MaxHp',600*grade+400*level],
      E8:['PhongThuBaoKich',crit],E7:['StBaoKichPct',power+5],oh:['TocChay',8*grade+2*level+30],
      BH:['ThanPhap',attr],oW:['GanCot',attr],ES:['BaoKich',crit],Ot:['DocSat',400*grade+200*level],
      oT:['SucManh',attr],o5:['NoiCong',attr],Bw:['TangStNoiPct',power+6],Bc:['TangStNgoaiPct',power+6],
      EF:['NoiKich',attack],Bi:['NgoaiCong',attack],XH:['NgoaiPhong NoiPhong',power+2],BJ:['GiamStPhaiChiuPct',grade+level+2]};
    const baseModifiers=[];
    function add(source,keys,n){for(const stat of keys.split(' ')){
      const isPercent=stat.endsWith('Pct');
      baseModifiers.push({source,stat,value:isPercent?n/100:n,isPercent});
    }}
    if(slot==='Weapon')add('weapon-base','NgoaiCong NoiKich',100*grade+50*level);
    if(quest?index<=3:!jewel && index<=6)add('armor-base','NgoaiPhong NoiPhong',power+3);
    for(const key of row.slice(6,11))if(key!=='0')add('equip',...stats[key]);
    gear.push({id,name,slot,iconPath:quest?(id==='map_equip_1018'?'':`icons/quest/${100*group+index}.png`):shop.iconPath,reqChuyenSinh:cs,maxSockets:2,baseModifiers,
      rarity:quest?['Green','Blue','Purple','Gold'][grade-1]:jewel?(grade===4?'Gold':'Platinum'):['Purple','Gold','Platinum','Platinum'][groups.indexOf(group)]});
  }
  assert.equal(new Set(gear.map(g=>g.id)).size,163);
  const paths=[...source.matchAll(/set dr=zbu\(lk,\$(\w+),\$(\w+),\$(\w+)\)[\s\S]*?zok\(OG\+\$(\w+),KC,Cv,CP,/g)];
  assert.equal(paths.length,9);
  paths.forEach((match,i)=>{
    const [start,end,from,to]=match.slice(1).map(n=>parseInt(n,16));
    const slot=slots[i<6?491+i:744+i-6];
    assert(slot.pendingEquipmentOutput);
    slot.upgradeTargets={};
    for(let code=start;code<=end;code++){
      const input=`map_equip_${code}`,output=`map_equip_${to+code-from}`;
      assert(gear.some(g=>g.id===input)&&gear.some(g=>g.id===output));
      slot.upgradeTargets[input]=output;
    }
    slot.reqEquipmentName=['Thiên Nghĩa','Cửu Châu','Thông Thiên'][Math.floor(i/3)];
    slot.reqMaterials=slot.reqMaterials.filter(m=>m.itemId||m.resourceKey);
    assert.equal(slot.reqMaterials.length,7);
    delete slot.pendingEquipmentOutput;
  });
  return gear;
}

// crb5x passes QUHf's activated tooltip to zKp. The display name in slot 749 is stale.
export function bindJewelUpgrades(strings,slots,links){
  const commands=strings.split('[QUHf]')[1].split(/\r?\n\[/)[0].match(/^Unubertip=(.+)$/m)[1].split(',');
  const groups=[45,52,88,89];
  for(let i=0;i<3;i++){
    const slot=slots[749+i];
    const [action,tier,cost,from,to,material]=commands[slot.id-401].split('-').map(Number);
    assert.deepEqual([action,tier,cost,from,to],[66,i+1,slot.priceGold,groups[i],groups[i+1]]);
    const link=links.get(material);
    assert(link?.runtimeId);
    const [equipment,ingredient]=slot.reqMaterials;
    assert.equal(ingredient.qty,1);
    slot.tooltipBbcode=slot.tooltipBbcode.replace(ingredient.name,link.name);
    slot.reqMaterials=[{name:link.name,itemId:link.runtimeId,qty:1}];
    slot.reqEquipmentName=equipment.name;
    slot.upgradeTargets={};
    for(let offset=1;offset<=6;offset++){
      const input=from===45?slots[82+offset].outputItemId:`map_equip_${from*100+offset}`;
      slot.upgradeTargets[input]=`map_equip_${to*100+offset}`;
    }
    delete slot.pendingEquipmentOutput;
  }
}
