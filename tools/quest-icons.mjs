import {AssetResolver} from './extract/src/archive.mjs';
import {textureToPngBuffer} from './extract/src/parsers/blp.mjs';
import fs from 'node:fs';
import assert from 'node:assert/strict';

const map=new AssetResolver();
await map.open();
try {
  const j=fs.readFileSync('data/raw/war3map.readable.j','utf8');
  const icons=new Map();
  for(const [,g,t,name] of j.matchAll(/SaveStr\(la,z7w\(oF,(\d)\),(\d+),"(\w+)"/g))
    icons.set(100*g+Number(t),name);
  fs.mkdirSync('data/raw/icons/quest',{recursive:true});
  let count=0;
  for(const [,line] of j.matchAll(/^call zpa\(((?:10|51|80),[^)]*)\)/gm)) {
    const row=line.split(','), id=100*row[0]+Number(row[1]);
    assert.match(row[2],/^o\w$/);
    const k=parseInt(j.match(`local integer ${row[2]}=\\$([A-F0-9]+)`)[1],16);
    assert(icons.has(k));
    const file=icons.get(k)+'_'+Number(row[13].replace('$','0x'));
    const b=map.read('war3mapImported\\'+file+'.tga',{trackMissing:false});
    if(!b && id===1018){console.warn('Missing original',file);continue;}
    assert(b,file);
    fs.writeFileSync(`data/raw/icons/quest/${id}.png`,textureToPngBuffer(b.buffer,'.tga').pngBuffer);
    count++;
  }
  console.log('Quest icons:',count);
} finally { map.close(); }
