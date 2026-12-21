# Hành Trang chia nhóm — kết quả 21/12/2026

[Plan](../261221-1352-inventory-sections-redesign/plan.md) · [Ảnh kiểm tra](inventory-sections/)

## Kết quả

- Hoàn thành 4 phase. Giữ một danh sách Bag. Save v2 nâng dung lượng tối thiểu lên 400, tự tăng theo hàng 8 ô và giữ thứ tự.
- UI tái sử dụng ô, mỗi nhóm hiện đúng n+1 ô. Host xác thực ID nguồn và đích. Thả lên món khác đổi chỗ, thả ô trống đưa xuống cuối nhóm. Thả sai nhóm không hỏi vứt đồ. Tab và trạng thái thu gọn lưu trong UiSettings.
- Tìm không dấu sau 150 ms, lọc độ hiếm và cấp, làm mờ ô, Esc xóa tìm kiếm. Chấm vàng theo ID mới của client, phủ đỏ khi thiếu cấp hoặc chuyển sinh. Không hiện mũi tên so đồ vì CombatPowerCalculator chỉ nhận chỉ số tổng.
- Giữ kiểm tra tràn số lượng chồng. Giới hạn mỗi yêu cầu mua thường 1.000 đơn vị để tránh vòng lặp quá lớn từ client. Không giới hạn tổng số ô bằng quy tắc gameplay.
- Chỉ sinh trường category cho 63 ngoại lệ bằng `node tools/extract/src/item-categories.mjs`. Đã đối chiếu 909 bản ghi với Git, không đổi trường khác. Các món còn lại suy luận trực tiếp khi đọc Category để nhận cả dữ liệu bổ sung sau khi nạp sandbox, trang bị và thuốc.

| Danh mục lúc chạy | Suy luận | Sau ghi đè |
|---|---:|---:|
| Trang bị | 2690 | 2690 |
| Tiêu hao | 184 | 185 |
| Nguyên liệu & Đá | 18 | 80 |
| Nhiệm vụ & Đặc biệt | 557 | 494 |

## Kiểm chứng

- 240 test tập trung và 1.874/1.874 test toàn bộ `dotnet test game/Core.Tests` thành công. Build cuối `dotnet build game/VLKT.csproj -v q` thành công. Lần biên dịch lại Core có cảnh báo null sẵn có tại CombatEntity.cs dòng 215.
- UiCapture với tham số `-- ui-capture inventory-sections` dùng save tạm. Ảnh [trống](inventory-sections/1280x720_empty.png), [7 món](inventory-sections/1280x720_rows-7.png), [8 món](inventory-sections/1280x720_rows-8.png), [9 món](inventory-sections/1280x720_rows-9.png), [thu gọn](inventory-sections/1280x720_collapsed.png), [tìm kiếm](inventory-sections/1280x720_search.png). Đã kiểm tra thêm ở 1600×900. Kiểm tra thả qua callback của ô, chưa mô phỏng chuột vật lý.
- Co-op cục bộ qua cổng 7790 với `-- coop-ui host inventory-sections secs=40` và `-- coop-ui client inventory-sections secs=32`. ID, thứ tự, số lượng trùng cả 3 lần sau sort (18 ô), split (19), move (19).
- Mẫu PlayerStateDto với 1.000 món khác nhau và các trường khác mặc định có 188.983 byte trước nén, 25.587 byte sau NetCodec.Pack, giải nén khớp. Gói thực tế phụ thuộc dữ liệu nhân vật. NetCodec.Unpack giới hạn 8 MiB sau giải nén nên túi cực lớn vẫn có rủi ro đồng bộ.

## Test đã cập nhật

Thêm InventoryCapacityTests, ItemCategoryRulesTests, ItemSearchTests và TuLinhAndQuestRewardsGrowAnOccupiedBag. Test cũ cập nhật theo hành vi mới, liệt kê theo tên sau khi sửa.

- CoreTests.cs — Inventory_Move_Split_And_Sort_Bag
- DungeonRewardsTests — NhatPhamChestChoosesOneOfThreeAndPreservesFullBagRewards
- GearCraftingTests — CraftingUsesServerBranchAndDoesNotChargeOnFailure
- PotionBrewingTests — AllTiersSpendOnlyTheirPairAndDeliverCorrectBatch
- RepeatableQuestTests — DaTau_gear_milestone_at_capacity_queues_missing_data
- RingCraftTests — LegacyStackEquipsOnlyOneAndFullBagSwapIsAtomic
- SandboxImportTests — GuaranteedStageLootSurvivesFullBag
- ShopResourceTests
  - MilitaryExchangeUsesGoldAndMeritForActualMaterial
  - LyExchangePrefersRingStorageThenLegacyBag
  - ShopChargesPerPackAndDeliversAllUnits
  - GuildPacksCheckFullCostThenUseBestVoucher
  - FruitUsesBothHerbsWithAutomaticBagGrowth
  - ExchangeDeliversContentsInsteadOfBundle
  - TomeExchangeConsumesFragmentsAtCapacity
  - AssassinWeaponUsesBranchAndOnlyEnhancesAttack
  - ActivityChecksKillsOrderLifetimeAndSpace
  - LifetimeActivitySurvivesSpendingAndFinalRewardGrowsBag
  - RebirthMilestonesAreOrderedAndAtomic
  - ThaiHuExchangeWorksAtCapacity
  - EightDistinctRingsUnlockOnceAndDuplicatesGiveFragments
  - FiveColorPointsChargedOnceAtCapacity

## Ngoài phạm vi

Kho vòng Bát Quái vẫn nằm riêng. Việc thêm dải chỉ đọc vào Hành Trang chưa được chốt.
