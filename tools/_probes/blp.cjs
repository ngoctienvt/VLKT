globalThis.ImageData=class{constructor(w,h){this.width=w;this.height=h;this.data=new Uint8ClampedArray(w*h*4)}};
const fs=require('fs');const {PNG}=require('pngjs');
const {BlpImage}=require('mdx-m3-viewer/dist/cjs/parsers/blp/image');
const img=new BlpImage();img.load(fs.readFileSync('minimap.blp'));
const m=img.getMipmap(0);const png=new PNG({width:m.width,height:m.height});png.data=Buffer.from(m.data);
fs.writeFileSync(process.argv[2],PNG.sync.write(png));console.log(m.width,m.height);
