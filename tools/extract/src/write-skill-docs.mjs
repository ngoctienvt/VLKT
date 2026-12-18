/**
 * Sinh docs/specs/vfx-skill-table.md (bảng duyệt mọi kỹ năng, có cột nguồn số liệu)
 * và docs/specs/monphai-thieulam.md (từ dữ liệu map gốc đã vào skills.json). Không sửa tay hai file này.
 */
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const skills = JSON.parse(fs.readFileSync(path.join(ROOT, 'game/Content/skills.json'), 'utf8'));
const sects = JSON.parse(fs.readFileSync(path.join(ROOT, 'game/Content/sects.json'), 'utf8'));
const ELEM = { Kim: 'Kim', Moc: 'Mộc', Thuy: 'Thủy', Hoa: 'Hỏa', Tho: 'Thổ' };
const pct = v => `${Math.round(v * 100)}%`;
const srcLabel = e => [...new Set(Object.values(e.sources ?? {}).map(v => String(v).split(':')[0].split(' ')[0]))].join('/');

function dmgText(s) {
  const e = s.effects.find(x => x.statScale);
  return e ? `${pct(e.statScale + e.statScalePerLevel)}→${pct(e.statScale + e.statScalePerLevel * 10)}${e.waves > 1 ? ` ×${e.waves}` : ''}` : '-';
}
function rqText(s) { return s.requiredLevelBase || s.requiredChuyenSinh ? `CS${s.requiredChuyenSinh} Lv${s.requiredLevelBase}+${s.requiredLevelStep}/cấp, ${s.skillPointCost}đ` : '-'; }

let t = ['# Bảng kỹ năng & VFX (sinh tự động)', '',
  '> Sinh bởi `tools/extract/src/write-skill-docs.mjs` từ `game/Content/skills.json`. Số hiệu ô, yêu cầu học, mana, hồi chiêu lấy từ JASS map gốc. ' +
  '`Nguồn` ghi "jass" khi bám bảng cấp/handler của map; "description" khi chỉ lấy từ chữ mô tả; phái Côn Lôn đã truy vết handler từng chiêu, 9 phái còn lại ' +
  'là bản nháp tự động (`autoDrafted`) — xem `plans/reports/` để biết phần chưa đối chiếu.', ''];
for (const sect of sects) {
  const list = skills.filter(s => s.sectId === sect.id).sort((a, b) => (a.slot || 99) - (b.slot || 99));
  t.push(`## ${sect.name} (${ELEM[sect.element] ?? sect.element})`, '',
    '| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |', '|---|---|---|---|---|---|---|---|---|---|---|---|');
  for (const s of list) {
    const models = [s.vfx?.castModel, s.vfx?.missileModel, s.vfx?.impactModel, s.vfx?.buffModel].filter(Boolean).join(', ') || '-';
    t.push(`| ${s.slot || '-'} | \`${s.id}\` | ${s.name}${s.isTranPhai ? ' ★Trấn Phái' : ''} | ${s.hotkey || '-'} | ${s.isPassive ? 'Bị động' : 'Chủ động'} | ${rqText(s)} | ${s.manaCost}+${s.manaCostPerLevel} | ${s.cooldown}s | ${dmgText(s)} | ${s.vfx?.archetype || '-'} | ${models} | ${s.effects[0] ? srcLabel(s.effects[0]) : srcLabel(s)} |`);
  }
  t.push('');
}
fs.writeFileSync(path.join(ROOT, 'docs/specs/vfx-skill-table.md'), t.join('\n'), 'utf8');

// ---- Thiếu Lâm ----
const tl = sects.find(s => s.id === 'thieu_lam');
const list = skills.filter(s => s.sectId === 'thieu_lam').sort((a, b) => (a.slot || 99) - (b.slot || 99));
const m = ['# Đặc tả Môn Phái: Thiếu Lâm', '',
  '- **Ngũ hành**: Kim', '- **Trạng thái**: dữ liệu khớp map gốc `Võ Lâm Kỳ Truyện v2.396` (bảng kỹ năng sinh tự động)',
  '- **Nguồn**: `data/raw/war3map.readable.j` (init + level-up + `SKILL_RQ`), `data/raw/abilities.json`; số trong mô tả tiếng Việt là số gốc của map.', '',
  '## 1. Hệ phái đang dùng', '| Hệ phái | Vũ khí | Sát thương chính |', '|---|---|---|',
  ...tl.branches.map(b => `| ${b.name} | ${b.weaponType} | ${b.primaryDamageKind} |`), '',
  '> Mọi hệ phái dùng chung 14 ô kỹ năng của tiền tố `TLTG` trong map gốc. Các nhánh phụ khác của map (TLVT, TLTT…) chưa đưa vào game.', '',
  '## 2. Bộ kỹ năng (ô 1–14 của map gốc)', '',
  '| Ô | Tên | Phím | Loại | Yêu cầu học | Mana Lv1 (+/cấp) | CD | Mô tả gốc (Lv1) |', '|---|---|---|---|---|---|---|---|',
  ...list.map(s => `| ${s.slot || '-'} | ${s.name}${s.isTranPhai ? ' ★' : ''} | ${s.hotkey || '-'} | ${s.isPassive ? 'Bị động' : 'Chủ động'} | ${rqText(s)}${s.prereqSkillId ? `, cần ${s.prereqSkillId} Lv3` : ''} | ${s.manaCost} (+${s.manaCostPerLevel}) | ${s.cooldown}s | ${s.description.replace(/\n+/g, ' / ').replace(/\|/g, '/')} |`), '',
  '## 3. Quy tắc học kỹ năng', '- Cấp nhân vật cần = `base + step × cấp kỹ năng hiện tại`; kỹ năng tiên quyết phải đạt cấp 3.',
  '- Trấn Phái là ô 13, cần Chuyển Sinh 4. Ô 14 trong map gốc không có đường học (cấp bằng cách khác, chưa mô phỏng).',
  '- Bị động cộng chỉ số theo `Base + PerLevel × cấp`; các chỉ số chưa có trong `StatKey` được ghi ở cột `unmodeled` của nguồn kỹ năng.', ''];
fs.writeFileSync(path.join(ROOT, 'docs/specs/monphai-thieulam.md'), m.join('\n'), 'utf8');
console.log('ok');
