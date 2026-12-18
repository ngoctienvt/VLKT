# Phase 5 — Chế độ test + Côn Lôn làm mẫu

## 5.1 Chế độ test trong game (thứ bạn sẽ mở khi test)
Lệnh chat hoặc phím debug, chỉ bật ở bản dev:
- `/test <phái>`: đổi phái, học mọi kỹ năng cấp tối đa, mana vô hạn, không hồi chiêu.
- `/dummies`: sinh lưới hình nộm cố định quanh nhân vật (trước, sau, hai bên, xa), hiện vòng bán kính chiêu đang trỏ.
- `/castall`: tự cast lần lượt mọi kỹ năng của phái, ghi log mỗi chiêu (cast event, số hit, buff, lỗi) và chụp màn hình vào `saves/skill-gallery/<phái>/<chiêu>.png`.
- `/reset`: hồi đầy hình nộm, xóa buff/bẫy/triệu hồi.
- Mọi lệnh gửi qua host như các lệnh khác (`RpcRequest...`), để chơi co-op không lệch trạng thái.

## 5.2 Smoke test Godot headless
- Xác nhận có bản Godot 4.7 .NET chạy được bằng dòng lệnh (máy hiện chỉ thấy wrapper npm `godot-cli`). Nếu chưa có, đây là bước bạn cần cài.
- Script chạy `/castall` cho cả 10 phái ở chế độ headless, thoát với mã lỗi khác 0 nếu log có error hoặc chiêu nào không phát Cast event / không sinh node VFX.
- Headless dùng renderer giả nên không chụp được ảnh; gallery ảnh chạy ở cửa sổ thường.

## 5.3 Côn Lôn đầu-cuối
Côn Lôn được chọn làm mẫu vì chỉ có một prefix gốc (`CLTS`), roster ít tranh cãi, và phủ được nhiều cơ chế khó:
- sét nhiều đợt rơi xuống vùng đích (Thiên Lôi Phù, Cuồng Lôi Phù, Oanh Lôi Phù, Ngũ Lôi Chính Pháp Phù gọi 5 luồng sét) → kiểm tra `waves`, sát thương trễ, `CombatDamageSink`, VFX `MultiWaveAoE`;
- buff chủ động (Ngự Phong Quyết) → `AuraBuff`, `BuffEvent`;
- bị động (Thái Ất Tâm Pháp, Lôi Tế, Phong Tế, Dương Sa Quyết) → bị động thật, không cast; Lôi Tế tăng sát thương kỹ năng lôi;
- Khinh Công → `DashTrail`.
Việc làm: hoàn thành overrides, số liệu có nguồn, VFX cho 10 chiêu Côn Lôn; chạy đủ các cổng ở phase 7 chỉ cho Côn Lôn. Bạn xem gallery + chơi thử bằng `/test con_lon`, phản hồi trước khi nhân rộng.
Lưu ý: Trấn Phái Côn Lôn hiện là Dương Sa Quyết (bị động) do generator chọn theo vị trí; xác nhận lại chiêu Trấn Phái thật từ dữ liệu gốc.

## Nghiệm thu
- Bạn duyệt Côn Lôn (cảm giác đánh, VFX, số liệu).
- Rút kinh nghiệm cập nhật lại overrides/archetype trước phase 6.
