# Phase 6 — UI trong thế giới 3D

> Làm sau khi chốt với plan VFX ai sở hữu `CreateActorVisual` và `SpawnHitVfx` trong `MainController.cs`. Tốt nhất là tách phần hiển thị actor ra file riêng trước.

## 6.1 Tên và thanh máu trên đầu
- Tách thành `game/Presentation/ActorOverhead.cs`, dùng `Sprite3D` + `SubViewport` hoặc shader billboard, để thanh máu luôn quay về camera và có nền, viền.
- Bỏ chữ `HP/MaxHP` trên đầu quái. Chỉ hiện tên kèm cấp; số máu xem ở khung mục tiêu.
- Màu tên theo quan hệ: người chơi trắng, đồng đội xanh lá, NPC vàng nhạt, quái thường trắng, tinh anh tím, boss cam. Quái cao hơn mình 10 cấp thì tên đỏ.
- Thanh máu chỉ hiện khi actor bị thương, đang được chọn hoặc rê chuột. Ẩn khi ở xa quá 40m. Thanh máu đồng đội luôn hiện.
- NPC có biểu tượng chức năng hoặc dấu nhiệm vụ (!/?) trên đầu.

## 6.2 Số sát thương và chữ nổi
- Dùng pool, tối đa 40 chữ cùng lúc.
- Phân loại: sát thương thường (trắng), bạo kích (vàng cam, to, nảy), sát thương nhận vào (đỏ), hồi máu (xanh lá "+"), né (xám "Né"), miễn nhiễm, kinh nghiệm và bạc nhận được.
- Chữ bay lệch ngẫu nhiên để không chồng lên nhau. Dùng font Theme có viền.

## 6.3 Vòng chọn và con trỏ
- Vòng chọn dưới chân: xanh cho đồng minh, đỏ cho kẻ địch, vàng cho NPC, thay cho torus luôn hiện. Rê chuột lên actor thì actor sáng viền (shader `selection_outline` đã có).
- Con trỏ đổi theo ngữ cảnh: mặc định, tấn công (kiếm), nói chuyện (bong bóng), nhặt (bàn tay), không đi được. Dùng art gốc nếu có.

## 6.4 Vật phẩm rơi
- Nhãn tên theo màu phẩm chất, nền mờ, xếp không đè lên nhau. Phím Alt để hiện tất cả nhãn.
- Món hiếm (Hoàng Kim, Bạch Kim) có cột sáng.

## File
`game/Presentation/ActorOverhead.cs`, `FloatingTextPool.cs`, `CursorManager.cs`. Sửa `MainController.cs` (gọi các lớp trên thay cho code nội tuyến).

## Kiểm chứng
- Đứng giữa bãi 20 quái, FPS không giảm quá 5% so với trước.
- Chữ sát thương không chồng lên nhau khi đánh AoE.
