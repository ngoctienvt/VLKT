import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const tryRead=n=>{try{const f=mpq.openFile(n);const d=f.read();f.close();return Buffer.from(d)}catch{return null}};
console.log('w3d',tryRead('war3map.w3d')?.length??'-','skin w3d',tryRead('war3mapSkin.w3d')?.length??'-','w3b',tryRead('war3map.w3b')?.length??'-');
const slk=tryRead('Doodads\\Doodads.slk').toString('latin1');
// crude SLK: collect cells per row
const rows={};let y=0;const hdr={};
for(const line of slk.split(/\r?\n/)){if(!line.startsWith('C;'))continue;const f=line.split(';');let x;for(const p of f){if(p[0]==='X')x=+p.slice(1);if(p[0]==='Y')y=+p.slice(1)}const k=f.find(p=>p[0]==='K');if(!k)continue;const v=k.slice(1).replace(/^"|"$/g,'');(rows[y]??={})[x]=v}
const head=rows[1];const col=n=>+Object.keys(head).find(k=>head[k]===n);
const idC=col('doodID'),fileC=col('file'),varC=col('numVar');
const map={};for(const r of Object.values(rows))map[r[idC]]=[r[fileC],r[varC]];
console.log('slk rows',Object.keys(rows).length,'cols',Object.values(head).slice(0,40).join(','));
for(const id of ['D008','D00H','D016','D009','D015','D00Z','D05E','LRrk','ARrk','GSp0'])console.log(id,map[id]);
// check model availability for D0xx
let ok=0,tot=0;for(const [id,[f,v]] of Object.entries(map)){if(!/^D0/.test(id)||!f)continue;tot++;const p=f.replace(/\.mdl$/i,'')+(/\.md[xl]$/i.test(f)?'':'')+'.mdx';const p2=f.replace(/\.md[lx]$/i,'')+'.mdx';const p3=f.replace(/\.md[lx]$/i,'')+'0.mdx';if(tryRead(p2)||tryRead(p3))ok++}
console.log('custom D0 doodads with model found',ok,'/',tot);
mpq.close();
