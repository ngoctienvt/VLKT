/**
 * Parse war3map.wpm (Pathing Map) and war3map.shd (Shadow Map).
 * WPM resolution is 4x terrain cells (e.g. 480*4 = 1920 x 1920).
 * SHD resolution is also 4x terrain cells (0x00 = lit, 0xFF = shadowed).
 */
export function parseWPM(buf) {
  const magic = buf.toString('ascii', 0, 4);
  if (magic !== 'MP3W') throw new Error(`Invalid WPM magic: ${magic}`);
  const version = buf.readInt32LE(4);
  const width = buf.readInt32LE(8);
  const height = buf.readInt32LE(12);
  const data = buf.subarray(16, 16 + width * height);
  return { version, width, height, data };
}

export function parseSHD(buf, expectedWidth, expectedHeight) {
  const expected = expectedWidth * expectedHeight;
  return {
    width: expectedWidth,
    height: expectedHeight,
    data: buf.length >= expected ? buf.subarray(0, expected) : buf
  };
}
