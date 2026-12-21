# Phase 1 — Phân loại vật phẩm (`ItemCategory`)

Đã hoàn tất. Xem [kết quả](plan.md).

## Context
Item chưa có trường loại; 451 item rơi vào nhóm "khác". Section cần một nguồn phân loại ổn định, dùng chung cho UI, sort và (sau này) shop/kho.

## Requirements
- Enum `ItemCategory { Equipment, Consumable, Material, Special }` trong Core.
- `ItemDefinition.Category` đọc từ `items.json` nếu có; nếu thiếu thì suy luận bằng một hàm thuần `ItemCategoryRules.Infer(def)`.
- Override thủ công qua dữ liệu (không hard-code id trong C#).

## Files
- Sửa: `game/Core/ItemsInventoryQuests.cs` (thêm property), `game/Core/ContentLoader.cs` (gán Infer khi thiếu).
- Mới: `game/Core/ItemCategoryRules.cs`.
- Sửa extract: script sinh `items.json` trong `tools/extract/src` (tìm bằng grep `items.json`) + file override category, KHÔNG sửa tay `game/Content/items.json`.
- Test mới: `game/Core.Tests/ItemCategoryRulesTests.cs`.

## Steps
1. Viết test cho `Infer`: Slot≠None → Equipment; IsGem hoặc id `mat_` → Material; IsConsumable / Potion / ConsumeBuff / RestoreHp/Mp / GrantChanKhi… → Consumable; còn lại → Special.
2. Cài `Infer`, gán trong ContentLoader.
3. Dump nhóm Special (`node -e` in id + name) để rà; bổ sung override cho nguyên liệu `orig_*`/`dg_*` (vd. da, tơ, thạch) theo mô tả item.
4. Chạy extract build, diff `items.json` chỉ khác trường `category`.

## Validation
`dotnet test game/Core.Tests --filter "FullyQualifiedName~ItemCategory"`; thống kê số item mỗi nhóm trước/sau override.

## Risk / rollback
Sai nhóm chỉ ảnh hưởng hiển thị; rollback = bỏ override.
