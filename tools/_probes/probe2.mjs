import { FS, MPQ } from '@wowserhq/stormjs';import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const rd=n=>{try{const f=mpq.openFile(n);const d=Buffer.from(f.read());f.close();return d}catch{return null}};
const j=rd('war3map.j').toString('latin1');const L=j.split(/\r?\n/);
// 1. GetLocalPlayer blocks: collect natives called inside if-blocks guarded by GetLocalPlayer
const calls={};let blocks=0;
for(let i=0;i<L.length;i++){if(!/^\s*if\b.*GetLocalPlayer\(\)/.test(L[i]))continue;blocks++;let d=1;for(let k=i+1;k<L.length&&d>0;k++){if(/^\s*if\b/.test(L[k]))d++;if(/^\s*endif\b/.test(L[k])){d--;continue}for(const m of L[k].matchAll(/\b([A-Z]\w+)\s*\(/g))calls[m[1]]=(calls[m[1]]||0)+1}}
const lp=j.match(/\w+\s*=\s*GetLocalPlayer\(\)/g)||[];
console.log('if-GetLocalPlayer blocks',blocks,'assigned to var',lp.length);console.log(Object.entries(calls).sort((a,b)=>b[1]-a[1]).slice(0,40).map(e=>e.join(':')).join(' '));
// 2. save/load
for(const m of j.matchAll(/(Preload\w*|InitGameCache|SaveGameCache)\(([^\n]{0,90})/g))console.log('SAVE',m[1],m[2]);
// 3. toc/fdf
const tocs=[...j.matchAll(/"([^"]+\.(?:toc|fdf))"/gi)].map(m=>m[1].replace(/\\\\/g,'\\'));console.log('toc/fdf',tocs,tocs.map(t=>!!rd(t)));
const toc=tocs.find(t=>/toc$/i.test(t));if(toc&&rd(toc)){const lst=rd(toc).toString('latin1').split(/\r?\n/).filter(Boolean);console.log('toc lists',lst.length,lst.map(x=>x+':'+!!rd(x)).slice(0,10))}
mpq.close();
