# Phase 5 — Cửa sổ thế giới: NPC, Shop, Nhiệm Vụ, Bản Đồ/Phụ Bản, Tiến Cấp

## 5.1 Hội thoại NPC
- Khung `FrameUI_NPCMenu*`: chân dung NPC bên trái, tên và chức danh, lời thoại chạy chữ (bấm để hiện hết).
- Bên dưới là danh sách lựa chọn dạng nút có icon: Nhiệm vụ, Mua bán, Dịch chuyển, Vào phụ bản, Chức năng đặc biệt. NPC chỉ có một chức năng thì mở thẳng chức năng đó.
- Dịch chuyển hiện tên khu vực thật và chi phí, không hiện `TeleportZoneId`.

## 5.2 Cửa hàng
- Nền `FrameUI_NPCShop2`: lưới hàng hoá có icon, giá có icon bạc/vàng. Món không đủ tiền mua thì giá đỏ.
- Mua: chọn số lượng (1, 10, tối đa) rồi xác nhận nếu tổng tiền lớn.
- Bán: mở Hành Trang cạnh bên, kéo món vào shop hoặc chuột phải để bán. Có mục "Mua lại" cho 10 món vừa bán.

## 5.3 Sổ Nhiệm Vụ (phím J, mới)
- Nền `FrameUI_NhiemVu`: danh sách bên trái chia nhóm (Chính tuyến, Phụ, Hằng ngày, Đã xong), chi tiết bên phải (mô tả, mục tiêu có tiến độ, phần thưởng có icon, NPC trả nhiệm vụ). Nút "Theo dõi" để đưa lên HUD, nút "Tìm đường" để đánh dấu trên minimap.
- NPC có nhiệm vụ hiện dấu "!" vàng (nhận) hoặc "?" (trả) trên đầu và trên minimap (phối hợp phase 6).

## 5.4 Bản Đồ và Phụ Bản (M)
- Tab **Bản đồ**: ảnh minimap phóng lớn, các khu vực bấm được để dịch chuyển (nếu cho phép), vị trí người chơi và NPC chính.
- Tab **Phụ bản**: thẻ cho 15 phụ bản, mỗi thẻ có ảnh, tên, yêu cầu (cấp, CS; đỏ và ổ khoá nếu chưa đạt), số ải, thời gian, phần thưởng tiêu biểu. Nút Thường và Địa Ngục, Địa Ngục bị khoá nếu chưa đạt CS. Khi co-op, nút ghi "Mời đội vào".

## 5.5 Tiến Cấp (U/L tách tab)
- Một cửa sổ có 4 tab: **Chuyển Sinh**, **Hoá Cảnh** (U), **Kinh Mạch** (L), **Kim Xà**.
- Mỗi tab dùng art gốc (`FrameUI_hoacanh*`, `FrameUI_KinhMach`, `KM0_*`/`KM1_*`). Mỗi tab hiện trạng thái hiện tại, cấp tiếp theo cho gì, yêu cầu và vật phẩm cần (đủ thì xanh, thiếu thì đỏ), nút thực hiện kèm xác nhận.
- Kinh Mạch: sơ đồ huyệt bấm được trên hình người, thay cho nút cứng "Nâng Huyệt Bách Hội".
- Mọi thao tác đi qua action mạng (phase 1.4).

## File
`game/UI/Windows/NpcDialogWindow.cs`, `ShopWindow.cs`, `QuestLogWindow.cs`, `WorldMapWindow.cs`, `ProgressionWindow.cs` (4 tab, mỗi tab một file con). Sửa `MainController.cs` để thêm marker nhiệm vụ trên đầu NPC.

## Kiểm chứng
- Nói chuyện với từng loại NPC (shop, nhiệm vụ, dịch chuyển, phụ bản, chuyển sinh) và đi hết luồng của nó.
- Phụ bản chưa đủ điều kiện không bấm được, tooltip ghi lý do.
- Tiến cấp ở client co-op: host nhận đúng kết quả.
