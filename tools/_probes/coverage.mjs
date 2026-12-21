import { FS, MPQ } from '@wowserhq/stormjs';
import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const rd=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
const casc=new Set(fs.readFileSync('w3-list.txt','latin1').split(/\r?\n/).map(s=>s.toLowerCase()));
const pref=['war3.w3mod:','war3.w3mod:_locales\\enus.w3mod:','war3.w3mod:_deprecated.w3mod:'];
const inCasc=p=>pref.some(x=>casc.has(x+p.toLowerCase()));
const slkCol=(buf,colName)=>{const rows={};let y=0;for(const line of buf.toString('latin1').split(/\r?\n/)){if(!line.startsWith('C;'))continue;const f=line.split(';');let x;for(const p of f){if(p[0]==='X')x=+p.slice(1);if(p[0]==='Y')y=+p.slice(1)}const k=f.find(p=>p[0]==='K');if(!k)continue;(rows[y]??={})[x]=k.slice(1).replace(/^"|"$/g,'')}
 const h=rows[1];const c=+Object.keys(h).find(k=>h[k]===colName);return Object.values(rows).slice(1).map(r=>r[c]).filter(Boolean)};
const norm=p=>p.replace(/\.md[lx]$/i,'')+'.mdx';
function check(label,paths,alt){const st={w3x:0,casc:0,miss:0};const miss=[];for(const p0 of new Set(paths)){const cands=alt?alt(p0):[p0];if(cands.some(rd))st.w3x++;else if(cands.some(inCasc))st.casc++;else{st.miss++;miss.push(p0)}}console.log(label,st,miss.slice(0,6));globalThis.M=(globalThis.M||{});M[label]=miss}
// doodads used on map
const doo=rd('war3map.doo');const used=new Set();let o=16;const cnt=doo.readInt32LE(12);for(let i=0;i<cnt;i++){used.add(doo.toString('latin1',o,o+4));o+=42;const ns=doo.readInt32LE(o);o+=4;for(let k=0;k<ns;k++){const ni=doo.readInt32LE(o);o+=4+ni*8}o+=4}
const dslk=rd('Doodads\\Doodads.slk').toString('latin1');
// map id->file,numVar
const rows={};let y=0;for(const line of dslk.split(/\r?\n/)){if(!line.startsWith('C;'))continue;const f=line.split(';');let x;for(const p of f){if(p[0]==='X')x=+p.slice(1);if(p[0]==='Y')y=+p.slice(1)}const k=f.find(p=>p[0]==='K');if(!k)continue;(rows[y]??={})[x]=k.slice(1).replace(/^"|"$/g,'')}
const h=rows[1];const ci=n=>+Object.keys(h).find(k=>h[k]===n);const byId={};for(const r of Object.values(rows))byId[r[ci('doodID')]]=[r[ci('file')],+r[ci('numVar')]||1];
const dpaths=[];for(const id of used){const d=byId[id];if(!d||!d[0])continue;dpaths.push(d[0]+'|'+d[1])}
check('doodads used',dpaths,s=>{const [f,n]=s.split('|');const b=f.replace(/\.md[lx]$/i,'');return n>1?[b+'0.mdx',b+'.mdx']:[b+'.mdx',b+'0.mdx']});
const ui=rd('Units\\UnitUI.slk');check('unit models',slkCol(ui,'file').filter(s=>s!=='_'),p=>[norm(p)]);
const j=rd('war3map.j').toString('latin1');const jp=[...j.matchAll(/"([^"\n]{1,200}?\.(?:mdx|mdl|blp|tga))"/gi)].map(m=>m[1].replace(/\\\\/g,'\\'));check('script assets',jp,p=>[/\.md[lx]$/i.test(p)?norm(p):p]);
// terrain tiles via CASC Terrain.slk names
const tiles=['Ldrt','Ldro','Ldrg','Lrok','Lgrs','Lgrd','Wsng','Wrok','Lrok','cBc2','Zsan','cAc1','Adrg','cVc2','cIc1','Qstp','Fdrg','cIc2','Zdrg','Idki'];
console.log('tile check: TerrainArt dirs in CASC', [...casc].filter(s=>s.includes('terrainart\\')&&s.endsWith('.blp')).length);
console.log('cliff models', [...casc].filter(s=>/doodads\\terrain\\cliffs\\/.test(s)).length, 'cliff textures',[...casc].filter(s=>/replaceabletextures\\cliff\\cliff[01]\.blp/.test(s)).length);
mpq.close();
const dp=new Set(fs.readdirSync((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/VLKT23_Data_Pack/VLKT_Data').map(s=>'vlkt_data\\'+s.toLowerCase()));
for(const [k,v] of Object.entries(M)){const inPack=v.filter(p=>dp.has(p.toLowerCase().split('|')[0]));console.log(k,'missing',v.length,'of which in data pack',inPack.length,'rest sample',v.filter(p=>!dp.has(p.toLowerCase().split('|')[0])).slice(0,8))}
