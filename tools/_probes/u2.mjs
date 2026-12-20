import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const f=mpq.openFile('war3map.j');const j=Buffer.from(f.read()).toString('latin1');f.close();
const ms=[...j.matchAll(/CreateUnit\w*\(([^\n]{0,120})/g)].map(m=>m[1]);console.log(ms.slice(0,6));
const lit=ms.filter(s=>/^[^,]+,\s*(\d+|'\w{4}'|\$[0-9A-F]+)\s*,\s*-?[\d.]+\s*,\s*-?[\d.]+/.test(s)).length;console.log('literal-coord spawns',lit,'of',ms.length);
mpq.close();
