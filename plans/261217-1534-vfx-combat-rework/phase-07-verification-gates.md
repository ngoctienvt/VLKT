# Phase 7 — Cổng nghiệm thu: đảm bảo combat hoàn chỉnh khi bạn vào test

Trước khi giao cho bạn playtest, mọi cổng tự động dưới đây phải pass. Mỗi cổng bắt một loại lỗi khác nhau.

## 7.1 Test dữ liệu (xUnit, `game/Core.Tests`) — bắt dữ liệu sai/thiếu
Với cả 100 kỹ năng:
- `kind`, `shape`, `vfx.archetype` hợp lệ; chiêu bị động không có đường cast.
- Mọi trường số có `source`; không còn `placeholder` ngoài danh sách bạn đã duyệt.
- Model VFX trỏ tới file tồn tại, hoặc có archetype dự phòng.
- Không có hai kỹ năng khác nhau mang bộ số giống hệt nhau (dấu hiệu còn công thức tạm). Khinh Công dùng chung cho 10 phái nên là một kỹ năng chung, hoặc được miễn.
- Mana/cooldown/range khớp nguồn gốc khi nguồn là `objectData`; giá trị 0 hoặc 1 level từ ability vỏ không được tính là nguồn.

## 7.2 Test mô phỏng từng kỹ năng (xUnit) — bắt cơ chế sai
Test chạy theo bảng cho cả 100 kỹ năng: dựng caster + lưới hình nộm, cast, chạy `Tick` đủ thời gian, rồi khẳng định:
- đúng mục tiêu trúng/không trúng theo shape;
- số đòn/đợt đúng, sát thương > 0 với chiêu tấn công;
- buff/debuff được áp đúng đối tượng và đúng thời lượng;
- dash tới đúng khoảng cách; trap/summon được tạo và hết hạn đúng;
- bị động làm tăng stats và không cast được;
- quái chết do đợt trễ, bẫy, độc vẫn cho EXP/đồ.

## 7.3 Smoke test Godot headless — bắt lỗi runtime
`/castall` cho 10 phái ở headless; fail nếu log có error/exception hoặc chiêu nào không phát Cast event/không sinh node VFX.

## 7.4 Smoke test co-op 2 instance — bắt lỗi đồng bộ
Host + client chạy cục bộ; client cast một chiêu mỗi archetype; khẳng định cả hai nhận Cast/Hit/Buff event giống nhau, client lệch `ProtocolVersion` bị từ chối.

## 7.5 Đo hiệu năng
4 nhân vật spam Trấn Phái trong 30 giây; ghi FPS thấp nhất và số light/hạt cùng lúc vào báo cáo.

## 7.6 Bạn playtest (chỉ sau khi 7.1–7.5 pass)
Với mỗi phái, dùng `/test <phái>`, `/dummies`:
- [ ] Mỗi chiêu chủ động: VFX hiện đúng chỗ, hình nộm trúng nằm trong vùng VFX.
- [ ] Số sát thương hiện ra hợp lý giữa các chiêu cùng tier.
- [ ] Buff/debuff thấy được trên nhân vật/hình nộm và hết đúng lúc.
- [ ] Bị động không có nút cast, chỉ số trong bảng nhân vật tăng.
- [ ] Khinh Công lướt đúng hướng con trỏ.
- [ ] Chơi co-op 2 máy: người kia thấy cùng VFX.
Gallery ảnh trong `saves/skill-gallery/` giúp duyệt nhanh trước khi chơi.

## Báo cáo cuối
`plans/reports/` ghi kết quả từng cổng (lệnh đã chạy, số test pass/fail), danh sách số liệu còn ước lượng, FPS đo được.
