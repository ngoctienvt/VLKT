// đọc Ubertip phân tách bằng dấu phẩy theo level từ CampaignAbilityStrings.txt
import fs from 'fs';
export function loadTips(file){
  const tips=new Map(); let id=null;
  for(const line of fs.readFileSync(file,'utf8').split(/\r?\n/)){
    const m=line.match(/^\[(\w{4})\]/); if(m){id=m[1];continue}
    const u=line.match(/^Ubertip=(.*)/); if(u&&id){ tips.set(id,splitCsv(u[1])); }
  } return tips;
}
export function splitCsv(s){ // dấu phẩy ngoài cặp "..."
  const out=[];let cur='',q=false;
  for(let i=0;i<s.length;i++){const c=s[i];
    if(c==='"'){q=!q;continue} if(c===','&&!q){out.push(cur);cur='';continue} cur+=c}
  out.push(cur); return out;
}
