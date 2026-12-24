/**
 * Sinh game/Core/YeuQuyetData.cs từ map gốc:
 *  - số: zoN(lk, ô, qm, qB, q1, qX) trong hàm khởi tạo từng nhánh (số thập phân, $hex hoặc biến Fh);
 *  - chữ: ability qO[B2] / qK[B2], cách ghép câu theo z_z / z_L: Untip + trị số + Unubertip.
 * Chạy: node tools/extract/src/build-yeu-quyet-data.mjs [--check]
 */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const OUT = path.join(ROOT, 'game/Core/YeuQuyetData.cs');
const BRANCHES = 19, ROWS = 12;
/** Fh = VbH(Sdc) = 1000, trùng RepeatableQuestConst.Fh. */
const VARIABLES = { Fh: 1000 };
/** B2 → hàm khởi tạo nhánh. */
const INIT = ['zxB', 'zx1', 'zxx', 'zxN', 'zxu', 'zxP', 'zxJ', 'zxy', 'zxQ', 'zwD', 'zwV', 'zwi', 'zwE', 'zxA', 'zwo', 'zwC', 'zwp', 'zwU', 'zw5'];

export function parseNumber(token) {
  const t = token.trim();
  if (/^\d+$/.test(t)) return Number(t);
  if (/^\$[0-9A-Fa-f]+$/.test(t)) return parseInt(t.slice(1), 16);
  if (t in VARIABLES) return VARIABLES[t];
  throw new Error(`Không đọc được số "${token}"`);
}

/** Danh sách theo cấp của ability: ngăn bằng dấu phẩy, ô có dấu phẩy thì nằm trong ngoặc kép. Giữ khoảng trắng. */
export function splitLevels(text) {
  const out = [''];
  let quoted = false;
  for (const ch of text) {
    if (ch === '"') quoted = !quoted;
    else if (ch === ',' && !quoted) out.push('');
    else out[out.length - 1] += ch;
  }
  return out;
}

function readNumbers(jass, fn) {
  const body = jass.match(new RegExp(`function ${fn} takes[\\s\\S]*?\\nendfunction`))?.[0] ?? '';
  const rows = [...body.matchAll(/call zoN\(lk,([^)]*)\)/g)].map(m => m[1].split(',').map(parseNumber));
  if (rows.length !== ROWS || rows.some((r, i) => r.length !== 5 || r[0] !== i + 2)) throw new Error(`${fn}: bảng zoN không đủ ${ROWS} ô`);
  return rows;
}

function readAbility(strings, code, withName) {
  const section = strings.split(`[${code}]`)[1]?.split(/\r?\n\[/)[0] ?? '';
  const field = name => {
    const line = section.match(new RegExp(`^${name}=(.*)$`, 'm'))?.[1].replace(/\r$/, '');
    const levels = splitLevels(line ?? '');
    if (levels.length > ROWS || !line) throw new Error(`${code}.${name}: có ${levels.length} cấp, cần ${ROWS}`);
    if (levels.length < ROWS) console.warn(`${code}.${name}: thiếu ${ROWS - levels.length} cấp, lặp cấp cuối "${levels.at(-1)}" như WC3.`);
    while (levels.length < ROWS) levels.push(levels.at(-1));
    return levels;
  };
  const desc = field('Ubertip').map(t => t.match(/\|cffffcc00(.*?)\|r/)?.[1] ?? '');
  return { name: withName ? field('Tip') : [], desc, prefix: field('Untip'), suffix: field('Unubertip') };
}

function build() {
  const jass = fs.readFileSync(path.join(ROOT, 'data/raw/war3map.named.j'), 'utf8').replace(/\r/g, '');
  const strings = fs.readFileSync(path.join(ROOT, 'data/_spike/map/Units/CampaignAbilityStrings.txt'), 'utf8');
  const codes = table => Object.fromEntries([...jass.matchAll(new RegExp(`set ${table}\\[(\\d+)\\]='(\\w{4})'`, 'g'))].map(m => [m[1], m[2]]));
  const qO = codes('qO'), qK = codes('qK');
  const q = s => JSON.stringify(s);
  const lines = [];
  for (let b2 = 1; b2 <= BRANCHES; b2++) {
    const nums = readNumbers(jass, INIT[b2 - 1]), low = readAbility(strings, qO[b2], true), high = readAbility(strings, qK[b2], false);
    lines.push(`        [${b2}] = new YeuQuyetRow[]`, '        {');
    nums.forEach(([, ...n], i) => lines.push(
      `            new(${i + 1}, ${q(low.name[i].trim())}, ${q(low.desc[i])}, ${q(high.desc[i])}, ${n.join(', ')},`,
      `                ${q(low.prefix[i])}, ${q(low.suffix[i])}, ${q(high.prefix[i])}, ${q(high.suffix[i])}),`));
    lines.push('        },');
  }
  return `// Sinh bởi tools/extract/src/build-yeu-quyet-data.mjs từ JASS: bảng zoN(lk, ô, qm, qB, q1, qX) theo B2 và tooltip
// ability qO[B2] (yếu quyết) / qK[B2] (yếu quyết cao cấp). Không sửa tay.
using System.Collections.Generic;

namespace VLKT.Core;

public static partial class YeuQuyetData
{
    /// <summary>B2 → 12 yếu quyết (chỉ số 1..12 ứng với ô kỹ năng 2..13).</summary>
    public static readonly IReadOnlyDictionary<int, YeuQuyetRow[]> ByB2 = new Dictionary<int, YeuQuyetRow[]>
    {
${lines.join('\n')}
    };
}
`;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const text = build();
  const same = fs.existsSync(OUT) && fs.readFileSync(OUT, 'utf8').replace(/\r/g, '') === text;
  if (process.argv.includes('--check')) { console.log(same ? 'Khớp map gốc.' : 'LỆCH map gốc.'); process.exit(same ? 0 : 1); }
  if (!same) fs.writeFileSync(OUT, text);
  console.log(same ? 'Không đổi.' : `Đã ghi ${path.relative(ROOT, OUT)}`);
}
