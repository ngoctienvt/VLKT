# Làm lại UI/UX Hành Trang: chia section, tự mở rộng, tìm kiếm

Status: done — hoàn tất 4 phase ngày 21/12/2026. [Báo cáo, ảnh và kết quả kiểm thử](../reports/implementation-261221-1410-inventory-sections.md)
Owner files: `game/Core/ItemsInventoryQuests.cs` (Inventory), `game/UI/Windows/InventoryWindow.cs`, `game/Core/SaveModel.cs`

## Mục tiêu (outcome)

- Hành trang chia thành 4 section theo loại vật phẩm, mỗi section là một lưới riêng có tiêu đề + số lượng.
- Mỗi section tự mở rộng theo số vật phẩm, luôn chừa **đúng 1 ô trống ở cuối** section đó.
- **Không giới hạn dung lượng.** Sức chứa khởi đầu 400 ô và tự tăng khi cần — người chơi không bao giờ gặp "túi đầy".
- **Luôn đổi được đồ**: mặc/tháo/đổi trang bị, nhận thưởng, mua, ghép đồ không bao giờ thất bại vì thiếu ô trống.
- Dễ phân biệt (màu độ hiếm, dấu "mới", "tốt hơn đồ đang mặc", "chưa đủ cấp"), dễ tìm (ô tìm kiếm không dấu), dễ quan sát (cuộn, thu gọn section).

## Quyết định (người dùng chốt 2026-12-21)

1. Không giới hạn dung lượng; `MaxBagSlots` mặc định 400 (save cũ 48 → 400) và tự tăng thêm khi đầy.
2. 4 section: **Trang bị · Tiêu hao · Nguyên liệu & Đá · Nhiệm vụ & Đặc biệt**.
3. Bỏ hàng 8 "ô nhanh" phía trên.
4. Đổi đồ không bao giờ bị chặn vì thiếu ô.

## Hệ thống ngoài túi (không thành section)

- **Dã Tẩu**: là chuỗi nhiệm vụ, đã có trong cửa sổ Nhiệm Vụ (J), nút "[ Nhiệm Vụ Dã Tẩu ]". Vật phẩm Dã Tẩu yêu cầu là item thường trong túi → nằm trong section tương ứng. Các id `orig_36..38` là nút NPC, không phải vật phẩm trong túi.
- **Vòng Bát Quái (Thái Hư)**: lưu riêng trong `Progression.CraftResources["bat-quai:*"]` ("kho vòng Bát Quái"), **không** nằm trong túi. Hiện chỉ thấy số lượng khi đổi ở NPC; chưa có chỗ xem trong UI.

## Hiện trạng trước khi triển khai

- `Inventory.Bag` là một `List<ItemInstance>` phẳng, `MaxBagSlots = 48`. UI cố định 8 ô "hàng trên" + lưới 8×5.
- Lọc hiện có chỉ làm mờ ô, không gom nhóm.
- Item chưa có trường phân loại: 909 item = 431 trang bị, 21 tiêu hao, 6 đá khảm, 451 "khác" (330 `orig_*`, 109 `dg_*`, 11 `mat_*`).
- 10 chỗ tự kiểm tra `Bag.Count >= MaxBagSlots` (GearCrafting, GuildShop, NpcCatalog ×2, RebirthReward, RepeatableQuests, CoopNetworkManager.HasBagSpace, CoopTuLinh, CoopUiActions tháo đồ, NpcDialogWindow) + `Inventory.AddItem/TryEquip/TrySplitStack`. ~30 test đặt `MaxBagSlots` nhỏ để thử "túi đầy".
- Save serialize nguyên `Inventory` → save cũ mang `MaxBagSlots: 48`.

## Hướng thiết kế

1. **Lưu trữ giữ một `Bag` phẳng**; section là view tính từ `ItemCategory`. Không đổi format save/sync.
2. **Phân loại bằng dữ liệu**: `ItemDefinition.Category`, sinh bởi extract + override; fallback suy luận.
3. **Dung lượng tự tăng**: mọi đường thêm item đi qua `Inventory`, tự nâng `MaxBagSlots` khi đầy; mọi gate "cần ô trống" thành luôn qua. `MaxBagSlots` chỉ còn là con số hiển thị/khởi đầu.
4. **UI**: tab section bên trái + ô tìm kiếm trên cùng; "Tất cả" xếp dọc các section trong `ScrollContainer`, header thu gọn được.

## Phases

| # | Phase | Phụ thuộc | File |
|---|-------|-----------|------|
| 1 | Phân loại vật phẩm (`ItemCategory`) | — | [phase-01-item-category.md](phase-01-item-category.md) |
| 2 | Dung lượng không giới hạn, luôn đổi được đồ, migrate save | — | [phase-02-capacity-and-free-slot.md](phase-02-capacity-and-free-slot.md) |
| 3 | Cửa sổ Hành Trang mới (section, tab, cuộn, kéo thả trong section) | 1, 2 | [phase-03-sectioned-inventory-window.md](phase-03-sectioned-inventory-window.md) |
| 4 | Tìm kiếm, nhãn phân biệt, sắp xếp theo section | 3 | [phase-04-search-and-visual-cues.md](phase-04-search-and-visual-cues.md) |

Đã rà soát các đường thêm đồ, sửa kiểm tra dung lượng và thao tác thả sai nhóm, xác minh bằng Core, UiCapture và co-op. Không hiện mũi tên so đồ theo điều kiện dự phòng của phase 4. Kho Bát Quái vẫn tách riêng.

## Acceptance criteria

- Mỗi section hiển thị đúng các item thuộc loại đó; ô thứ n+1 luôn trống và nhận thả, kể cả khi n chia hết cho 8.
- Không còn đường nào trả "túi đầy" / "cần ô trống" do dung lượng: thêm item, mặc đồ (kể cả từ chồng >1), tháo đồ, đổi đồ cùng slot, tách chồng, mua NPC/bang, ghép đồ, thưởng chuyển sinh, Tử Linh, nhiệm vụ lặp — mỗi trường hợp có test với túi đã 400+ món.
- Save cũ (`MaxBagSlots: 48`) tải lên thành 400, không mất/đổi thứ tự item.
- Kéo thả trong một section đổi chỗ đúng; kéo sang section khác bị từ chối.
- Gõ "huyet sat" tìm ra "Huyết Sát Lệnh"; item không khớp bị làm mờ.
- Coop: client thấy cùng thứ tự với host sau move/sort/split; nhặt đồ không bị chặn (`HasBagSpace`).
- `dotnet test game/Core.Tests` xanh; build `game/VLKT.csproj` sạch; ảnh `UiCapture` cửa sổ mới.

## Rủi ro

- Bỏ giới hạn làm mất ràng buộc "cần ô trống" của map gốc (shop `RequireFreeSlot`, Tử Linh…) — đã được người dùng chấp nhận.
- Túi rất lớn làm save/sync phình: sync gửi cả `Bag` → đo kích thước gói với 1000 món; nếu quá lớn thì ghi lại để xử lý riêng.
- Phân loại 330 item `orig_*` cần rà tay; fallback có thể xếp sai vào "Nhiệm vụ & Đặc biệt".
- Vài trăm `ItemSlot` → phải pool ô, không tạo lại mỗi `Refresh`.

## Câu hỏi chưa chốt

1. Vòng Bát Quái (kho riêng, hiện không xem được) có cần hiển thị trong Hành Trang không — ví dụ một dải chỉ-đọc ở cuối section "Nguyên liệu & Đá"? Chưa đưa vào phase nào.
