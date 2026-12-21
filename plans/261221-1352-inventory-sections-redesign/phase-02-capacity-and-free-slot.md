# Phase 2 — Dung lượng không giới hạn, luôn đổi được đồ, migrate save

Đã hoàn tất. Xem [kết quả](plan.md).

## Context
`MaxBagSlots = 48` cứng; 10 chỗ ngoài `Inventory` tự so `Bag.Count >= MaxBagSlots`, cộng các nhánh "túi đầy" bên trong `Inventory` (`AddItem`, `TryEquip` khi tách chồng, `TrySplitStack`). Save cũ lưu `MaxBagSlots: 48`.

Quyết định: không giới hạn; khởi đầu 400; tự tăng; đổi đồ không bao giờ thiếu ô.

## Requirements
- `Inventory.DefaultBagSlots = 400`, `BagGrowStep = 8` (một hàng lưới).
- `Inventory.EnsureCapacity(int extra)`: nếu `Bag.Count + extra > MaxBagSlots` thì tăng `MaxBagSlots` theo bội `BagGrowStep`. Gọi trong mọi chỗ thêm phần tử vào `Bag` (`AddItem`, `TryEquip` đổi đồ, `TrySplitStack`, `DeliverStageRewards`, tháo đồ).
- `Inventory.HasFreeSlot(int n = 1)` luôn `true` (giữ hàm để call site đọc rõ ý, một nguồn sự thật nếu sau này muốn giới hạn lại).
- Thay toàn bộ 10 call site sang `HasFreeSlot` / bỏ kiểm tra; xoá các thông điệp "túi đầy" không còn xảy ra.
- `CoopNetworkManager.HasBagSpace` → luôn true (nhặt đồ không bị chặn).
- Tháo đồ (`CoopUiActions` ~dòng 312) và đổi đồ (`TryEquip`) luôn thành công về mặt dung lượng.
- Migrate: `CharacterSaveData.CurrentSaveVersion` +1; `DeserializeAndMigrate` nâng `MaxBagSlots < 400` lên 400 và gọi `EnsureCapacity(0)` để không bao giờ < `Bag.Count`. Không đổi thứ tự `Bag`.

## Tests
- Test mới (`InventoryCapacityTests`): túi 400 món → `AddItem` món mới thành công và `MaxBagSlots` = 408; mặc đồ từ chồng >1 khi đầy; đổi đồ cùng slot khi đầy; tháo đồ khi đầy; tách chồng khi đầy; migrate save 48 → 400; save có 450 món → `MaxBagSlots` ≥ 450.
- ~30 test cũ dùng `MaxBagSlots` nhỏ để kiểm "túi đầy thì từ chối": **không xoá**; sửa khẳng định sang hành vi mới (thao tác thành công, túi tự mở rộng). Liệt kê từng test đã đổi trong báo cáo.

## Files
- Sửa: `game/Core/ItemsInventoryQuests.cs`, `game/Core/SaveModel.cs`, `game/Core/{GearCrafting,GuildShop,NpcCatalog,RebirthReward,RepeatableQuests}.cs`, `game/Net/{CoopNetworkManager,CoopTuLinh,CoopUiActions}.cs`, `game/UI/Windows/NpcDialogWindow.cs`.
- Test: `game/Core.Tests/InventoryCapacityTests.cs` + các test hiện có trong grep `MaxBagSlots`.

## Steps
1. Viết `InventoryCapacityTests` (RED).
2. Cài `EnsureCapacity`/`HasFreeSlot`, sửa nhánh trong `Inventory`.
3. Thay 10 call site (grep `MaxBagSlots` và `Bag.Count *>=`; ngoài `Inventory` phải còn 0).
4. Migrate save.
5. Cập nhật test cũ, chạy toàn bộ `dotnet test game/Core.Tests`.
6. Đo kích thước gói sync inventory với 1000 món, ghi vào báo cáo.

## Risk / rollback
Muốn giới hạn lại sau này: chỉ cần đổi `HasFreeSlot`/`EnsureCapacity`, call site không phải sửa.
