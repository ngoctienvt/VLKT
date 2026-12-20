# 06 — Hình, animation, mạng

Chạy cho từng lô của phase 2–5 ngay khi test số liệu đạt, không dồn cuối. Nội dung chi tiết giữ theo [phase 03 của plan cũ](../261218-skill-parity/phase-03-validation.md).

## Mỗi lô

- [ ] VfxLab: `--path game --windowed res://VfxLab.tscn -- mob-cast=<unit>.<slot> aim=<x,z>` hoặc `hero=<phái> cast=<phím>`. Lưu log vị trí, ảnh giữa chiêu; so tâm, góc, tầm, số làn, thời điểm với trace (sai số như `zLQ`, `ziF`).
- [ ] Model, điểm gắn, sequence animation khớp hồ sơ (mục Models) và W3X.
- [ ] Host/peer: hai client, đổi hướng, di chuyển, ngắt, chết, nhiều boss cùng thi triển. Host chốt kết quả và hình học; không random lại, không nhân đôi đòn.

## Định kỳ

- [ ] `castall-smoke sects=<phái>` cho đủ 10 phái sau mỗi lô phase 5; né đòn đơn thì chạy lại một lần và ghi chú.
- [ ] Godot build `game/VLKT.csproj` khi lô đổi code ngoài `game/Core`.

## Phạm vi

Người dùng chốt (20/12/2026): kiểm **mọi ô** boss/quái và **mọi skill phái**, kể cả các ô đã port từ trước. Đến nay mới có khoảng 8 hàm boss chạy VfxLab có log (ziF, zLQ, zlM, zm5…); `castall-smoke` chỉ xác nhận skill phái ra đòn và có sát thương, chưa so hình; host/peer chưa ô nào đạt.

## Để làm được hết mà không quá tốn

- [ ] Tự động hóa VfxLab: một lệnh chạy lần lượt mọi ô của một lô, ghi log vị trí/thời điểm VFX và ảnh giữa chiêu, rồi script so log với fixture trace (tâm, góc, số làn, thời điểm). Chỉ ô lệch mới cần người xem ảnh.
- [ ] Tự động hóa host/peer: chạy host và client trên cùng máy, cùng kịch bản cast, so log hai bên theo cast ID (vị trí, góc, đòn trúng, buff). Lệch nào cũng là lỗi.
- [ ] Bảng trạng thái (phase 1) có thêm cột "đúng hình" và "đồng bộ" cho từng ô.

## Rủi ro

Đây là phần tốn thời gian nhất. Nếu tự động hóa không so được một loại hiệu ứng (animation, model gắn người), loại đó cần người xem ảnh; ghi rõ danh sách.
