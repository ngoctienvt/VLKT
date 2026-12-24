---
phase: 1
title: "Đối chiếu nguồn và chốt mẫu"
status: pending
priority: P1
dependencies: []
---
# Kiểm kê trước khi sửa

1. So [CSV](skills.csv) với [bản 19/12](../261218-skill-parity/hero-baseline.csv), bảng học, mã phép, handler và mô tả trong map. Kiểm tra riêng nga_my_tg_01 (Vọng Nguyệt Tâm Pháp) và thieu_lam_vt_03 (La Hán Quyền) vắng ở CSV cũ. Xác minh chênh lệch tên nhánh trong [inventory](../../docs/content-inventory.md) như Kiếm Tôn, Huyết Nhân. Chỉ thêm khi map có bằng chứng. Ghép bằng ID và slot, tránh gộp chiêu trùng tên.
2. Đọc [spec](../../docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md) và [hướng dẫn trace](../../docs/jass-analyzer.md). Dùng `node tools/extract/src/dump-skill-sources.mjs --show <PREFIX> <slot>` rồi `node tools/jass-analyzer/cli.mjs trace --adapter vlkt --ability <code> --level <L>`. Đối chiếu war3map.named.j theo hàm. Chạy vlkt-compare-traces.mjs với trace cùng phiên bản ở cấp 1, 5 nếu hợp lệ. Bổ sung cấp tối đa, ngưỡng đổi công thức và trường hợp có điều kiện. Trace rỗng cần xem nhánh kích hoạt.
3. Mỗi ID ghi map_code, handler_trace (hàm, cấp, điều kiện, số kỳ vọng), core_test (tên test hoặc cách tái hiện). So điều kiện học, mana, hồi, gồng/ngắt, tầm, chọn mục tiêu, loại sát thương, hệ số chỉ số, số đợt, xác suất, cộng dồn, thời hạn, giải trừ, trang bị và tương tác bị động. Mô tả quyết định phạm vi, JASS quyết định số. Mâu thuẫn ghi cả hai vào notes, đánh blocked và chuyển chiêu khác.
4. Chụp bản đang chạy trước sửa. Đọc [quy tắc override](../../vfx-custom/README.md) và [cấu hình](../../vfx-custom/overrides.json). steps/adds trong CSV đếm khóa trực tiếp theo ID# tại ngày kiểm kê. Số 0 vẫn có thể dùng models (Côn Lôn), buffs, events hoặc model gốc. Lần theo đường phát thực tế.
5. Ghi vfx_action = giữ / thêm lớp / thay / không cần hình, eteru_src = file và kỹ thuật dùng hoặc lý do bỏ, captures = ảnh và thời điểm. Bị động thuần chỉ số cần chứng cứ Core và lý do miễn hình. Bị động có proc phải xem lúc kích hoạt.

- [ ] Chốt danh sách, ghi nguồn và các mục còn nghi vấn. Giữ nguyên lịch sử khi cập nhật CSV.
- [ ] Có ảnh mốc sét, trận Hỏa và Liệt Diệm Trảm cùng camera, nền và mức đồ họa. Hai cột gameplay/vfx dùng pending, blocked, pass độc lập. Chỉ chuyển pass sau nghiệm thu tương ứng.
