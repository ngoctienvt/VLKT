import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const rd=n=>{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)};
// w3e
let b=rd('war3map.w3e'),o=0;const s4=()=>{const r=b.toString('latin1',o,o+4);o+=4;return r},i32=()=>{const r=b.readInt32LE(o);o+=4;return r};
const magic=s4(),ver=i32(),tileset=b.toString('latin1',o,o+1);o++;const custom=i32();
const nt=i32();const tiles=[];for(let i=0;i<nt;i++)tiles.push(s4());
const nc=i32();const cliffs=[];for(let i=0;i<nc;i++)cliffs.push(s4());
const w=i32(),h=i32();const cx=b.readFloatLE(o),cy=b.readFloatLE(o+4);o+=8;
console.log({magic,ver,tileset,custom,tiles,cliffs,w,h,cx,cy,remaining:b.length-o,perCorner:(b.length-o)/(w*h)});
// doo
b=rd('war3map.doo');o=0;console.log('doo',s4(),i32(),i32(),'count',i32());
// stats of doodad types
o=16;const cnt=b.readInt32LE(12);const types={};const dv=b.readInt32LE(4);
for(let i=0;i<cnt&&o<b.length;i++){const id=b.toString('latin1',o,o+4);types[id]=(types[id]||0)+1;o+=4+4+12+4+12+1+1;if(dv>=8)o+=4;/* items */ const ns=b.readInt32LE(o);o+=4;for(let k=0;k<ns;k++){const ni=b.readInt32LE(o);o+=4+ni*8;} o+=4;}
const top=Object.entries(types).sort((a,c)=>c[1]-a[1]);console.log('doodad types',top.length,top.slice(0,25), 'parsedEnd',o,b.length);
mpq.close();
