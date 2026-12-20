import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createWC3Runtime} from './jass-sandbox.mjs';
import {transpileJass} from './jass-transpile.mjs';
const j=fs.readFileSync('data/_spike/map/war3map.j','utf8');
const {code}=transpileJass(j);
// Preserve integer division in the original startup table reader.
const src=code.replace(/function zVw\([\s\S]*?\n  }/,body=>body.replace(/ScB = (cS \[ B5 \] \/ (?:VOX|11));/g,'ScB = Math.trunc($1);'));
const {createMapRunner}=await import('data:text/javascript;base64,'+Buffer.from(src).toString('base64'));
const rt=createWC3Runtime(), r=createMapRunner(rt);rt.attachRunner(r);
r.funcs.main();r.resetOps();r.funcs.ncgkr();r.funcs.yc3s();r.funcs.az8a();
const {Fh,SDa,VOb,FZ,dF,VOx}=r.getGlobals();console.log({Fh,SDa,VOb,FZ,dF,VOx});
assert.deepEqual([Fh,SDa,VOb,FZ,dF,VOx],[1000,10,5000,10000,100000,true]);
const rows=[...j.matchAll(/set K2\[\d+\]="(\d+)"/g)];
assert.equal(rows.length,99);
for (const [,row] of rows) assert.equal(Number(row[13])+Number(row[14]),10);
console.log('Guild records:',rows.length,'divisor=10, bonus=8');
