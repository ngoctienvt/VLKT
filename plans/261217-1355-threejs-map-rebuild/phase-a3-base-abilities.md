# A3 — Kỹ năng gốc theo thứ hạng

## Mục tiêu
Làm 365 loại kỹ năng gốc mà map dùng, theo mức độ dùng thực tế.

## Thứ hạng hiện tại (trọng số = số unit/item mang + 3× `UnitAddAbility`)
`AIat` 1258 · `ANcl` 471 · `Avul` 273 · `Aspb` 225 · `AInv` 138 · `Abli` 71 · `Aloc` 71 · `AOae` 39 · `Amim` 38 · `AIab` 36 · `Ault` 34 · `Aneu` 31 · `Awan` 23 · `Abun` 22 · `AIde` 21 · `AHbh` 18 · `Arsk` 18 · `Aens` 18 · ... Top 132 phủ 90%.

## Việc cần làm
1. Khung kỹ năng: đọc field từ `AbilityData.slk` (DataA..I, cooldown, mana, range, area, buff, target type), vòng cast (cast point, channel, backswing), event `SPELL_CAST/EFFECT/CHANNEL/FINISH/ENDCAST`.
2. Nhóm 1 — kỹ năng "khung" do script điều khiển: `ANcl` (Channel), `Aspb` (spellbook), `Aloc`, `Avul`, `AInv`, `Amim`, `Aneu`... phần lớn gameplay nằm trong script → làm sớm, lợi nhiều.
3. Nhóm 2 — bonus chỉ số của item: `AIat`, `AIab`, `AIde`... (đơn giản, nhiều).
4. Nhóm 3 — kỹ năng có hành vi riêng: choáng, làm chậm, aura, triệu hồi, tên lửa... theo thứ tự trọng số.
5. Công cụ: `ability-coverage.json` cập nhật tự động (đã làm/chưa, trọng số).

## Xác minh
- Mỗi kỹ năng nhóm 3 có test headless + so với bản ghi oracle.
