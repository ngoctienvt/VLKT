# Báo cáo cuối: làm lại UI/UX Võ Lâm Kỳ Truyện

## Kết quả
Phase 1–7 hoàn thành (trừ màn chết/hồi sinh đang chờ quyết định), phase 8 gần xong (còn playtest bằng người). `dotnet build` 0 lỗi, `dotnet test` 339/339 đạt. Chụp màn hình ở 1920×1080, 2560×1440, 3840×2160 (15 bước mỗi cỡ, không có SCRIPT ERROR), ảnh nằm trong `plans/261217-1550-ui-ux-overhaul/after/`. Không dùng git nên không có commit.

## Đã làm
- P1–2: theme, thành phần dùng chung, tooltip/toast/xác nhận, luồng tiêu đề → chọn nhân vật → sảnh → vào game.
- P3: HUD mới (khung nhân vật, đồng đội, mục tiêu, minimap, nhiệm vụ, thanh kỹ năng, EXP, tiền, menu, chat có `/help`).
- P4: Túi đồ (I), Nhân vật (B), Kỹ năng dạng cây (K) theo ảnh người dùng gửi.
- P5: NPC (thoại, nhiệm vụ, mua/bán, dịch chuyển, phụ bản), Nhiệm vụ (J), Bản đồ (M), Tiến cấp (U), công cụ đổi phái (F8).
- P6: tên + cấp trên đầu theo quan hệ, thanh máu chỉ hiện khi cần, bỏ chữ HP/MaxHP, chữ nổi dùng pool tối đa 40, con trỏ đổi theo mục tiêu (`game/Presentation/ActorOverhead.cs`, `FloatingTextPool.cs`, `CursorManager.cs`).
- P7: menu ESC, cửa sổ Cài đặt (âm lượng, toàn màn hình, VSync, giới hạn FPS, cỡ giao diện, bật/tắt số sát thương) lưu ở `user://settings.cfg`, nút "Cài đặt" ở màn tiêu đề đã bật.
- Mọi công cụ test được giữ (Test Nhanh, lệnh chat, Về Biện Kinh, Lưu, F8).

## Đã làm thêm (đợt 2, theo yêu cầu phiên điều phối)
- Cửa sổ NPC: vùng cuộn có chiều cao tối thiểu và giãn theo cửa sổ, không còn cắt nút.
- Chat: nền đậm hơn, chữ có viền, mờ đi ít hơn khi nhàn rỗi.
- Dấu "!" vàng (nhiệm vụ mới) và "?" xanh (chờ trả) trên đầu NPC và trên minimap.
- Nhãn loot: đồ từ Xanh Dương trở lên luôn hiện, đồ thường chỉ hiện khi đứng gần/rê chuột/giữ Alt; cột sáng cho Hoàng Kim và Bạch Kim.
- Phím tắt đổi được (`UI/Keybinds.cs`, `KeybindsWindow`): lưu trong settings.cfg, báo trùng, khôi phục mặc định; thanh kỹ năng và menu tự đổi nhãn phím.
- Menu ESC có "Phím tắt" và "Thoát ra menu chính" (lưu, ngắt mạng, nạp lại cảnh).
- Bảng kết quả phụ bản thắng/hết giờ (host phát cho cả đội), hạng S/A/B.
- Hướng dẫn lần đầu 5 bước, có "Bỏ qua", tắt được trong Cài đặt.
- Âm thanh UI: mở/đóng cửa sổ, bấm nút, thông báo, dùng file gốc `audio/ui/*.wav` qua `AudioManager.PlayCue`.
- Kiểm co-op 2 instance bằng `-- coop-ui host` / `-- coop-ui client` (cổng 7790): client vào được phòng, mua 3 thuốc và nhận nhiệm vụ, host và client thấy cùng số bạc (99.940), số thuốc (102), nhiệm vụ (1). Khung đồng đội hiện đúng ở cả hai bên.
- Lỗi thật được tìm ra và sửa nhờ phép thử này: `PartyFrames` dùng tên duy nhất `%Name` không chạy với node dựng bằng code, nên client không vào được game khi đã có đồng đội.
- Checklist 8.2 chạy trên ảnh cả 3 độ phân giải (1920, 2560, 3840).

