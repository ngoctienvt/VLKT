import { FS, MPQ } from '@wowserhq/stormjs';
import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const tryRead=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
for(const n of ['war3mapSkin.w3d','war3map.w3b','war3mapSkin.w3b','war3mapSkin.w3u','war3mapExtra.txt','war3map.w3a','war3map.w3t','war3map.w3h','war3map.w3q','war3mapSkin.txt','war3mapMisc.txt','war3map.wct','war3map.wtg','war3mapPreview.tga','TerrainArt\\Lordaeron\\Lords_Grass.blp','ReplaceableTextures\\Cliff\\Cliff0.blp','TerrainArt\\Terrain.slk','Doodads\\Doodads.slk'])console.log(n,tryRead(n)?.length??'-');
const w3i=tryRead('war3map.w3i');console.log('w3i ver',w3i.readInt32LE(0),'saves',w3i.readInt32LE(4),'editor',w3i.readInt32LE(8), w3i.toString('latin1',12,80).replace(/\0/g,'|'));
fs.writeFileSync('minimap.blp',tryRead('war3mapMap.blp'));
const j=tryRead('war3map.j').toString('latin1');
const paths=new Set();for(const m of j.matchAll(/"([^"\n]{1,200}?\.(?:mdx|mdl|blp|tga|mp3|wav))"/gi))paths.add(m[1].replace(/\\\\/g,'\\'));
let found=0,miss=[];const exts={};
for(const p of paths){let q=p.replace(/\.mdl$/i,'.mdx');const ok=tryRead(q);const e=q.split('.').pop().toLowerCase();exts[e]=exts[e]||[0,0];exts[e][1]++;if(ok){found++;exts[e][0]++}else miss.push(q)}
console.log('paths in .j',paths.size,'found in w3x',found,exts);console.log('missing sample',miss.slice(0,15));
fs.writeFileSync('j-paths.txt',[...paths].join('\n'));
mpq.close();
