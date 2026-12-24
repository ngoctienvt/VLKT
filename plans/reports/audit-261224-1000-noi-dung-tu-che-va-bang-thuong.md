# Rà soát nội dung tự chế, bảng thưởng và nhiệm vụ

## Đã bỏ hoặc sửa
- Bỏ `quests.json`, `mobs.json`, `sets.json` và bộ đồ khởi đầu tự chế. Mục "Nhiệm Vụ" của NPC nay dùng nhiệm vụ thật của map.
- `drops.json` từ 112 còn 91 bảng; 334 đơn vị không còn trỏ tới bảng rơi không có trong map.
- Mật Tịch: mốc Sư Môn 50 trước đây không trao sách, nay trao thật. Bản lưu cũ được bù khi tải. Bỏ thao tác nhận và luyện bằng vàng tự chế.
- Sự kiện Tinh Anh chỉ chạy khi bật Mở rộng.
- Test Nhanh dùng trang bị chế tạo thật.

## Bảng thưởng
- Chỉ tổng kết phụ bản hiện bảng giữa màn hình: kết quả, DPS từng người, vật phẩm đã nhận và còn dưới đất.
- DPS tính sát thương lên cả quái lẫn boss trong lượt, chia cho thời gian giao chiến; nghỉ quá 5 giây không tính.
- Phần thưởng khác, tiền, kinh nghiệm và điểm chỉ ghi trong khung chat.
- `NetProtocol.Version` lên 15: máy bản cũ không vào chung phòng được.

## Nhiệm vụ
- Sổ Nhiệm Vụ chỉ sáng vàng mục nhận được ngay (cấp, Chuyển Sinh, chuỗi trước). Dã Tẩu, Sư Môn, Bang Hội cũng theo điều kiện thật; Hiệp Khách Hành sáng khi có rương chờ lấy.
- Dấu `?` trên NPC không còn hiện khi bước tiếp theo bị chặn.

## Kiểm tra
- Core: 3081 đạt, 0 lỗi, 0 bỏ qua. Build Godot 0 lỗi.
- Host và 2 máy khách: đạt. Phụ bản Tử Quang Các ải cuối: bảng kết quả, đi nhặt đồ, về thành đều đạt.

## Hồi Sinh Đan
- Chỉ kiếm được khi bật Mở rộng: rương ẩn cho 1 viên, Tinh Anh sự kiện có 20% cho 1 viên.

## File giữ lại
`_tmp/bo-che/` có 6 file đã gỡ. Bốn file trong đó có sửa đổi chưa commit từ trước (`quests.json`, `NpcQuestMarker.cs`, `generate-content.mjs`, `add-revive-item.mjs`).

## Câu hỏi còn mở
1. Khinh Công đang cho né sát thương khi nhảy, map gốc không có. Giữ hay chuyển sang Mở rộng?
