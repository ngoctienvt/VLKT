// Invisible pathing/sight blockers to filter out per Phase 1 spec
const IGNORED_DOODADS = new Set([
  'YTpc', 'YTpb', 'YTfb', 'YTfc', 'YTab', 'YTac', 'YTlb', 'YTlc',
  'Ytlc', 'YTce', 'YTcx', 'YTfm', 'YTrs'
]);

/**
 * Parse Warcraft III war3map.doo (doodads & trees placement)
 */
export function parseDOO(buf) {
  let o = 0;
  const magic = buf.toString('ascii', o, o + 4); o += 4;
  if (magic !== 'W3do') throw new Error(`Invalid DOO magic: ${magic}`);
  const formatVersion = buf.readInt32LE(o); o += 4;
  const subVersion = buf.readInt32LE(o); o += 4;
  const count = buf.readInt32LE(o); o += 4;

  const doodads = [];
  // Pathing blockers are invisible but are the map's real walls: WC3 applies destructable pathing at runtime
  // (it is NOT baked into war3map.wpm), so they are kept separately for bake-pathing.mjs.
  const blockers = [];
  let filteredCount = 0;

  for (let i = 0; i < count; i++) {
    const id = buf.toString('latin1', o, o + 4); o += 4;
    const variation = buf.readInt32LE(o); o += 4;
    const x = buf.readFloatLE(o); o += 4;
    const y = buf.readFloatLE(o); o += 4;
    const z = buf.readFloatLE(o); o += 4;
    const angle = buf.readFloatLE(o); o += 4;
    const sx = buf.readFloatLE(o); o += 4;
    const sy = buf.readFloatLE(o); o += 4;
    const sz = buf.readFloatLE(o); o += 4;
    const flags = buf.readUInt8(o++);
    const life = buf.readUInt8(o++);

    if (formatVersion >= 8) {
      const itemTablePtr = buf.readInt32LE(o); o += 4;
      const numItemSets = buf.readInt32LE(o); o += 4;
      for (let s = 0; s < numItemSets; s++) {
        const numItems = buf.readInt32LE(o); o += 4;
        o += numItems * 8;
      }
    }
    const editorId = buf.readInt32LE(o); o += 4;

    if (IGNORED_DOODADS.has(id) || flags === 0) {
      if (IGNORED_DOODADS.has(id)) blockers.push({ id, x, y, angle });
      filteredCount++;
      continue;
    }

    doodads.push({
      id,
      variation,
      x: Math.round(x * 100) / 100,
      y: Math.round(y * 100) / 100,
      z: Math.round(z * 100) / 100,
      angle: Math.round(angle * 10000) / 10000,
      scale: [
        Math.round(sx * 1000) / 1000,
        Math.round(sy * 1000) / 1000,
        Math.round(sz * 1000) / 1000
      ],
      flags,
      life,
      editorId
    });
  }

  return {
    formatVersion,
    subVersion,
    totalInFile: count,
    filteredCount,
    doodads,
    blockers
  };
}
