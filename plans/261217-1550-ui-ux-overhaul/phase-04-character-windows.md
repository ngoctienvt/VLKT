# Phase 4 — Cửa sổ nhân vật: Nhân Vật (B), Hành Trang (I), Kỹ Năng (K)

## Quy ước chung cho mọi cửa sổ
- Khung `GameWindow`: tiêu đề, nút ? (mở hướng dẫn ngắn), nút X. Kéo được, nhớ vị trí. ESC đóng.
- Mở B và I cùng lúc thì hai cửa sổ xếp cạnh nhau, không đè lên nhau.
- Rê chuột lên mọi ô và chỉ số đều có tooltip.

## 4.1 Hành Trang (I)
- Nền `FrameUI_InventoryBackground3`: lưới 8 cột. Số ô lấy theo dữ liệu túi (48 ô theo plan trước), các ô thừa bị khoá.
- Mỗi `ItemSlot` có icon, viền màu phẩm chất, số lượng ở góc, "+7" nếu đã cường hoá.
- Chuột phải để dùng hoặc mặc. Kéo thả để đổi chỗ hoặc kéo sang ô trang bị. Shift + chuột trái để tách chồng. Kéo ra ngoài để vứt (hỏi xác nhận).
- Tooltip vật phẩm: tên theo màu phẩm chất, loại và vị trí mặc, yêu cầu (cấp, CS, phái; đỏ nếu chưa đạt), chỉ số, đá khảm, mô tả, giá bán. Giữ Shift để so sánh với món đang mặc (mũi tên xanh/đỏ).
- Hàng dưới: Bạc, Vàng, nút Sắp xếp, nút Khảm Đá và Cường Hoá (mở cửa sổ con dựng theo `FrameUI_KhamDa`, `FrameUI_CuongHoa2`).

## 4.2 Nhân Vật (B)
- Nền `FrameUI_Character`: 6 ô trang bị mỗi bên (Vũ khí, Nón, Áo, Quần, Nhẫn, Kim Xà, Thú Cưỡi, Mật Tịch…). Model 3D nhân vật ở giữa (SubViewport), xoay được bằng chuột.
- Tab **Thuộc tính**: chỉ số chia nhóm (Cơ bản, Tấn công, Phòng thủ, Đặc biệt). Mỗi chỉ số có tooltip giải thích ý nghĩa, ví dụ "Phá địch: bỏ qua x% phòng thủ".
- Tab **Tiềm năng**: 4 chỉ số gốc. Nút +1/+5/+10 mặc định thêm vào "điểm chờ", kèm xem trước chỉ số sau khi cộng (màu xanh). Có nút Xác nhận và Huỷ để tránh cộng nhầm.
- Hiện tên phái và nhánh đầy đủ (không phải `thieu_lam`), cấp, CS, lực chiến.

## 4.3 Kỹ Năng (K)
- Bố cục 3 cột nhánh và một hàng Trấn Phái, dùng khung `FrameUI_SkillFrameH*`.
- Mỗi ô kỹ năng là icon lớn kèm cấp "7/10". Chưa học thì xám, đủ điều kiện nâng thì có dấu "+" phát sáng. Không đủ điều kiện thì ổ khoá, tooltip ghi lý do ("Cần cấp 60").
- Tooltip kỹ năng: tên, loại (chủ động hoặc bị động), tầm, vùng, hồi chiêu, nội lực, mô tả hiệu ứng cấp hiện tại và cấp sau.
- Kéo icon ra thanh hành động (phase 3).
- Điểm kỹ năng còn lại hiện nổi bật ở đầu cửa sổ.

## File
`game/UI/Windows/InventoryWindow.cs`, `CharacterWindow.cs`, `SkillsWindow.cs`, `EnhanceWindow.cs`, `SocketWindow.cs`, cùng `.tscn`. Bổ sung action trong `CoopNetworkManager`: `ActionMoveItem`, `ActionSplitStack`, `ActionDropItem`, `ActionUnequip`.

## Kiểm chứng
- Kéo thả, mặc, tháo và dùng thuốc đều hoạt động ở host và ở client co-op.
- Tooltip so sánh hiện đúng chênh lệch.
- Cộng tiềm năng rồi Huỷ thì không mất điểm.
