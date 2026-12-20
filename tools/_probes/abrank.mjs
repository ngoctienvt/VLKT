import { FS, MPQ } from '@wowserhq/stormjs';import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const rd=n=>{const f=mpq.openFile(n);const d=Buffer.from(f.read());f.close();return d};
const slk=n=>{const rows={};let y=0;for(const l of rd(n).toString('latin1').split(/\r?\n/)){if(!l.startsWith('C;'))continue;const f=l.split(';');let x;for(const p of f){if(p[0]==='X')x=+p.slice(1);if(p[0]==='Y')y=+p.slice(1)}const k=f.find(p=>p[0]==='K');if(!k)continue;(rows[y]??={})[x]=k.slice(1).replace(/^"|"$/g,'')}const h=rows[1];return Object.values(rows).slice(1).map(r=>Object.fromEntries(Object.entries(h).map(([x,n])=>[n,r[x]])))};
const ab=slk('Units\\AbilityData.slk');const code={};for(const r of ab)code[r.alias]=r.code;
const w={};const add=(id,n=1)=>{const c=code[id];if(c)w[c]=(w[c]||0)+n};
for(const r of slk('Units\\unitAbilities.slk'))for(const a of [r.abilList,r.heroAbilList].join(',').split(','))if(a&&a!=='_')add(a.trim());
const j=rd('war3map.j').toString('latin1');
const hex=s=>s.startsWith('$')?Buffer.from(s.slice(1),'hex').toString('latin1'):s.replace(/'/g,'');
for(const m of j.matchAll(/UnitAddAbility\w*\([^,]+,\s*(\$[0-9A-F]{8}|'\w{4}')/g))add(hex(m[1]),3);
const items=slk('Units\\ItemData.slk');for(const r of items)for(const a of (r.abilList||'').split(','))if(a&&a!=='_')add(a.trim());
const top=Object.entries(w).sort((a,b)=>b[1]-a[1]);console.log('codes weighted',top.length);console.log(top.slice(0,30).map(e=>e.join(':')).join(' '));
let cum=0;const tot=top.reduce((s,e)=>s+e[1],0);for(let i=0;i<top.length;i++){cum+=top[i][1];if(cum/tot>=0.9){console.log('90% weight covered by top',i+1);break}}
mpq.close();
