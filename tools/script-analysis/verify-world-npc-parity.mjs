import fs from 'node:fs';
import path from 'node:path';

const root = process.cwd();
const world = JSON.parse(fs.readFileSync(path.join(root, 'data/raw/world-spawns.json'), 'utf8'));
const portals = JSON.parse(fs.readFileSync(path.join(root, 'data/raw/map-portals.json'), 'utf8'));
const npcs = world.npcs ?? [];
const spawnKeys = npcs.map(x => `${x.unitId ?? ''}@${x.x},${x.y},${x.facingDeg ?? ''}`);
const duplicateIds = spawnKeys.filter((id, i) => spawnKeys.indexOf(id) !== i);
const missingNames = npcs.filter(x => !String(x.name ?? '').trim()).map(x => x.unitId);
const missingModels = npcs.filter(x => !String(x.glbRel ?? x.model ?? '').trim()).map(x => x.unitId);
const invalidCoords = npcs.filter(x => !Number.isFinite(x.x) || !Number.isFinite(x.y)).map(x => x.unitId);
const portalProblems = portals.filter(x =>
  !String(x.id ?? '').trim() ||
  ![x.srcX, x.srcZ, x.halfW, x.halfD, x.dstX, x.dstZ].every(Number.isFinite)
).map(x => x.id ?? '<unnamed>');
const result = {
  source: 'data/raw/world-spawns.json + data/raw/map-portals.json',
  npcs: npcs.length,
  uniqueUnitTypes: new Set(npcs.map(x => x.unitId).filter(Boolean)).size,
  portals: portals.length,
  duplicateIds,
  missingNames,
  missingModels,
  invalidCoords,
  portalProblems,
  ok: duplicateIds.length === 0 && missingNames.length === 0 &&
      missingModels.length === 0 && invalidCoords.length === 0 &&
      portalProblems.length === 0
};
console.log(JSON.stringify(result, null, 2));
if (!result.ok) process.exitCode = 1;
