import assert from 'node:assert/strict';

// z_0 selects a contiguous range; zpa's first two fields form one decimal key.
// A group can cross a hundred boundary (3900 and 4100 are valid items).
export function craftPools(source) {
  const method = source.match(/function z_0 takes [\s\S]*?endfunction/)[0];
  assert.match(method, /if B2\[lk\]==17 then\s+set cS=3\s+set c8=3/);
  assert.equal(method.match(/set XA=\$FA0\+/g)?.length, 2);
  assert.equal(method.match(/set XA=\(XC\+29\)\*\$64\+/g)?.length, 2);
  const types = ['ob','oN','op','oa','ov','oP','oM','oI','o4','oJ','ot','ok','oY','oZ','o3','oU','oy'];
  const rows = new Map();
  for (const [,group,index,type] of source.matchAll(/^call zpa\((3\d|4[01]),(\d+),(\w+),/gm)) {
    const code=100*Number(group)+Number(index);
    assert(!rows.has(code),`Duplicate equipment ${code}`);
    rows.set(code,type);
  }
  const constants=new Map([...source.matchAll(/^constant integer (\w+)=(\d+)\s*$/gm)].map(m=>[m[1],Number(m[2])]));
  const branches=new Map();
  for (const [,branch,key] of source.matchAll(/set B2\[lk\]=(\d+)\s+set CE\[lk\]=(\w+)/g)) {
    const family=constants.get(key);
    assert(family>=1 && family<=14,key);
    assert(!branches.has(+branch) || branches.get(+branch)===family);
    branches.set(+branch,family);
  }
  assert.equal(branches.size,19);
  const pools=[], used=new Set();
  for(let tier=1;tier<=10;tier++) {
    const width=3+Math.floor((tier-1)/2);
    const base=tier===10?4000:(tier+29)*100;
    function add(category,branch,offset,count) {
      const first=base+offset*width+1;
      for(let code=first;code<first+count;code++) {
        assert.equal(rows.get(code),types[offset],`tier ${tier}, branch ${branch}, code ${code}`);
        used.add(code);
      }
      pools.push({tier,category,branch,first,count});
    }
    for(let category=2;category<=4;category++) add(category,0,category-2,width);
    for(const [branch,family] of branches) add(1,branch,family+2,branch===17 && width===6?3:width);
  }
  assert.equal(used.size,rows.size);
  assert.equal(used.size,844);
  return {outputs:used.size,pools};
}
