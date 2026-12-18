# C2 — Lockstep qua Radmin VPN

## Mô hình
Giống WC3: mọi client chạy toàn bộ mô phỏng; chỉ gửi **lệnh người chơi** (order, cast, chọn frame, chat, dữ liệu sync). Host là một máy trong mạng Radmin (IP dạng 26.x.x.x).

## Việc cần làm
1. Host chạy relay WebSocket (trong app Electron), client join bằng IP Radmin + cổng. Lobby: chọn slot, màu, bắt đầu.
2. Lệnh gắn số tick thực thi (độ trễ lệnh ~100 ms); tick chỉ chạy khi đã có lệnh (hoặc "không lệnh") của mọi người.
3. Seed PRNG chung, cùng thứ tự nạp dữ liệu, cùng phiên bản app (kiểm tra hash data khi join).
4. Checksum trạng thái mỗi 1–2 s; lệch → dừng, xuất replay + dump trạng thái để tìm tick lệch.
5. `GetLocalPlayer` trả player của chính client; dữ liệu cục bộ (file save, kích thước màn hình) phải qua sync trước khi ảnh hưởng mô phỏng.
6. Replay = seed + danh sách lệnh → phát lại headless (dùng cho debug và test hồi quy).
7. Người chơi thoát/rớt mạng: tiếp tục như WC3 (unit ở lại, chia sẻ quyền điều khiển nếu map làm vậy).

## Xác minh
- 2–4 máy qua Radmin chơi 1 giờ không lệch checksum; replay phát lại khớp.
