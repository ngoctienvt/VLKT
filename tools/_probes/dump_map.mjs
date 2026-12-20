import { FS, MPQ } from '@wowserhq/stormjs';
import fs from 'fs'; import path from 'path';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const out=(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map';
const rd=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
// listfile
const lf=rd('(listfile)'); let names=lf?lf.toString('latin1').split(/\r?\n/).filter(Boolean):[];
console.log('listfile entries',names.length);
const extra=['war3map.w3e','war3map.w3i','war3map.doo','war3map.j','war3map.wts','war3map.w3u','war3map.w3t','war3map.w3a','war3map.w3b','war3map.w3d','war3map.w3q','war3map.w3h','war3mapMap.blp','war3map.imp','war3map.w3r','war3map.w3c','war3map.shd','war3map.wpm','war3map.mmp'];
const want=new Set([...extra]);
for(const n of names){ if(/\.(slk|txt|j|w3[a-z]|doo|wts|blp|mmp)$/i.test(n) && !/\.(blp)$/i.test(n)) want.add(n); }
let ok=0;
for(const n of want){const d=rd(n); if(!d) continue; const p=path.join(out,n.replace(/\\/g,'/')); fs.mkdirSync(path.dirname(p),{recursive:true}); fs.writeFileSync(p,d); ok++;}
console.log('dumped',ok);
// stats on mdx/blp
const kinds={}; for(const n of names){const e=path.extname(n).toLowerCase();kinds[e]=(kinds[e]||0)+1} console.log(kinds);
fs.writeFileSync(out+'/_names.txt',names.join('\n'));
mpq.close();
