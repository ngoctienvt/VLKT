import fs from 'fs';
import path from 'path';
import { AssetResolver } from './archive.mjs';
import { textureToPngBuffer } from './parsers/blp.mjs';
import { parseIniTxt } from './parsers/objects.mjs';

const ROOT = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '';
const JASS_PATH = path.join(ROOT, 'data/raw/war3map.readable.j');
const ITEMS_PATH = path.join(ROOT, 'game/Content/items.json');
const OUT_DIR = path.join(ROOT, 'data/raw/icons/shop');

function parseJassInt(s) {
  s = s.trim();
  if (s.startsWith('$')) return parseInt(s.slice(1), 16);
  if (s.startsWith('0x') || s.startsWith('0X')) return parseInt(s, 16);
  return parseInt(s, 10);
}

const jassLines = fs.readFileSync(JASS_PATH, 'utf8').split(/\r?\n/);

// 1. Parse zzK(lw, Vn2, oK, F8, ...)
const zzkMap = new Map();
const zzkRe = /call zzK\(([^,]+),([^,]+),([^,]+),([^,]+),/;
for (const l of jassLines) {
  const m = zzkRe.exec(l);
  if (!m) continue;
  const lw = parseJassInt(m[1]);
  const f8 = parseJassInt(m[4]);
  if (!Number.isNaN(lw) && !Number.isNaN(f8)) zzkMap.set(lw, f8);
}

// 2. Parse zpa(od, om, oB, ..., oK, F8)
const typeToPrefix = {
  ob: 'TB_non', oN: 'TB_ao', op: 'TB_quan', of: 'TB_nhan', ou: 'TB_boi',
  oa: 'VK_trienthu', ov: 'VK_truong', oP: 'VK_thuong', oM: 'VK_cung',
  oI: 'VK_kiem', o4: 'VK_dan', oJ: 'VK_but', ot: 'VK_amkhi',
  ok: 'VK_bong', oY: 'VK_songdao', oZ: 'VK_songtrao', o3: 'VK_dao',
  oU: 'VK_quat', oy: 'VK_tieu',
};
const zpaMap = new Map();
const zpaRe = /call zpa\(([^)]+)\)/;
for (const l of jassLines) {
  const m = zpaRe.exec(l);
  if (!m) continue;
  const parts = m[1].split(',').map(p => p.trim());
  if (parts.length !== 14) continue;
  const od = parseJassInt(parts[0]);
  const om = parseJassInt(parts[1]);
  const prefix = typeToPrefix[parts[2]];
  const f8 = parseJassInt(parts[13]);
  if (!Number.isNaN(od) && !Number.isNaN(om) && prefix && !Number.isNaN(f8)) {
    zpaMap.set(od * 100 + om, `${prefix}_${f8}`);
  }
}

// 3. Explicit mappings for the 16 non-dg/non-eq generic items (verified from XVAW, JSrA, QUHf)
const EXPLICIT = {
  km_dong_nhan: 'war3mapImported\\BTNvatpham_396.blp',
  km_ngan_nhan: 'war3mapImported\\BTNvatpham_397.blp',
  km_kim_nhan: 'war3mapImported\\BTNvatpham_398.blp',
  km_thai_hu_than_du_dan: 'war3mapImported\\BTNvatpham_429.blp',
  km_phung_hoang_chan_huyet: 'war3mapImported\\BTNvatpham_432.blp',
  km_ky_lan_chan_huyet: 'war3mapImported\\BTNvatpham_439.blp',
  mat_that_thai_linh_lung: 'war3mapImported\\BTNvatpham_169.blp',
  // Hồi Sinh Đan (Cửu Chuyển Hồi Hồn Đơn / dược phẩm hồi sinh) - check XVAW for exact pill, fallback BTNvatpham_181 (Cửu Chuyển)
  hoi_sinh_dan: 'war3mapImported\\BTNvatpham_181.blp',
  orig_612_cuu_thien_thai_phuong_vu_y: 'war3mapImported\\TB_ao_403.tga',
  orig_613_cuu_thien_thai_phuong_thuong: 'war3mapImported\\TB_quan_404.tga',
  orig_626_bang_tam_ngoc_nu_vu_thuong: 'war3mapImported\\TB_ao_403.tga',
  orig_627_bang_tam_ngoc_nu_tu_quan: 'war3mapImported\\TB_quan_404.tga',
  orig_659_thanh_long_tuong_quan_bao: 'war3mapImported\\TB_ao_418.tga',
  orig_660_thanh_long_tuong_quan_phuc: 'war3mapImported\\TB_quan_419.tga',
  orig_664_thanh_long_nguyen_soai_bao: 'war3mapImported\\TB_ao_423.tga',
  orig_665_thanh_long_nguyen_soai_phuc: 'war3mapImported\\TB_quan_424.tga',
};

