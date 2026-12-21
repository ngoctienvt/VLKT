/** Keep exact JASS sources and helper closures for named dungeon systems. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const DIR=path.join(ROOT,'data/raw/sandbox-dump');
const lines=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8').split(/\r?\n/);
const functions=new Map();let current=null;
for(let i=0;i<lines.length;i++){
 const m=lines[i].match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(m)current={name:m[1],params:m[2],returns:m[3],startLine:i+1,lines:[]};
 if(!current)continue;current.lines.push(lines[i]);
 if(lines[i].trim()==='endfunction'){current.endLine=i+1;current.source=current.lines.join('\n');functions.set(current.name,current);current=null;}
}
const systems={
 matThatSuMon:/mật thất sư môn/i,
 tangKiem:/tàng kiếm sơn trang/i,
 tuQuangCac:/tử quang các/i,
 satThuDuong:/sát thủ đường/i,
 thienMonTran:/thiên môn trận/i,
 thuVienThachCo:/thư viện thạch cổ/i,
 thaiHuHuyenCanh:/thái hư huyễn cảnh/i,
 quangMinhDinh:/quang minh đỉnh/i,
 tayHaNhatPhamDuong:/tây hạ nhất phẩm đường/i,
 cuuTangYeuThap:/cửu tầng yêu tháp/i,
};
function refs(source){const out=new Set();for(const m of source.matchAll(/\b([A-Za-z_]\w*)\s*\(/g))if(functions.has(m[1]))out.add(m[1]);for(const m of source.matchAll(/\bfunction\s+([A-Za-z_]\w*)\b/g))if(functions.has(m[1]))out.add(m[1]);for(const m of source.matchAll(/ExecuteFunc\("([A-Za-z_]\w*)"\)/g))if(functions.has(m[1]))out.add(m[1]);return out;}
const groups={};
for(const [key,re] of Object.entries(systems)){
 const roots=[...functions.values()].filter(fn=>re.test(fn.source)).map(fn=>fn.name);
 const closure=new Set(),queue=[...roots];
 while(queue.length){const name=queue.pop();if(closure.has(name))continue;const fn=functions.get(name);if(!fn)continue;closure.add(name);queue.push(...refs(fn.source));}
 groups[key]={literalPattern:re.source,rootCount:roots.length,roots,reachableFunctionCount:closure.size,
  functions:[...closure].map(name=>functions.get(name)).sort((a,b)=>a.startLine-b.startLine).map(({name,params,returns,startLine,endLine,source})=>({name,params,returns,startLine,endLine,source}))};
}
const result={source:'data/_spike/war3map.deob.j',method:'JASS name-literal seeds with direct-call, code-callback and literal ExecuteFunc closure; no runtime state simulation',systems:groups,
 totalRootFunctions:new Set(Object.values(groups).flatMap(x=>x.roots)).size,
 totalFunctionInstances:Object.values(groups).reduce((n,x)=>n+x.reachableFunctionCount,0),
 limitations:['Dungeon conditions and rewards stored only in player state remain represented by exact function source, not flattened into a static table.']};
fs.writeFileSync(path.join(DIR,'dungeon-system-source.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({systems:Object.fromEntries(Object.entries(groups).map(([k,v])=>[k,{roots:v.rootCount,closure:v.reachableFunctionCount}])),uniqueRoots:result.totalRootFunctions}));
