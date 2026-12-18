# C3 — Đóng gói Electron

## Việc cần làm
1. App Electron: chứa engine + render + UI + relay mạng; cùng một phiên bản V8 cho mọi người (quan trọng cho lockstep).
2. Dữ liệu: bước extract chạy lần đầu trên máy mỗi người từ file map + thư mục WC3 của họ (không phát tán asset), hoặc host gửi gói `data/` qua mạng nội bộ của nhóm.
3. Cài đặt đồ hoạ, phím tắt, thư mục save.
4. Kiểm tra phiên bản khi join (hash app + hash data).

## Xác minh
- Cài mới trên máy bạn bè → tạo phòng → join qua Radmin chạy được.
