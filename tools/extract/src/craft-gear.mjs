import assert from 'node:assert/strict';

// zoJ / zok: only the first five affix fields are applied. Values are unenhanced.
export function craftGear(source,abilities,names){
  const armor=abilities.RYb9.tip.split(',');
  const gear=[];
  const number=x=>Number(x.replace('$','0x'));
  for(const [,text] of source.matchAll(/^call zpa\(((?:3\d|4[01]),[^)]*)\)/gm)){
    const r=text.split(','), code=100*number(r[0])+number(r[1]);
    const slot=({ob:'Helm',oN:'Armor',op:'Pants'})[r[2]]??'Weapon';
    const name=(slot==='Weapon'?names:armor)[number(r[12])-1];
    const req=number(r[4]), g=number(r[5]);
    assert(name && g===2 && r[3]==='0',text);
    const l=g+(req<=100?Math.floor(req/10):10+(req-100)*3);
    const p=2*g+l, a=10*g+4*l+6, c=5*g+3*l+6, h=50*g+25*l;
    const stats={EF:['NoiKich',40*g+20*l],E6:['ChinhXac',h],ED:['NeTranh',h],ES:['BaoKich',c],
      E8:['PhongThuBaoKich',c],E7:['StBaoKichPct',p+5],EV:['GiamStBaoKichPct',3*g+l+6],
      Bf:['TocDanh',8*g+2*l],oh:['TocChay',8*g+2*l+30],EL:['MaxHp',600*g+400*l],
      B1:['MaxMp',300*g+150*l],BU:['MaxHpPct',p+3],BA:['MaxMpPct',p+3],Ot:['DocSat',400*g+200*l],
      Bu:['TocDoXuatChieuPct',p+8],os:['TrapSpeedPct',p+8],oj:['TiLePhatDongPhuPct',4*g],
      Bt:['HieuLucThuocPct',5*g+l+8],oe:['AttackBuffDurationPct',5*g+l+8],X6:['DefenseBuffDurationPct',5*g+l+8],
      EE:['WoundDurationReducePct',p+8],Em:['RootDurationReducePct',p+8],EB:['StunDurationReducePct',p+8],
      Oz:['HpRegenPct',6*g+l+8],OL:['MpRegenPct',6*g+l+8],oT:['SucManh',a],BH:['ThanPhap',a],
      o5:['NoiCong',a],oW:['GanCot',a],E2:['NoiPhong',p+2],EH:['NgoaiPhong',p+2],
      XV:['TangStNoiPct',p+6],X8:['TangStNgoaiPct',p+6]};
    const baseModifiers=[];
    function add(stat,n,source='equip'){
      const isPercent=stat.endsWith('Pct');
      baseModifiers.push({source,stat,value:isPercent?n/100:n,isPercent});
    }
    if(slot==='Weapon')for(const key of ['NgoaiCong','NoiKich'])add(key,100*g+50*l,'weapon-base');
    else for(const key of ['NgoaiPhong','NoiPhong'])add(key,p+3,'armor-base');
    for(const key of new Set(r.slice(6,11))){
      if(key==='0')continue;
      assert(stats[key],text);
      add(...stats[key]);
      if(key==='XV'||key==='X8')add(key==='XV'?'TakeExtraNoiPct':'TakeExtraNgoaiPct',Math.floor((p+6)/2));
    }
    gear.push({id:`map_equip_${code}`,name,slot,rarity:'Green',maxSockets:2,reqLevel:req<=100?req:1,
      reqChuyenSinh:Math.max(0,req-100),baseModifiers});
  }
  assert.equal(gear.length,844);
  return gear;
}
