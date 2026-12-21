/** Export every JASS function body and the complete globals block as source-faithful JSON. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT=path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const SOURCE=path.join(ROOT,'data/_spike/war3map.deob.j');
const OUT=path.join(ROOT,'data/raw/sandbox-dump/jass-function-source.json');
const lines=fs.readFileSync(SOURCE,'utf8').split(/\r?\n/);
const functions=[];
let current=null, inGlobals=false, globals=[];
for(let i=0;i<lines.length;i++){
 const line=lines[i];
 if(line.trim()==='globals'){inGlobals=true;globals.push({line:i+1,source:line});continue;}
 if(inGlobals){globals.push({line:i+1,source:line});if(line.trim()==='endglobals')inGlobals=false;continue;}
 const header=line.match(/^function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
 if(header)current={name:header[1],params:header[2],returns:header[3],startLine:i+1,sourceLines:[line]};
 else if(current)current.sourceLines.push(line);
 if(current&&line.trim()==='endfunction'){
  current.endLine=i+1;current.source=current.sourceLines.join('\n');delete current.sourceLines;functions.push(current);current=null;
 }
}
if(current)throw new Error(`Unterminated JASS function ${current.name}`);
if(inGlobals)throw new Error('Unterminated JASS globals block');
const names=new Set(functions.map(f=>f.name));
if(names.size!==functions.length)throw new Error('Duplicate JASS function names');
const result={source:'data/_spike/war3map.deob.j',method:'all complete function declarations and exact globals block; source line references retained',functionCount:functions.length,globalsLineCount:globals.length,globals,functions};
fs.writeFileSync(OUT,JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({functions:functions.length,globalsLines:globals.length,bytes:fs.statSync(OUT).size}));
