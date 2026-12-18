# A2 — Lõi mô phỏng

## Mục tiêu
Thế giới game chạy tất định: unit, order, di chuyển, đánh nhau, buff, timer, trigger.

## Việc cần làm
1. **Vòng lặp tick cố định** (WC3 dùng bước ~0.05 s cho logic, nội suy khi render). Hàng đợi sự kiện có thứ tự ổn định.
2. **Dữ liệu object**: nạp `UnitData/UnitUI/UnitBalance/UnitWeapons/AbilityData/ItemData` của map + `Units\MiscData.txt`, `war3mapMisc.txt`, `war3mapSkin.txt` (hằng số game: armor, attack type, hồi máu...).
3. **Trigger/event**: event unit (chết, bị đánh, cast, vào vùng, nhặt đồ...), event player, timer, rect/region, `TriggerEvaluate/Execute`, điều kiện, filter, thứ tự gọi như game.
4. **Unit**: tạo/huỷ, máu/mana/hồi, armor/sát thương theo bảng attack×armor type, tầm nhìn tối thiểu (fog có thể làm sau), chủ sở hữu, liên minh.
5. **Order + di chuyển**: move/attack/stop/hold/patrol/smart, tìm đường A* trên lưới `wpm` (32 đơn vị) + tránh va chạm unit đơn giản, quay mặt.
6. **Combat**: vòng đánh (backswing, cooldown, projectile), `UnitDamageTarget`, kinh nghiệm, chết/hồi sinh, bounty.
7. **Buff** framework (thời gian, stack, hiệu ứng chỉ số) — dùng cho A3.
8. **Group/enum**: `GroupEnumUnitsInRange/InRect`, thứ tự duyệt ổn định.
9. **Math tất định** (sin/cos/atan2/sqrt bằng bảng hoặc thuật toán cố định), PRNG có seed cho `GetRandom*`.

## Xác minh
- Test headless: kịch bản đánh nhau cố định → kết quả trùng qua 100 lần chạy, trùng giữa 2 máy.
- Đối chiếu sát thương/thời gian đánh với bản ghi oracle.
