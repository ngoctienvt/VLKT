---
phase: 1
title: "Chiêu mẫu CS0 của Tổng Quản Ngoại Viện"
status: completed
dependencies: []
---
# Chiêu mẫu CS0 · Tổng Quản Ngoại Viện

[Kế hoạch](plan.md) · [Cẩm nang dự án](../../docs/specs/vfx-cam-nang-lam-moi-mon-phai.md)

## Mục tiêu

Chọn `boss_n05S_line` ở Tàng Kiếm Sơn Trang để kiểm tra ba hướng bay, độ rõ của từng luồng và giới hạn vùng trúng. Đề xuất dùng **Crescent Wave** cho lớp đạn. Giữ động tác và hiệu ứng báo chiêu gốc khi so sánh. Nếu mẫu làm mất đặc điểm nhận diện của `NMD_tuyykhuc.mdl`, ghép lớp phù hợp hoặc chọn lại mẫu Eteru trước khi triển khai rộng.

## Làm một lần để dùng lại

1. Mở D:\VFX phiên bản 2026.12.12. Xem nhanh blk-crescent-wave, đọc params và events ở src/blocks/catalog/combat.js. Chuyển trực tiếp cách dựng trong src/blocks/combat/crescentWave.js sang preset native của game.
2. Giữ cấu trúc build → update → dispose. Dựng dải đỉnh trong và ngoài theo cung 0,95π, độ dày biến thiên theo sin(πu)^0,6. Chuyển shader crescent-blade với viền sáng, nhiễu fbm và độ mờ theo pha. Giữ lớp crescent-wake dùng hạt instanced, seed riêng, độ trễ và LOD theo mẫu. Ghi nguồn ngay tại mã port.
3. Tận dụng ElementMeshes.BuildCrescent và ElementShaders.Slash của Trận Kim khi phù hợp. Điều chỉnh cho góc nhìn game, giữ cảm giác kiếm khí có độ dày và vệt bay rõ như đạn Côn Lôn. Không thêm sét hay gán hệ Kim chỉ vì dùng hai phái làm chuẩn.
4. Theo SkillVfxDirector → SkillVfxPlayer.LaunchFromHost. Dùng sự kiện host để tránh nhân ba nhánh thành chín. Giữ hướng 0°, −45°, +45°, cao 0,78125 m, rộng 3,125 m, dài 12,5 m, tốc độ 10 m/s theo boss_n05S_line. Luồng xuyên đi tiếp sau khi trúng.

## Duyệt nhanh

- [x] Chạy Godot Mono với `--path game res://VfxLab.tscn -- mob-cast=n05S.line seed=1`. Đã xem ảnh trước và sau ở cùng góc chơi.
- [x] Ba luồng tách rõ ở 0° và ±45°. Triển khai CS0–1 theo yêu cầu làm trọn đợt. [Ảnh mẫu](boss-cs0-cs1.jpg).
