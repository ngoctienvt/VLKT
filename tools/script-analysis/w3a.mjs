// parse war3map.w3a (object data) -> JSON  {id:{base,mods:[{field,level,value}]}}
import fs from 'fs';
export function parseW3o(buf, hasLevels=true){
  let o=0; const i32=()=>{const v=buf.readInt32LE(o);o+=4;return v}, f32=()=>{const v=buf.readFloatLE(o);o+=4;return v};
  const s4=()=>{const v=buf.toString('latin1',o,o+4);o+=4;return v};
  const str=()=>{let e=o;while(buf[e])e++;const v=buf.toString('utf8',o,e);o=e+1;return v};
  const ver=i32(); const out={};
  for(const table of ['orig','custom']){
    const n=i32();
    for(let k=0;k<n;k++){
      const base=s4(); const nid=s4(); const id=nid.charCodeAt(0)?nid:base;
      const nm=i32(); const mods=[];
      for(let m=0;m<nm;m++){
        const field=s4(); const type=i32(); let level=0,dp=0;
        if(hasLevels){level=i32();dp=i32();}
        let value; if(type===0)value=i32(); else if(type===1||type===2)value=f32(); else value=str();
        s4(); // end marker / id
        mods.push({field,level,dp,value});
      }
      out[id]={base:nid.charCodeAt(0)?base:null,mods};
    }
  }
  return {ver,objects:out};
}
if(process.argv[1]&&process.argv[1].endsWith('w3a.mjs')){
  const r=parseW3o(fs.readFileSync(process.argv[2]));
  fs.writeFileSync(process.argv[3],JSON.stringify(r,null,1));
  console.log('objects',Object.keys(r.objects).length);
}
