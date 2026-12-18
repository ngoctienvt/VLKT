import { PNG } from 'pngjs';
import { createRequire } from 'module';

// Shim browser ImageData for mdx-m3-viewer BlpImage
if (typeof globalThis.ImageData === 'undefined') {
  globalThis.ImageData = class ImageData {
    constructor(w, h) {
      this.width = w;
      this.height = h;
      this.data = new Uint8ClampedArray(w * h * 4);
    }
  };
}

const require = createRequire(import.meta.url);
const { BlpImage } = require('mdx-m3-viewer/dist/cjs/parsers/blp/image');
const TGA = require('tga-js');

/**
 * Chép sang ArrayBuffer riêng bắt đầu từ 0. Buffer nhỏ của Node nằm chung vùng nhớ (byteOffset khác 0) mà các parser
 * dựng view từ `.buffer` từ đầu, nên đọc lệch: BLP báo WrongMagicNumber/JPEG hỏng, model nhỏ bị parse sai.
 */
export function ownBytes(buf) {
  return new Uint8Array(buf).slice();
}

/**
 * Mip 0 của vài BLP JPEG trong map bị hỏng dữ liệu (thiếu marker), các mip nhỏ hơn vẫn nguyên:
 * lấy mip đọc được đầu tiên (độ phân giải thấp hơn) thay vì bỏ cả texture.
 */
function firstReadableMip(img) {
  let firstError;
  for (let level = 0; level < 16; level++) {
    try { return img.getMipmap(level); } catch (e) { firstError ??= e; }
  }
  throw firstError;
}

export function blpToPngBuffer(buf) {
  const img = new BlpImage();
  img.load(ownBytes(buf));
  const mip = firstReadableMip(img);
  const png = new PNG({ width: mip.width, height: mip.height });
  png.data = Buffer.from(mip.data);
  return {
    pngBuffer: PNG.sync.write(png),
    width: mip.width,
    height: mip.height
  };
}

export function tgaToPngBuffer(buf) {
  const tga = new TGA();
  tga.load(ownBytes(buf));
  const w = tga.header.width;
  const h = tga.header.height;
  const rgba = tga.getImageData(new globalThis.ImageData(w, h));
  const png = new PNG({ width: w, height: h });
  png.data = Buffer.from(rgba.data);
  return {
    pngBuffer: PNG.sync.write(png),
    width: w,
    height: h
  };
}

/** Decodes a TGA to top-down RGBA (used for WC3 pathing textures). */
export function tgaToRgba(buf) {
  const tga = new TGA();
  tga.load(ownBytes(buf));
  const w = tga.header.width;
  const h = tga.header.height;
  const img = tga.getImageData(new globalThis.ImageData(w, h));
  return { width: w, height: h, data: img.data };
}

export function textureToPngBuffer(buf, ext = '.blp') {
  const e = ext.toLowerCase();
  if (e === '.png') return { pngBuffer: buf, width: 0, height: 0 };
  if (e === '.tga') return tgaToPngBuffer(buf);
  return blpToPngBuffer(buf);
}
