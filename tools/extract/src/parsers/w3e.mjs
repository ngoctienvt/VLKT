import fs from 'fs';
import path from 'path';
import { PNG } from 'pngjs';

/**
 * Parse Warcraft III war3map.w3e terrain file.
 * Format:
 *   4B magic "W3E!"
 *   4B version (11)
 *   1B mainTileset
 *   4B customTilesetsFlag
 *   4B groundTilesetCount + N * 4B tile IDs
 *   4B cliffTilesetCount + M * 4B cliff IDs
 *   4B mapWidth (corners = mapWidth, cells = mapWidth - 1)
 *   4B mapHeight
 *   4B centerOffsetX (float)
 *   4B centerOffsetY (float)
 *   mapWidth * mapHeight * 7B tilepoints
 */
export function parseW3E(buf) {
  let o = 0;
  const magic = buf.toString('ascii', o, o + 4); o += 4;
  if (magic !== 'W3E!') throw new Error(`Invalid W3E magic: ${magic}`);
  const version = buf.readInt32LE(o); o += 4;
  const mainTileset = buf.toString('ascii', o, o + 1); o += 1;
  const customTilesets = buf.readInt32LE(o); o += 4;

  const groundCount = buf.readInt32LE(o); o += 4;
  const groundTiles = [];
  for (let i = 0; i < groundCount; i++) {
    groundTiles.push(buf.toString('ascii', o, o + 4)); o += 4;
  }

  const cliffCount = buf.readInt32LE(o); o += 4;
  const cliffTiles = [];
  for (let i = 0; i < cliffCount; i++) {
    cliffTiles.push(buf.toString('ascii', o, o + 4)); o += 4;
  }

  const width = buf.readInt32LE(o); o += 4;
  const height = buf.readInt32LE(o); o += 4;
  const offsetX = buf.readFloatLE(o); o += 4;
  const offsetY = buf.readFloatLE(o); o += 4;

  const total = width * height;
  // Pack compactly into typed arrays
  const groundHeight = new Float32Array(total);
  const waterLevel = new Float32Array(total);
  const groundTexture = new Uint8Array(total);
  const groundVariation = new Uint8Array(total);
  const cliffTexture = new Uint8Array(total);
  const cliffVariation = new Uint8Array(total);
  const layerHeight = new Uint8Array(total);
  const flags = new Uint8Array(total); // bit0: ramp, bit1: blight, bit2: water, bit3: boundary, bit4: boundary2

  for (let i = 0; i < total; i++) {
    const rawH = buf.readUInt16LE(o); o += 2;
    const rawW = buf.readUInt16LE(o); o += 2;
    const b4 = buf.readUInt8(o++);
    const b5 = buf.readUInt8(o++);
    const b6 = buf.readUInt8(o++);

    const boundary2 = (rawW & 0x4000) !== 0;
    const waterVal = rawW & 0x3FFF;
    const gt = b4 & 0x0F;
    const ramp = (b4 & 0x10) !== 0;
    const blight = (b4 & 0x20) !== 0;
    const water = (b4 & 0x40) !== 0;
    const boundary = (b4 & 0x80) !== 0;

    const gv = b5 & 0x1F;
    const cv = (b5 >> 5) & 0x07;
    const layer = b6 & 0x0F;
    const ct = (b6 >> 4) & 0x0F;

    // WC3 height formula: (rawH - 8192) / 512 * 128 + (layer - 2) * 128
    // In WC3 world units (1 cell = 128 units):
    groundHeight[i] = ((rawH - 8192) / 4.0) + (layer - 2) * 128.0;
    waterLevel[i] = ((waterVal - 8192) / 4.0) - 89.6;
    groundTexture[i] = gt;
    groundVariation[i] = gv;
    cliffTexture[i] = ct;
    cliffVariation[i] = cv;
    layerHeight[i] = layer;
    flags[i] = (ramp ? 1 : 0) | (blight ? 2 : 0) | (water ? 4 : 0) | (boundary ? 8 : 0) | (boundary2 ? 16 : 0);
  }

  return {
    version,
    mainTileset,
    customTilesets,
    groundTiles,
    cliffTiles,
    width,
    height,
    cellsX: width - 1,
    cellsY: height - 1,
    tileSize: 128,
    offsetX,
    offsetY,
    groundHeight,
    waterLevel,
    groundTexture,
    groundVariation,
    cliffTexture,
    cliffVariation,
    layerHeight,
    flags
  };
}

