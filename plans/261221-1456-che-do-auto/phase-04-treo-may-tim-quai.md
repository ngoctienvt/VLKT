# Giai đoạn 4: Treo máy, tìm quái và di chuyển

## Mục tiêu
Mức 3 (Treo máy): auto tự chọn quái quanh một điểm neo, di chuyển tới đó, đánh, rồi quay về neo khi hết quái. Không lạc sang vùng khác, không đứng kẹt.

## File
- Mới:
  - `game/Core/AutoPlay/AutoTargetPicker.cs`
  - `game/Core/AutoPlay/AutoMovementRules.cs`: điểm neo, giữ tầm đánh, chống kẹt, danh sách đen.
  - `game/Core.Tests/AutoTargetPickerTests.cs`, `AutoMovementRulesTests.cs`
- Sửa: `AutoPlayBrain.cs`, `game/AutoPlay/AutoPlayDriver.cs` (dùng `SendMoveOrder`, và luồng nhặt đồ sẵn có trong `MainController`).

## Luật
1. **Điểm neo:** vị trí lúc bật mức 3. Bán kính mặc định 20 m, chỉnh được. Không chọn quái nằm ngoài bán kính. Hết quái thì về neo và chờ quái hồi sinh.
2. **Chấm điểm mục tiêu:**
   - Gần hơn thì tốt hơn.
   - Số quái quanh mục tiêu: phái đánh lan được cộng điểm.
   - Chênh cấp: trừ điểm quái cao hơn nhân vật quá N cấp.
   - Tinh anh/boss: tùy chọn né.
   - Bỏ qua quái đang đánh người chơi khác (co-op) và quái thuộc danh sách đen.
   - Quái đang đánh mình luôn được ưu tiên.
3. **Tầm đánh:** phái đánh xa đứng ở khoảng 80% tầm chiêu chính. Phái cận chiến đi vào tâm cụm. Riêng Đường Môn và Minh Giáo Trận Binh đặt bẫy/trận trước rồi đứng trong vùng đó (preset có cờ "giữ quái trong vùng").
4. **Chống kẹt:** nếu sau 2 s vị trí nhích chưa tới 0,5 m dù đang có lệnh di chuyển, đưa mục tiêu vào danh sách đen 10 s. Đường đi dùng `Pathfinder`. Không tìm được đường thì cũng đưa vào danh sách đen.
5. **Lướt và Khinh Công:** chỉ ở mức 3 và chỉ khi máu > 60%, dùng để rút ngắn quãng đường dài.
6. **Nhặt đồ:** tùy chọn, dùng luồng nhặt đồ dưới đất sẵn có, chỉ nhặt trong bán kính neo.
7. **Dừng:** khi hết thuốc và máu dưới ngưỡng nguy hiểm, auto chạy về neo rồi tắt, kèm thông báo.

## Kiểm thử
- Bộ chọn mục tiêu:
  - Quái ngoài bán kính neo không bao giờ được chọn.
  - Quái đang đánh mình thắng quái gần hơn.
  - Có bật né tinh anh thì không chọn tinh anh.
  - Quái trong danh sách đen bị bỏ qua cho tới khi hết 10 s.
- Chống kẹt: đứng yên 2 s khi đang có lệnh di chuyển thì đưa mục tiêu vào danh sách đen.
- Chơi thử: treo 10 phút ở một bãi luyện cấp gần Biện Kinh, ghi số lần kẹt và số quái hạ.