const items = JSON.parse(fs.readFileSync(ITEMS_PATH, 'utf8'));
const r = new AssetResolver();
await r.open();
fs.mkdirSync(OUT_DIR, { recursive: true });

// Check XVAW/JSrA for any "Cửu Chuyển" or "Hồi Sinh" or "Tục Mệnh"
const stringFiles = [
  'units\\CampaignAbilityStrings.txt', 'units\\CommonAbilityStrings.txt',
  'units\\HumanAbilityStrings.txt', 'units\\ItemAbilityStrings.txt',
  'units\\NeutralAbilityStrings.txt', 'units\\NightElfAbilityStrings.txt',
  'units\\OrcAbilityStrings.txt', 'units\\UndeadAbilityStrings.txt',
];
for (const sf of stringFiles) {
  const res = r.read(sf, { trackMissing: false });
  if (!res) continue;
  const ini = parseIniTxt(res.buffer);
  for (const [secName, base] of [['XVAW', 0], ['JSrA', 400]]) {
    const sec = ini[secName];
    if (!sec || !sec.Tip) continue;
    const tips = sec.Tip.split(',');
    tips.forEach((t, idx) => {
      const low = t.toLowerCase();
      if (low.includes('cửu chuyển') || low.includes('hồi sinh') || low.includes('tục mệnh') || low.includes('hồi hồn')) {
        console.log(`Revive match ${secName}[${base + idx + 1}]: ${t.replace(/\|c[0-9a-fA-F]{8}|\|r/g, '').trim()}`);
      }
    });
  }
}

let updated = 0;
let extracted = 0;
let reused = 0;
const failed = [];

for (const item of items) {
  const cur = item.iconPath || '';
  if (cur && !cur.includes('generic')) continue;

  let wc3Path = EXPLICIT[item.id];
  if (!wc3Path && item.id.startsWith('dg_')) {
    const lw = parseInt(item.id.split('_')[1], 16);
    const f8 = zzkMap.get(lw);
    if (f8 !== undefined) wc3Path = `war3mapImported\\BTNvatpham_${f8}.blp`;
  } else if (!wc3Path && item.id.startsWith('eq_')) {
    const code = parseInt(item.id.split('_')[1], 16);
    const key = zpaMap.get(code);
    if (key) wc3Path = `war3mapImported\\${key}.tga`;
  }

  if (!wc3Path) {
    failed.push({ id: item.id, name: item.name, reason: 'no mapping' });
    continue;
  }

  const baseName = path.basename(wc3Path).replace(/\.[^.]+$/, '');
  const pngName = `${baseName}.png`;
  const outPng = path.join(OUT_DIR, pngName);

  if (fs.existsSync(outPng)) {
    item.iconPath = `icons/shop/${pngName}`;
    updated++;
    reused++;
    continue;
  }

  // Try reading from archive (original path, swapped ext .blp/.tga, VLKT_Data prefix)
  const candidates = [
    wc3Path,
    wc3Path.replace(/\.tga$/i, '.blp'),
    wc3Path.replace(/\.blp$/i, '.tga'),
    `VLKT_Data\\${path.basename(wc3Path)}`,
    `VLKT_Data\\${baseName}.blp`,
    `VLKT_Data\\${baseName}.tga`,
  ];

  let res = null;
  let usedPath = null;
  for (const cand of candidates) {
    res = r.read(cand, { trackMissing: false });
    if (res) { usedPath = cand; break; }
  }

  if (!res) {
    failed.push({ id: item.id, name: item.name, wc3Path, reason: 'missing in archive' });
    continue;
  }

  try {
    const ext = path.extname(usedPath).toLowerCase() || '.blp';
    const { pngBuffer } = textureToPngBuffer(res.buffer, ext);
    fs.writeFileSync(outPng, pngBuffer);
    item.iconPath = `icons/shop/${pngName}`;
    updated++;
    extracted++;
  } catch (err) {
    failed.push({ id: item.id, name: item.name, wc3Path: usedPath, reason: `decode error: ${err.message}` });
  }
}

r.close();
fs.writeFileSync(ITEMS_PATH, JSON.stringify(items, null, 2) + '\n', 'utf8');
console.log(`\n=== extract-all-item-icons.mjs DONE ===`);
console.log(`Updated: ${updated} (extracted=${extracted}, reused=${reused}), Failed: ${failed.length}`);
for (const f of failed) {
  console.log(`  FAIL: ${f.id} (${f.name}) -> ${f.wc3Path || ''} [${f.reason}]`);
}