## Chưa làm
- Màn chết/hồi sinh và danh sách huyệt Kinh Mạch thật: đang chờ người dùng quyết định (xem câu hỏi mở).
- Thanh cast: đã dựng khung nhưng chưa có sự kiện Cast để điều khiển.
- Chữ hồi máu/né/exp nổi: pool đã hỗ trợ, nhưng chưa có sự kiện nguồn.
- Kéo sắp xếp túi, tách stack, nút sắp xếp, cửa sổ khảm đá/cường hoá riêng (cường hoá là nút trong cửa sổ Nhân vật).
- Thanh trượt âm lượng "Giao diện" trong Cài đặt.
- Playtest 8.3 với người chưa chơi bản gốc (cần người thật).
- Checklist 8.2 còn các mục chưa kiểm: trạng thái hover/pressed/disabled của mọi nút, tooltip cho mọi ô và chỉ số, xác nhận cho mọi thao tác quan trọng (đã có cho vứt đồ, chuyển sinh, thoát), nút "Thoát ra menu chính" chưa chạy thử bằng tay.

## Đã kiểm chứng thêm
- Chạy game không `ui-capture`: không lỗi script; nạp `settings.cfg` mẫu (vsync tắt, 60 FPS, cỡ 125%, ẩn số sát thương) cho đúng giá trị (log `[UI_SETTINGS]`). Đường lưu (`Save`) chưa được thử bằng thao tác tay trong cửa sổ.
- Ảnh 1920: không có cửa sổ "Tạm nghỉ" lẫn vào các bước khác. Cửa sổ NPC bị cắt nút "Nhận nhiệm vụ" ở cuối danh sách khi nhiều nhiệm vụ (có cuộn).
- Checklist 8.2 chưa chạy đủ: chỉ xem HUD 3840 và vài cửa sổ; các mục còn lại là "chưa kiểm".

## Điểm cần lưu ý
- Giao điểm với plan VFX trong `MainController.cs`: khối cập nhật overhead trong `HandleSnapshot`, `SpawnDamageText`, `UpdateHover` trong `_Process`. `CreateActorVisual` không đổi.
- Danh sách huyệt đạo Kinh Mạch là tự đặt; Kim Xà chỉ hiển thị thông tin vì chưa có action nâng cấp.
- Buff/debuff phía client trống (chưa đồng bộ); chân dung nhân vật là phỏng đoán.
- Ba file BLP lỗi: `FrameButton_khinhcong0/2`, `FrameUI_donghanh_select`.
- Phím G/S là điểm lệch so với 10 ô chính; tên khu vực lấy từ dữ liệu nên còn tên kỹ thuật ("Bãi Train").
- Cổng 7777 đang bị Godot khác giữ, game tự chuyển sang 7778.

## Câu hỏi mở
1. Có muốn thêm cơ chế chết/hồi sinh cho người chơi để làm màn P7.3 không?
2. Danh sách huyệt đạo thật lấy từ đâu để thay danh sách tự đặt?


## Đợt 3
Đã làm: đổi ô/tách stack/sắp xếp túi, cửa sổ Khảm Đá, thanh trượt âm lượng Giao diện, xác nhận mua đắt (>= 5.000 bạc), chạy thật bảng kết quả phụ bản Tàng Kiếm (thắng, 18 giây, 6 ải), bấm thật "Thoát ra menu chính" (về màn tiêu đề, đã sửa 2 lỗi phát hiện khi đó), xem ảnh cắt vùng 3840 (chữ Việt, "!" minimap, thẻ nhiệm vụ NPC).
Chưa làm: thanh thi triển, chữ hồi máu/né/exp (chờ VFX), màn chết/hồi sinh, huyệt Kinh Mạch thật, playtest người; chưa cuộn chuột thật trong cửa sổ NPC (chỉ xem ảnh), chưa rà hover/pressed/disabled từng nút bằng mắt; kéo thả đổi ô và khảm đá bằng chuột chưa thử bằng tay (đã thử qua hành động mạng).


## Đợt 4: chết và hồi sinh
Đã làm: chết/hồi sinh đầy đủ (màn trọng thương, đếm ngược 10 giây, Về thành hoặc Hồi sinh tại chỗ bằng Hồi Sinh Đan, phụ bản chết ở đầu ải và cả đội chết thì thất bại, đồng bộ co-op, khung đồng đội xám, chữ sát thương nhận màu đỏ, `/god` và `/die`). AI quái đánh người chơi vốn đã có từ trước nên chỉ thêm nổi giận khi bị bắn từ xa. Chi tiết và điểm giao với plan VFX nằm trong `plan.md`, mục "Ghi chú đợt 4".
Kiểm chứng: build 0 lỗi, test 347/347; chạy thật cả ba kịch bản (một người, cả đội chết trong phụ bản, co-op 2 instance) không có lỗi script.
Lưu ý: không phạt khi chết vì bản gốc không có (không thấy trong script); 10 giây đếm ngược là giá trị chọn. Hoạt ảnh Death của nhân vật chỉ chạy nếu model có clip Death, tôi chưa xem tận mắt nhân vật nằm xuống. Mô hình Hồi Sinh Đan dùng icon chung.
