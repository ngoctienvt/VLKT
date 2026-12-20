import fs from 'fs';
const base='https://sites.google.com/view/vlktwiki/';const out=(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/reference/wiki/';
const home=await (await fetch(base+'trangchu')).text();
const pages=[...new Set([...home.matchAll(/href="\/view\/vlktwiki\/([a-z\/]+)"/g)].map(m=>m[1]))];
const dec=s=>s.replace(/&amp;/g,'&').replace(/&lt;/g,'<').replace(/&gt;/g,'>').replace(/&quot;/g,'"').replace(/&#39;/g,"'").replace(/&nbsp;/g,' ').replace(/&#(\d+);/g,(_,n)=>String.fromCodePoint(+n));
const index=[];
for(const p of pages){const h=await (await fetch(base+p)).text();
 let body=h.replace(/<script[\s\S]*?<\/script>|<style[\s\S]*?<\/style>/g,'');
 const m=body.indexOf('role="main"');if(m>0)body=body.slice(m);
 const imgs=[...body.matchAll(/<img[^>]+src="([^"]+)"/g)].map(x=>x[1]).filter(s=>s.startsWith('http'));
 let t=dec(body.replace(/<(br|\/p|\/div|\/h\d|\/li|\/tr)[^>]*>/gi,'\n').replace(/<[^>]+>/g,'')).replace(/[ \t]+/g,' ').replace(/\n\s*\n+/g,'\n').trim();
 t=t.replace(/Tác giả: Silva\.Fox[\s\S]*$/,'').trim();
 const f=p.replace(/\//g,'__')+'.txt';fs.writeFileSync(out+f,`URL: ${base}${p}\n\n${t}\n\nIMAGES (${imgs.length}):\n${imgs.join('\n')}\n`);
 index.push({page:p,chars:t.length,images:imgs.length});}
fs.writeFileSync(out+'index.json',JSON.stringify(index,null,1));
console.log(index.length,'pages; total chars',index.reduce((s,x)=>s+x.chars,0),'images',index.reduce((s,x)=>s+x.images,0));