export function writeTerrainOutputs(w3e, outDir) {
  fs.mkdirSync(outDir, { recursive: true });
  const meta = {
    version: w3e.version,
    mainTileset: w3e.mainTileset,
    groundTiles: w3e.groundTiles,
    cliffTiles: w3e.cliffTiles,
    width: w3e.width,
    height: w3e.height,
    cellsX: w3e.cellsX,
    cellsY: w3e.cellsY,
    tileSize: w3e.tileSize,
    offsetX: w3e.offsetX,
    offsetY: w3e.offsetY,
    binaryLayout: {
      groundHeight: { type: 'float32', count: w3e.width * w3e.height },
      waterLevel: { type: 'float32', count: w3e.width * w3e.height },
      groundTexture: { type: 'uint8', count: w3e.width * w3e.height },
      groundVariation: { type: 'uint8', count: w3e.width * w3e.height },
      cliffTexture: { type: 'uint8', count: w3e.width * w3e.height },
      layerHeight: { type: 'uint8', count: w3e.width * w3e.height },
      flags: { type: 'uint8', count: w3e.width * w3e.height }
    }
  };
  fs.writeFileSync(path.join(outDir, 'terrain.json'), JSON.stringify(meta, null, 2));

  const bin = Buffer.concat([
    Buffer.from(w3e.groundHeight.buffer),
    Buffer.from(w3e.waterLevel.buffer),
    Buffer.from(w3e.groundTexture.buffer),
    Buffer.from(w3e.groundVariation.buffer),
    Buffer.from(w3e.cliffTexture.buffer),
    Buffer.from(w3e.layerHeight.buffer),
    Buffer.from(w3e.flags.buffer)
  ]);
  fs.writeFileSync(path.join(outDir, 'terrain.bin'), bin);

  // Render top-down preview PNG for visual verification against minimap-reference.png
  const palette = [
    [120, 102, 74], [140, 122, 92], [95, 118, 68], [115, 110, 100],
    [76, 122, 54],  [62, 104, 48],  [195, 205, 215], [108, 104, 96],
    [130, 125, 115],[155, 138, 105],[176, 160, 116],[140, 132, 112],
    [98, 110, 74],  [112, 102, 94], [160, 170, 180],[124, 118, 108]
  ];
  const png = new PNG({ width: w3e.width, height: w3e.height });
  for (let y = 0; y < w3e.height; y++) {
    for (let x = 0; x < w3e.width; x++) {
      const idx = y * w3e.width + x;
      const py = w3e.height - 1 - y; // flip Y so north is up
      const pIdx = (py * w3e.width + x) * 4;
      const fl = w3e.flags[idx];
      const isWater = (fl & 4) !== 0 && w3e.waterLevel[idx] > w3e.groundHeight[idx];
      const isBound = (fl & 8) !== 0 || (fl & 16) !== 0;
      let r, g, b;
      if (isBound) {
        r = 18; g = 18; b = 22;
      } else if (isWater) {
        const depth = Math.min(1, (w3e.waterLevel[idx] - w3e.groundHeight[idx]) / 256);
        r = Math.round(35 * (1 - depth * 0.5));
        g = Math.round(90 * (1 - depth * 0.4));
        b = Math.round(145 * (1 - depth * 0.25));
      } else {
        const col = palette[w3e.groundTexture[idx] % palette.length];
        const shade = Math.max(0.55, Math.min(1.25, 0.8 + (w3e.layerHeight[idx] - 2) * 0.12));
        r = Math.min(255, Math.round(col[0] * shade));
        g = Math.min(255, Math.round(col[1] * shade));
        b = Math.min(255, Math.round(col[2] * shade));
      }
      png.data[pIdx] = r;
      png.data[pIdx + 1] = g;
      png.data[pIdx + 2] = b;
      png.data[pIdx + 3] = 255;
    }
  }
  fs.writeFileSync(path.join(outDir, 'terrain-topdown.png'), PNG.sync.write(png));
}
