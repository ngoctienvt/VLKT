---
title: "Rà kỹ năng VLKT v2.396 và nâng VFX từng môn phái theo Eteru"
status: pending
priority: P1
created: 2026-12-24
---
# Làm kỹ từng môn phái

**Mở đầu bằng Liệt Diệm Trảm của Minh Giáo Thánh Chiến.** So cạnh sét Côn Lôn và trận Hỏa Minh Giáo để duyệt chất lượng. Khép từng nhánh từ cơ chế đến hình trước khi chuyển nhánh. Phạm vi gồm kỹ năng người chơi, cả bị động, mật tịch, trấn phái và triệu hồi của người chơi. Loại trừ việc cân bằng lại, boss độc lập và nội dung Mở rộng.

## Phạm vi kiểm chứng ngày 24/12

[Danh sách từng chiêu](skills.csv) có 276 ID từ skills.json, 204 chủ động và 72 bị động. [Spec port](../../docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md) ghi đã port 19/19 nhánh. [Kiểm kê 20/12](../261220-2027-port-hoan-thien-he-thong-skill/plan.md) chỉ xác nhận tự động 47 phép gây sát thương ở cấp 1 và 5 tại thời điểm đó. Chưa có căn cứ kết luận các chiêu còn lại sai hay đúng hết.

Dùng [cẩm nang](../../docs/specs/vfx-cam-nang-lam-moi-mon-phai.md) làm chuẩn hình. Giữ phần đạt của Côn Lôn, Trận Binh (Trận Kỳ), Nga My Tục Gia và hai nhánh Ngũ Độc. Đối chiếu [kế hoạch buff](../261222-0845-passive-support-skill-visuals/plan.md) trước khi sửa hiệu ứng bám người. Ưu tiên dưới đây áp dụng cho nhân vật, không thay thứ tự làm boss.

## Phases

| # | Phase | Status |
|---|---|---|
| 1 | [Đối chiếu danh sách và dựng mốc so sánh](phase-01-start.md) | Pending |
| 2 | [Lịch 19 nhánh và chiêu mẫu](phase-02-tung-mon-phai.md) | Pending |
| 3 | [Nghiệm thu mỗi nhánh và toàn bộ](phase-03-nghiem-thu.md) | Pending |

## Điều kiện hoàn thành

- [ ] Danh sách khớp map, giải trình mọi chênh lệch. Mỗi ID có bằng chứng gameplay và quyết định VFX độc lập.
- [ ] Mỗi nhánh có ảnh trước/sau, kiểm tra sát thương hoặc trạng thái, co-op và hiệu năng. Mục bị chặn vẫn để mở.
- [ ] Bộ test cuối đạt. Ghi rõ môi trường chưa thử và các sai khác còn lại.
