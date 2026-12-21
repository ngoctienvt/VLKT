import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const tryRead=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
for(const n of ['Units\\UnitData.slk','Units\\UnitUI.slk','Units\\UnitBalance.slk','Units\\unitAbilities.slk','Units\\UnitWeapons.slk','Units\\CampaignUnitStrings.txt','Units\\CampaignUnitFunc.txt','Units\\HumanUnitFunc.txt','Units\\NeutralUnitFunc.txt','Units\\ItemData.slk','Units\\AbilityData.slk','Units\\CommonAbilityStrings.txt'])console.log(n,tryRead(n)?.length??'-');
const j=tryRead('war3map.j').toString('latin1');
const c=r=>(j.match(r)||[]).length;
console.log('CreateUnit',c(/CreateUnit\w*\s*\(/g),'CreateUnitAtLoc',c(/CreateUnitAtLoc/g),'unique unit ids in CreateUnit',new Set([...j.matchAll(/CreateUnit\w*\([^,]+,\s*'(\w{4})'/g)].map(m=>m[1])).size);
const ui=tryRead('Units\\UnitUI.slk');
if(ui){const s=ui.toString('latin1');const ids=new Set([...s.matchAll(/K"([a-zA-Z0-9]{4})"/g)].map(m=>m[1]));console.log('UnitUI ids',ids.size);
 const files=[...s.matchAll(/K"([^"]*war3mapImported[^"]*)"/gi)].map(m=>m[1]);let ok=0;for(const f of files){const p=f.replace(/\.md[lx]$/i,'')+'.mdx';if(tryRead(p))ok++}console.log('UnitUI imported models',files.length,'found',ok);}
mpq.close();
