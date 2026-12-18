const fs=require('fs');
const {default:MpqArchive}=require('mdx-m3-viewer/dist/cjs/parsers/mpq/archive');
const buf=fs.readFileSync(process.argv[2]);
const a=new MpqArchive(); a.load(buf);
const names=a.getFileNames();
console.log('files known by listfile:',names.length,'hash entries:',a.hashTable.entries.length,'blocks:',a.blockTable.entries.length);
const ext={};for(const n of names){const e=(n.split('.').pop()||'').toLowerCase();ext[e]=(ext[e]||0)+1}
console.log(ext);
for(const n of ['war3map.w3e','war3map.w3i','war3map.doo','war3mapUnits.doo','war3map.wpm','war3map.shd','war3map.mmp','war3map.j','war3map.lua','war3map.w3r','war3map.w3u','war3map.w3d','war3map.w3a','war3map.w3c','war3map.wts','war3mapMap.blp']){const f=a.get(n);console.log(n, f? (f.bytes()?.length ?? 'unreadable'):'-')}
