# Phase 4 — Game Core (C# thuần, data-driven)

## Mục tiêu
Hệ thống gameplay dùng chung cho mọi nội dung, có unit test, chạy được headless.

## Việc cần làm
1. **Thuộc tính & công thức** (theo wiki "Nhân Vật và Thuộc Tính" + script): tiềm năng sức mạnh/nội công/thân pháp/gân cốt, ngoại/nội công, ngoại/nội phòng, % tăng/giảm sát thương, phá địch, vô cụ, tốc đánh (tối đa 400), tốc chạy (522/840)... Modifier stack có nguồn (trang bị, buff, dược phẩm).
2. **Combat**: đòn thường, sát thương ngoại/nội/độc, chí mạng, né, aggro quái, chết/hồi sinh, kinh nghiệm, bạc/vàng.
3. **Kỹ năng**: định nghĩa bằng dữ liệu (cast, cooldown, mana, mục tiêu, danh sách hiệu ứng theo cấp 1–10, 3 nhánh, kỹ năng trấn phái); hiệu ứng: damage, heal, buff/debuff, projectile, AoE, dash, summon, aura; hook C# cho kỹ năng đặc biệt.
4. **Buff** framework (thời gian, stack, tick, hoá giải).
5. **Item & trang bị**: ô trang bị, túi đồ, khảm đá, nâng cấp, bộ trang bị, item dùng; bảng rơi đồ.
6. **NPC, hội thoại, shop, nhiệm vụ** (data-driven: điều kiện, bước, phần thưởng).
7. **Phụ bản framework**: hẹn giờ mở, điều kiện vào, ải theo trình tự, giới hạn thời gian, rương, phần thưởng, độ khó (thường/địa ngục theo chuyển sinh).
8. **Tiến trình nhân vật**: cấp, chuyển sinh, sư môn, danh vọng, tích luỹ.
9. **Save model**: nhân vật → JSON có `version`, migrate khi thêm field.
10. AI quái cơ bản (đuổi, đánh, về chỗ), boss dùng state machine/timeline.

Số liệu giữ nguyên bản gốc: mọi chỉ số/công thức lấy từ dữ liệu map và script; không tự cân bằng lại.

## Xác minh
- Unit test cho công thức (đối chiếu số trong wiki/video), kỹ năng mẫu, rơi đồ, save/load round-trip.
