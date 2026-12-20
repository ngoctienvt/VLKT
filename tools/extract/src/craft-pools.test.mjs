import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {craftPools} from './craft-pools.mjs';
const source=readFileSync(new URL('../../../data/_spike/war3map.deob.j',import.meta.url),'utf8');
const {pools,outputs}=craftPools(source);
const weapon=(tier,branch)=>pools.find(x=>x.tier===tier && x.category===1 && x.branch===branch);

test('all ten tiers include every branch and three armor categories',()=>{
  assert.equal(outputs,844);
  for(let tier=1;tier<=10;tier++) {
    const group=pools.filter(x=>x.tier===tier);
    assert.equal(group.length,22);
    for(let branch=1;branch<=19;branch++) assert(weapon(tier,branch));
    assert.deepEqual(group.filter(x=>!x.branch).map(x=>x.category),[2,3,4]);
  }
});

test('last weapon family does not spill into the next tier',()=>{
  for(const [tier,first,count] of [[7,3697,3],[8,3797,3],[9,3913,7],[10,4113,7]]) {
    const p=weapon(tier,17);
    assert.deepEqual([p.first,p.count],[first,count]);
  }
});

test('missing continuation or mismatched armor type fails import',()=>{
  assert.throws(()=>craftPools(source.replace('call zpa(39,0,o3,','call removed(39,0,o3,')),/code 3900/);
  assert.throws(()=>craftPools(source.replace('call zpa(30,1,ob,','call zpa(30,1,oN,')),/code 3001/);
});
