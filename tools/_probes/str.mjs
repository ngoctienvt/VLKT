import { FS, MPQ } from '@wowserhq/stormjs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const f=mpq.openFile('war3map.j');const j=Buffer.from(f.read()).toString('utf8');f.close();
const strs=[...j.matchAll(/"((?:[^"\\\n]|\\.){4,})"/g)].map(m=>m[1]);
console.log('string literals',strs.length,'with Vietnamese',strs.filter(s=>/[ăâđêôơưạảấầẩậắằẳặẹẻếềểệịỉọỏốồổộớờởợụủứừửựỳỷỹ]/i.test(s)).length);
for(const k of ['Tàng Kiếm','Cửu Tuyệt','Biện Kinh','Thiếu Lâm'])console.log(k,(j.match(new RegExp(k,'g'))||[]).length);
const ui=mpq.openFile('Units\\CampaignUnitStrings.txt');const u=Buffer.from(ui.read()).toString('utf8');ui.close();console.log('unit strings has Cửu Tuyệt Kiếm Ma',u.includes('Cửu Tuyệt Kiếm Ma'));
mpq.close();
