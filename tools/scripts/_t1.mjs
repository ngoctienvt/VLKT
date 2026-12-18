import fs from 'fs';
import {loadJass,loadConstants} from '../extract/src/jass/jass-functions.mjs';
import {parseSects} from '../extract/src/jass/sect-roster-parser.mjs';
import {buildRefCounts,traceHandler,extractFacts} from '../extract/src/jass/handler-tracer.mjs';
const j=loadJass(); const consts=loadConstants(j.lines); const rc=buildRefCounts(j);
const s=parseSects(j).find(x=>x.prefix=='CLTS');
for (const sl of Object.values(s.slots)) {
  const t=traceHandler(j,consts,rc,sl.abilityId);
  const f=extractFacts(j,consts,t.fns);
  console.log(sl.slot,sl.abilityName,t.constNames,t.roots.length,t.fns.length,JSON.stringify(f).slice(0,500));
}
const arg=process.argv.slice(2);
if(arg[0]){const sl=s.slots[arg[0]];const t=traceHandler(j,consts,rc,sl.abilityId);
for(const n of t.fns){const f=j.functions.get(n);if(n===s.initFn||n===s.levelFn)continue;console.log(`--- ${n} (${f.startLine}) takes ${f.params}\n${f.body}`);}}
