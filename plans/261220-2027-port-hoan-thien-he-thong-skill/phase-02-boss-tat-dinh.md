# 02 — Boss tất định có sát thương (43 hàm)

Mục tiêu: port các hàm không dùng `GetRandom*` và có sát thương trong kịch bản chuẩn. Đây là phần quy trình đã chạy được hoàn toàn bằng hồ sơ + fixture.

## Thứ tự lô

1. Các họ trong `index.json` trước: `z2L` (z22, z2i, z2g, z2H), `zLj` (zH6, zLe, zLs), `sjr6` (zL1, zLo), `ziU` (ziy, ziT), `gvlo5` (zlm, znM), `zBI` (z_B, z_O). Chỉ lấy thành viên tất định; thành viên ngẫu nhiên chờ phase 3.
2. Sau đó theo điểm giống của hàm mẫu, cao trước: hàm có mẫu ≥ 0,6 rẻ nhất.
3. Mỗi lô khoảng 10 hàm, ưu tiên hàm phủ nhiều ô thiếu.

## Mỗi hàm

1. Đọc hồ sơ `data/raw/boss-briefs/<fn>-<hex>.md`. Đọc thêm `war3map.named.j` chỉ khi hồ sơ chưa đủ.
2. Viết định nghĩa bằng `createMobSkillFunction`, gán bằng `add-boss-function-to-mob-overrides.mjs <fn>`.
3. Ghi fixture `vlkt-boss-trace-fixtures.mjs <fn>`.
4. Nếu Core thiếu cơ chế: thêm trường chung, test đúng số riêng, ghi vào `docs/jass-analyzer.md` hoặc spec liên quan.

## Mỗi lô

- `node --test tools/extract/src/mob-skill-functions-loader.test.mjs`, `build-skills.mjs`, `build-mob-skills.mjs`; diff `mob-skills.json` chỉ có ô của lô; `skills.json` không đổi.
- `dotnet test --filter "FullyQualifiedName~BossTraceParity"`, rồi bộ đầy đủ.
- Chạy lệnh trạng thái; ghi log lô vào thư mục plan.

## Kiểm đóng phase

43 hàm có fixture và qua test đối chiếu; khống chế (choáng, phong bế, chậm) đối chiếu với mục "Control and damage calls" của hồ sơ, vì trace không ghi buff.

## Rủi ro

- Kịch bản chuẩn (3 mục tiêu cách 400) có thể không kích hoạt mọi nhánh. Hàm có nhánh theo khoảng cách hay số mục tiêu: thêm biến thể kịch bản vào fixture (tham số `distance`, `targets`) thay vì bỏ qua.
- Nhiều hàm cần một trường Core mới giống nhau: gom thành một thay đổi chung trước lô, không làm riêng từng hàm.
