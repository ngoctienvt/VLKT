/**
 * Mô tả kỹ năng theo cấp: map gốc (hàm znr) thay ! @ # $ bằng 4 giá trị của cấp hiện tại, & bằng tên ngũ hành ABI_TEXT[giá trị 4].
 */
const SLOT = { '!': 0, '@': 1, '#': 2, '$': 3, '&': 3 };

/** `names`: bảng ABI_TEXT tách bởi dấu phẩy, đánh số từ 1. */
export function fillTemplate(tpl, znr, L, names = []) {
  if (!tpl) return '';
  return tpl.replace(/[!@#$&]/g, ch => {
    const v = znr?.[SLOT[ch]]?.perLevel?.[L - 1];
    return (ch === '&' ? names[v - 1] : v) ?? ch;
  });
}

/**
 * Chỉ giữ các chỗ đổi theo cấp dưới dạng {0}, {1}...; giá trị cố định điền sẵn.
 * Mỗi phần tử values là các giá trị cấp 1..maxLevel nối bằng '|' (giữ skills.json gọn).
 * Trả null khi mô tả không đổi theo cấp.
 */
export function levelTemplate(tpl, znr, names = [], maxLevel = 10) {
  if (!tpl) return null;
  const values = [], index = {};
  const text = tpl.replace(/[!@#$&]/g, ch => {
    if (index[ch] == null) {
      const row = Array.from({ length: maxLevel }, (_, i) => fillTemplate(ch, znr, i + 1, names));
      if (row.every(v => v === row[0])) index[ch] = row[0];
      else { index[ch] = `{${values.length}}`; values.push(row.join('|')); }
    }
    return index[ch];
  });
  return values.length ? { text, values } : null;
}

/**
 * Sửa mô tả lệch công thức JASS thật (override `descriptionFix`), chữ gốc giữ trong skill-sources.
 *   values: { "<i>": { base, perLevel, max? } } → số thứ i của mô tả ở cấp L = base + perLevel × L.
 *   replace: [[từ, thành]] cho con số cố định; không tìm thấy thì báo lỗi để biết mô tả nguồn đã đổi.
 */
export function applyDescriptionFix(description, levels, fix, maxLevel = 10) {
  const swap = text => (fix.replace ?? []).reduce((t, [from, to]) => {
    if (!t.includes(from)) throw new Error(`descriptionFix: không thấy "${from}"`);
    return t.replace(from, to);
  }, text);
  if (!levels) {
    if (fix.values) throw new Error('descriptionFix.values: mô tả không đổi theo cấp');
    return { description: swap(description), levels };
  }
  const values = levels.values.map((row, i) => {
    const f = fix.values?.[i];
    if (!f) return row;
    return Array.from({ length: maxLevel }, (_, k) =>
      +Math.min(f.max ?? Infinity, f.base + f.perLevel * (k + 1)).toFixed(4)).join('|');
  });
  for (const i of Object.keys(fix.values ?? {}))
    if (!(i in levels.values)) throw new Error(`descriptionFix: không có số {${i}}`);
  const text = swap(levels.text);
  return { description: text.replace(/\{(\d+)\}/g, (_, i) => values[i].split('|')[0]), levels: { text, values } };
}
