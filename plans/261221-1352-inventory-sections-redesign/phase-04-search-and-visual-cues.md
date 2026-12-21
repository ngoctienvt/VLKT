# Phase 4 — Tìm kiếm, nhãn phân biệt, sắp xếp theo section

Đã hoàn tất theo phương án không có điểm lực chiến riêng từng món. Xem [kết quả](plan.md).

## Requirements

### Tìm kiếm
- `LineEdit` trên cùng, lọc khi gõ (debounce ~150 ms). So khớp tên **không dấu, không phân biệt hoa thường** ("huyet sat" ↔ "Huyết Sát Lệnh"; xử lý cả đ/Đ).
- Hàm thuần `ItemSearch.Matches(name, query)` trong Core + test.
- Item không khớp: làm mờ (giữ vị trí để không làm loạn kéo thả). Header section hiện "khớp k/n"; section không có kết quả tự thu gọn tạm thời. Esc xoá ô tìm.
- Bộ lọc phụ: độ hiếm tối thiểu; "Đủ cấp dùng".

### Nhãn phân biệt trên ô (`ItemSlot`)
- Viền theo độ hiếm (đã có) — tăng độ đậm cho Tím/Hoàng Kim/Bạch Kim.
- Ô chưa đủ cấp/chuyển sinh: phủ đỏ nhạt.
- Trang bị **tốt hơn đồ đang mặc** cùng slot: mũi tên xanh góc (so bằng `CombatPowerCalculator` nếu có hàm cho một món; nếu không có thì bỏ, ghi vào báo cáo).
- Item **mới nhặt**: chấm sáng, mất khi rê chuột/mở túi lần sau (theo dõi InstanceId ở client, không lưu save).
- Giữ `+N` cường hoá và số lượng chồng.

### Sắp xếp
- `SortBag` sắp theo section trước (thứ tự enum), trong section giữ quy tắc cũ (độ hiếm ↓, tên, cường hoá ↓). Cập nhật test sort hiện có.

## Files
- Mới: `game/Core/ItemSearch.cs`, test tương ứng.
- Sửa: `game/UI/Common/ItemSlot.cs` (badge), `game/UI/Windows/Inventory*.cs`, `game/Core/ItemsInventoryQuests.cs` (`SortBag`).

## Validation
- `dotnet test game/Core.Tests --filter "FullyQualifiedName~ItemSearch|FullyQualifiedName~Inventory"`, rồi toàn bộ.
- Ảnh `UiCapture`: đang tìm kiếm, ô chưa đủ cấp, ô tốt hơn, ô mới.
- Cập nhật `docs/` mục UI hành trang nếu có (grep "Hành Trang" trong docs).
