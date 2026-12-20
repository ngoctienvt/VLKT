import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const names=['war3map.w3e','war3map.w3i','war3map.doo','war3mapUnits.doo','war3map.wpm','war3map.shd','war3map.j','war3map.lua','war3map.w3r','war3map.w3u','war3map.w3d','war3map.wts','war3mapMap.blp','(listfile)','war3map.imp'];
for(const n of names){try{const f=mpq.openFile(n);const d=f.read();f.close();console.log(n,d.length);if(['war3map.w3e','war3map.w3i','(listfile)','war3map.imp'].includes(n)){(await import('fs')).writeFileSync('out_'+n.replace(/[()]/g,''),d)}}catch(e){console.log(n,'ERR',e.message)}}
mpq.close();
