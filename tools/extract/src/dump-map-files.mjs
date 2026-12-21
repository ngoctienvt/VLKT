// Giải nén các file text/SLK/JASS từ .w3x ra data/_spike/map (đầu vào cho script-analysis/deob.mjs)
import fs from 'fs'; import path from 'path';
import { AssetResolver } from './archive.mjs';
const ROOT = process.env.VLKT_ROOT || 'E:/VoLamKyTruyen';
const OUT = path.join(ROOT, 'data/_spike/map');
const r = new AssetResolver({ rootDir: ROOT });
await r.open();
let names = [];
const lf = r.readFromMpq('(listfile)');
if (lf) names = lf.toString('latin1').split(/\r?\n/).filter(Boolean);
const must = ['war3map.j','scripts\\war3map.j','war3map.wts','war3map.w3i','war3mapMisc.txt','war3mapSkin.txt',
 'Units\\CampaignUnitStrings.txt','Units\\CampaignAbilityStrings.txt','Units\\ItemStrings.txt','Units\\CommonAbilityStrings.txt',
 'Units\\UnitUI.slk','Units\\UnitData.slk','Units\\ItemData.slk','Units\\AbilityData.slk','Units\\DestructableData.slk','Doodads\\Doodads.slk',
 'Units\\CampaignUnitFunc.txt','Units\\CampaignAbilityFunc.txt','Units\\ItemFunc.txt','Units\\UnitBalance.slk','Units\\UnitWeapons.slk','Units\\UnitAbilities.slk','Units\\AbilityBuffData.slk',
 'war3map.w3u','war3map.w3a','war3map.w3t','war3map.w3b','war3map.w3d','war3map.w3q','war3map.w3h','war3map.w3r','war3map.w3c','war3map.w3s','war3mapUnits.doo'];
const want = new Set([...names.filter(n => /\.(j|txt|slk|wts|w3[a-z]|doo|fdf|toc|lua)$/i.test(n)), ...must]);
let n = 0;
for (const f of want) { const b = r.readFromMpq(f); if (!b) continue; const p = path.join(OUT, f.replace(/\\/g, '/')); fs.mkdirSync(path.dirname(p), { recursive: true }); fs.writeFileSync(p, b); n++; }
console.log(`listfile: ${names.length} mục; đã ghi ${n} file -> ${OUT}`);
