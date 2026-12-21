/** Resolve ExecuteFunc callsites and retain evidence for indirect string-array targets. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''),DIR=path.join(ROOT,'data/raw/sandbox-dump');
const lines=fs.readFileSync(path.join(ROOT,'data/_spike/war3map.deob.j'),'utf8').split(/\r?\n/);
const globals=JSON.parse(fs.readFileSync(path.join(DIR,'jass-function-index.json'),'utf8')).globalDeclarations;
const functions=new Set(JSON.parse(fs.readFileSync(path.join(DIR,'jass-function-source.json'),'utf8')).functions.map(f=>f.name));
const globalsByName=new Map(globals.map(g=>[g.name,g]));
const scalarWrites=new Map(),arrayWrites=new Map();
let localNames=new Set(),inFunction=false;
for(let i=0;i<lines.length;i++){
 const line=lines[i],header=line.match(/^function\s+\w+\s+takes\b/);
 if(header){inFunction=true;localNames=new Set();}
 if(inFunction){const local=line.match(/^local\s+\w+\s+(?:array\s+)?(\w+)/);if(local)localNames.add(local[1]);}
 const scalar=line.match(/^\s*set\s+(\w+)\s*=\s*(.*?)\s*$/);
 if(scalar&&globalsByName.has(scalar[1])&&!localNames.has(scalar[1]))(scalarWrites.get(scalar[1])??scalarWrites.set(scalar[1],[]).get(scalar[1])).push({rhs:scalar[2],line:i+1});
 const array=line.match(/^\s*set\s+(\w+)\s*\[[^\]]+\]\s*=\s*(.*?)\s*$/);
 if(array&&globalsByName.has(array[1])&&!localNames.has(array[1]))(arrayWrites.get(array[1])??arrayWrites.set(array[1],[]).get(array[1])).push({rhs:array[2],line:i+1});
 if(line.trim()==='endfunction'){inFunction=false;localNames=new Set();}
}
function resolveValue(value,seen=new Set()){
 const rhs=value.trim();
 if(rhs==='null'||rhs==='0')return{names:[],unknown:false,nullOnly:true};
 const literal=rhs.match(/^"([A-Za-z_]\w*)"$/);
 if(literal)return functions.has(literal[1])?{names:[literal[1]],unknown:false,nullOnly:false}:{names:[],unknown:true,nullOnly:false,unresolvedLiteral:literal[1]};
 if(/^""$/.test(rhs))return{names:[],unknown:false,nullOnly:true};
 if(/^[A-Za-z_]\w*$/.test(rhs)){
  if(seen.has(rhs))return{names:[],unknown:true,nullOnly:false,cycle:true};
  const writes=scalarWrites.get(rhs)??[];
  if(!writes.length)return{names:[],unknown:true,nullOnly:false,unassignedVariable:rhs};
  const nested=writes.map(w=>resolveValue(w.rhs,new Set([...seen,rhs])));
  return{names:[...new Set(nested.flatMap(x=>x.names))],unknown:nested.some(x=>x.unknown),nullOnly:nested.every(x=>x.nullOnly),writeLines:writes.map(x=>x.line)};
 }
 return{names:[],unknown:true,nullOnly:false,expression:rhs};
}
const callsites=[];
for(let i=0;i<lines.length;i++)for(const m of lines[i].matchAll(/\bExecuteFunc\(([^)]*)\)/g)){
 const argument=m[1].trim();let resolution;
 const literal=argument.match(/^"([A-Za-z_]\w*)"$/);
 if(literal)resolution=resolveValue(argument);
 else if(/^\w+\s*\[/.test(argument)){
  const arrayName=argument.match(/^(\w+)\s*\[/)[1],writes=arrayWrites.get(arrayName)??[];
  if(!writes.length)resolution={names:[],unknown:false,nullOnly:true,noAssignments:true,arrayName};
  else{const values=writes.map(w=>resolveValue(w.rhs));resolution={names:[...new Set(values.flatMap(x=>x.names))],unknown:values.some(x=>x.unknown),nullOnly:values.every(x=>x.nullOnly),arrayName,writeLines:writes.map(x=>x.line),values};}
 }else resolution=resolveValue(argument);
 const variable=argument.match(/^(\w+)$/)?.[1];
 callsites.push({line:i+1,argument,classification:resolution.names.length?'statically_resolved':resolution.nullOnly?'never_has_function_name':resolution.unknown?'runtime_or_unknown':'no_target',variableType:variable?globalsByName.get(variable)?.type:null,arrayElementType:resolution.arrayName?globalsByName.get(resolution.arrayName)?.type:null,arrayWrites:resolution.arrayName?(arrayWrites.get(resolution.arrayName)??[]):undefined,resolvedTargets:resolution.names,unknown:resolution.unknown,resolution});
}
const result={source:'data/_spike/war3map.deob.j + jass-function-index.json',method:'literal names, unique global string assignments, and all JASS set writes to string arrays traced; function names cross-checked against declarations',callCount:callsites.length,staticallyResolved:callsites.filter(x=>x.classification==='statically_resolved').length,neverHasFunctionName:callsites.filter(x=>x.classification==='never_has_function_name').length,runtimeOrUnknown:callsites.filter(x=>x.unknown).length,unresolvedFunctionNames:callsites.flatMap(x=>x.resolution.unresolvedLiteral?[{line:x.line,name:x.resolution.unresolvedLiteral}]:[]),callsites};
fs.writeFileSync(path.join(DIR,'executefunc-dispatch-decoded.json'),JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({calls:result.callCount,staticallyResolved:result.staticallyResolved,neverHasFunctionName:result.neverHasFunctionName,runtimeOrUnknown:result.runtimeOrUnknown,unresolvedFunctionNames:result.unresolvedFunctionNames.length}));
