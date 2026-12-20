# 04 — Hàm phụ thuộc trạng thái, skill phái dùng lại, ô thiếu còn lại

Mục tiêu: đóng hết 97 ô thiếu, 3 inline-review và 12 ô ngoài inventory.

## Việc

- [ ] 12 hàm `needs-spec` dùng lại skill phái (`zo7`, `zOF`, `zBX`, `zcv`, `zF6`, `zFm`, `zFt`, `zmF`, `zmk`, `zOK`, `zoo`, `zow`): gán theo cách `vo_dang_tg_09`/`n030` và `zcq` đã làm. Đối chiếu FE boss với hệ số phái; kiểm cấp skill boss dùng.
- [ ] 1 hàm tất định không sát thương và mọi hàm còn lại có lỗi hay thiếu dữ liệu trong trace: đọc code, dựng trạng thái cần thiết (mục tiêu đã lưu, buff có sẵn) bằng `extra` của `createTracer`, rồi ghi fixture như phase 2.
- [ ] 74 lời gọi bổ sung ở 13 ô đa hướng: kiểm từng hướng thực thi thật, giữ thứ tự và tham số theo audit.
- [ ] 3 dòng inline-review và 12 ô ngoài inventory: xác định nguồn; port hoặc ghi lý do không áp dụng.
- [ ] 196 unit không có assignment (mục phase 01 của plan cũ): xác nhận qua trigger, AI, đổi dạng; ghi kết quả.

## Kiểm đóng phase

Audit: `missing` = 0, `inline-review` = 0. Báo cáo handler không còn `needs-spec`.
