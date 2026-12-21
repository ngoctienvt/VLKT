import { FS, MPQ } from '@wowserhq/stormjs';import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const rd=n=>{const f=mpq.openFile(n);const d=Buffer.from(f.read());f.close();return d};
const j=rd('war3map.j').toString('latin1');
const natives=new Set([...fs.readFileSync('common.j','latin1').matchAll(/native\s+(\w+)/g)].map(m=>m[1]));
const bj=new Set([...fs.readFileSync('blizzard.j','latin1').matchAll(/^function\s+(\w+)/gm)].map(m=>m[1]));
const calls={};for(const m of j.matchAll(/\b([A-Za-z_]\w*)\s*\(/g))calls[m[1]]=(calls[m[1]]||0)+1;
const usedN=Object.keys(calls).filter(k=>natives.has(k)),usedB=Object.keys(calls).filter(k=>bj.has(k));
console.log('natives total',natives.size,'used',usedN.length,'BJ used',usedB.length,'map functions',(j.match(/^function\s/gm)||[]).length,'lines',j.split('\n').length,'triggers',(j.match(/CreateTrigger\(/g)||[]).length);
const ab=rd('Units\\AbilityData.slk').toString('latin1');const rows={};let y=0;for(const l of ab.split(/\r?\n/)){if(!l.startsWith('C;'))continue;const f=l.split(';');let x;for(const p of f){if(p[0]==='X')x=+p.slice(1);if(p[0]==='Y')y=+p.slice(1)}const k=f.find(p=>p[0]==='K');if(!k)continue;(rows[y]??={})[x]=k.slice(1).replace(/^"|"$/g,'')}
const h=rows[1];const ci=n=>+Object.keys(h).find(k=>h[k]===n);const codes={};for(const r of Object.values(rows).slice(1)){const c=r[ci('code')];if(c)codes[c]=(codes[c]||0)+1}
console.log('abilities',Object.keys(rows).length-1,'distinct base ability codes',Object.keys(codes).length);
mpq.close();
