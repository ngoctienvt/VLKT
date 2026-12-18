# A5 — Lưu / tải nhân vật

## Bối cảnh
Map lưu bằng Preload: `PreloadGenClear/Start` → nhiều `Preload(...)` → `PreloadGenEnd(file)`; tải bằng `Preloader(file)` (file là JASS chạy lại, gọi `SetPlayerName`/`BlzSetAbilityTooltip` để trả dữ liệu). Có "KEY PASS" và `InitGameCache("0X0092847A1.w3v")`.

## Việc cần làm
1. Giả lập hệ file Preload: ghi vào thư mục người chơi (ví dụ `Documents\VLKT\CustomMapData\...`, giữ nguyên đường dẫn tương đối như WC3).
2. `Preloader`: parse file như JASS và chạy các lệnh trong đó (đúng như game).
3. Tìm hàm lưu/tải trong script (từ các lời gọi trên), viết lại tên dễ đọc trong bản đồ tên.
4. Nhập file save cũ của WC3: copy từ `Documents\Warcraft III\CustomMapData\` → kiểm tra tải ra đúng nhân vật.
5. Lockstep: file chỉ có trên máy của chính người chơi → đồng bộ dữ liệu tải lên qua kênh mạng (như `BlzSendSyncData` của game) trước khi script dùng.

## Xác minh
- File save cũ (nếu có) tải ra cùng cấp, đồ, kỹ năng như trong WC3.
- Lưu bằng bản mới → tải lại ra giống hệt.
