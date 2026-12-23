// Tên icon gốc của trang bị zpa(...): oF[ô] hoặc oF[6][loại vũ khí] ghép số ở tham số thứ 14.
export function gearIconPrefixes(jass) {
  const prefixes = { 1: 'TB_non', 2: 'TB_ao', 3: 'TB_quan', 4: 'TB_nhan', 5: 'TB_boi' };
  for (const [, cl, name] of jass.matchAll(/SaveStr\(la,z7w\(oF,6\),(\d+),"(\w+)"\)/g)) prefixes[`6:${cl}`] = name;
  return prefixes;
}

export function gearSlotConstants(jass) {
  const constants = {};
  const head = jass.match(/function vP8p takes nothing returns boolean\r?\n((?:local integer \w+=\$?\w+\r?\n)+)/);
  for (const [, k, v] of head[1].matchAll(/local integer (\w+)=(\$[0-9A-F]+)/g)) constants[k] = parseInt(v.slice(1), 16);
  return constants;
}

export const jassNumber = (x, constants) => constants[x] ?? (x.startsWith('$') ? parseInt(x.slice(1), 16) : Number(x));

// Map gọi các texture này nhưng không đóng gói. "Phi Ngư Thủ" (4043) ghi loại cung + icon 1; lấy icon của món cùng tên (1006).
const NOT_PACKED = { VK_cung_1: 'VK_trienthu_1' };

export function gearIconName(row, prefixes, constants) {
  const kind = jassNumber(row[2], constants), slot = Math.floor(kind / 100);
  const prefix = slot === 6 ? prefixes[`6:${kind % 100}`] : prefixes[slot];
  if (!prefix) throw new Error(`Unknown gear icon kind ${row[2]}`);
  const name = `${prefix}_${jassNumber(row[13], constants)}`;
  return NOT_PACKED[name] ?? name;
}
