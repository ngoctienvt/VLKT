# Phase 3 — Cửa sổ Hành Trang chia section

Đã hoàn tất. Xem [kết quả](plan.md).

## Context
`InventoryWindow` (205 dòng) dựng 48 `ItemSlot` cố định. Cần layout động theo section, cuộn được, kéo thả trong section.

## Layout
```
┌ Hành Trang ───────────────────────────────── [I] ┐
│ [🔍 Tìm vật phẩm...        ] [Độ hiếm ▾] [Sắp xếp]│
├──────────┬───────────────────────────────────────┤
│ Tất cả   │ ▼ Trang bị (23)                        │
│ Trang bị │ ▢▢▢▢▢▢▢▢ / ▢▢▢▢▢▢▢□   (□ = ô trống cuối) │
│ Tiêu hao │ ▼ Tiêu hao (5)                          │
│ Nguyên   │ ▢▢▢▢▢□                                  │
│  liệu    │ ▶ Nguyên liệu & Đá (41)  (đã thu gọn)   │
│ Đặc biệt │ ▼ Nhiệm vụ & Đặc biệt (3)               │
│          │ ▢▢▢□                                    │
├──────────┴───────────────────────────────────────┤
│ Bạc 12.345  Vàng 67                     72 món    │
│ [Khảm Đá] [Mật Tịch] [Nhân Vật] [Cổ Mẫu] [Linh Điêu]│
└──────────────────────────────────────────────────┘
```
- Tab trái: chọn một section → chỉ hiện section đó (lưới cao hơn); "Tất cả" → xếp dọc mọi section.
- Mỗi section: header (tên, số lượng, nút thu gọn, trạng thái lưu trong `UiSettings`), `GridContainer` 8 cột.
- Số ô hiển thị = `max(8, ceil((n+1)/8)*8)`; ô thứ n+1 luôn trống (nhận thả); ô thừa sau đó cũng trống. Có thể hiện đúng n+1 nếu muốn gọn — chọn khi review ảnh.
- Kích thước cửa sổ cố định (~ 8 cột + tab, cao ~ 8 hàng), phần lưới nằm trong `ScrollContainer`.

## Requirements
- Tách file: `InventoryWindow.cs` (khung, tab, footer), `InventorySectionView.cs` (header + lưới một section, pool `ItemSlot`), `InventoryWindowBinding.cs` hoặc partial cho bind/tooltip/kéo thả. Mỗi file < ~250 dòng.
- Pool ô: tái dùng `ItemSlot`, chỉ thêm khi thiếu, ẩn khi thừa — không tạo lại toàn bộ mỗi `Refresh`.
- Kéo thả: `CanDrop` chỉ chấp nhận item cùng section. Thả lên item B → gửi `move` với chỉ số toàn cục của B trong `Bag`; thả lên ô trống cuối → chỉ số của item cuối section (+0, vì `TryMoveBagItem` chèn trước) — cần thêm test Core cho "chuyển xuống cuối nhóm" và có thể bổ sung tham số `afterInstanceId` nếu chỉ số toàn cục không biểu diễn được.
- Giữ nguyên hành vi: chuột phải dùng/mặc, Shift+trái tách, kéo ra ngoài vứt, tooltip.
- Nút "Sắp xếp" chuyển lên thanh trên.
- **Bỏ hàng 8 "ô nhanh"** (`TopRowSlots`, divider) — đã chốt.
- Footer hiện số món đang có (vd. "72 món"), không hiện "x / y ô" vì túi không giới hạn; `MaxBagSlots` không hiển thị.
- Không còn ô khoá (`SetLocked`) trong hành trang.

## Files
- Sửa: `game/UI/Windows/InventoryWindow.cs`, `game/UI/UiSettings.cs` (trạng thái thu gọn + tab đang chọn).
- Mới: `game/UI/Windows/InventorySectionView.cs`, phần bind tách riêng.
- Có thể sửa: `game/Core/ItemsInventoryQuests.cs` (`TryMoveBagItem` hỗ trợ "sau item X").

## Validation
- Build `game/VLKT.csproj`.
- Chạy game, mở túi với debug loadout nhiều item; chụp `UiCapture` các trạng thái: túi trống, mỗi section 7/8/9 item (kiểm ô trống cuối khi đầy hàng), section thu gọn.
- Coop: host + client, kéo đổi chỗ, xác nhận thứ tự đồng bộ.

## Risk
Chỉ số toàn cục khi client chưa nhận sync mới có thể lệch → ưu tiên gửi InstanceId đích thay vì chỉ số.
