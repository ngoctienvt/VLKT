# C1 — HUD và frame FDF

## Việc cần làm
1. HUD kiểu WC3 bằng HTML/CSS đè lên canvas: chân dung, máu/mana, thanh lệnh 4×3 (kể cả spellbook), túi đồ 6 ô, tooltip (lấy từ SLK/`BlzGetAbilityTooltip`), minimap, chat, tin nhắn hệ thống, dialog (`DialogCreate`), text tag.
2. **Giả lập FDF**: parser FDF + TOC (`dl\ek_frame.toc/.fdf`, `MySimpleButton`, `mybar`, `BoxedText` trong w3x) và FrameDef mặc định từ CASC; native `BlzCreateFrame`, `BlzGetFrameByName`, `BlzFrameSetVisible/Text/Texture/AbsPoint/Size/Enable`, event frame (click) → gửi qua lockstep như lệnh người chơi.
3. Chỉ máy cục bộ hiển thị theo khối `GetLocalPlayer` — đã đúng do mỗi client chạy script của chính mình.
4. Phím tắt và điều khiển như WC3 (chuột phải đi/đánh, A-click, phím kỹ năng).

## Xác minh
- Mọi frame custom của map hiện đúng vị trí so với ảnh chụp bản gốc.
