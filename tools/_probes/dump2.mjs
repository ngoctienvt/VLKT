import { FS, MPQ } from '@wowserhq/stormjs';
import fs from 'fs'; import path from 'path';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const out=(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map';
const rd=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
const cand=[];
for(const d of ['Units','Doodads','UI','Splats','TerrainArt','ReplaceableTextures\\TeamColor'])for(const f of ['UnitData.slk','UnitUI.slk','UnitBalance.slk','unitAbilities.slk','UnitWeapons.slk','ItemData.slk','AbilityData.slk','DestructableData.slk','Doodads.slk','Destructabledata.slk','CampaignUnitStrings.txt','CampaignUnitFunc.txt','CampaignAbilityStrings.txt','CampaignAbilityFunc.txt','CommonAbilityStrings.txt','CommonAbilityFunc.txt','ItemStrings.txt','ItemFunc.txt','HumanUnitFunc.txt','NeutralUnitFunc.txt','NeutralUnitStrings.txt','OrcUnitFunc.txt','UndeadUnitFunc.txt','NightElfUnitFunc.txt','HumanUnitStrings.txt','NeutralAbilityFunc.txt','NeutralAbilityStrings.txt','UnitMetaData.slk','AbilityMetaData.slk','UpgradeData.slk','UnitAbilities.slk','UnitUI.slk','ItemFunc.txt','CampaignItemFunc.txt','CampaignItemStrings.txt','ItemData.slk','AbilityBuffData.slk','UnitSkinData.slk','AbilitySkinData.slk','DoodadSkins.slk','Terrain.slk','CliffTypes.slk','TerrainArt\\Terrain.slk','TerrainArt\\CliffTypes.slk','TerrainArt\\Water.slk','Water.slk','LightningData.slk','SplatData.slk','Splats\\SplatData.slk','UberSplatData.slk','Splats\\UberSplatData.slk','ItemStrings.txt'])cand.push(d+'\\'+f);
cand.push('war3map.wts','war3map.w3u','war3map.w3t','war3map.w3a','war3map.w3b','war3map.w3d','war3map.w3q','war3map.w3h','war3map.imp','war3mapSkin.txt','war3map.w3s','war3mapMisc.txt','war3map.w3c','war3map.w3r','war3mapExtra.txt','war3mapUnits.doo','war3map.wtg','war3map.wct','war3map.lua','war3map.w3o','war3mapMap.tga','war3map.w3f');
let ok=0;const log=[];
for(const n of new Set(cand)){const d=rd(n); if(!d) continue; const p=path.join(out,n.replace(/\\/g,'/')); fs.mkdirSync(path.dirname(p),{recursive:true}); fs.writeFileSync(p,d); ok++;log.push(n+' '+d.length)}
console.log(log.join('\n'));
mpq.close();
