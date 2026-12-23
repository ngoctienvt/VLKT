# Kinh nghiệm hạ quái và boss

Mã: `game/Core/KillExperience.cs` (luật), `game/Net/CoopKillExperience.cs` (chia cho đồng đội). Test: `KillExperienceTests`.

**Cố ý khác map gốc theo yêu cầu người dùng (22/12/2026). Đừng sửa ngược về JASS.** Hàm gốc `oHd6` cho 0 kinh nghiệm khi người chơi CS3+ hạ quái cấp gốc ≤ 100, nên 161/165 boss không cho gì.

## Công thức

1. Bậc: CS0 là cấp (1–100). CS1+ là `100 + (CS − 1) × 30 + min(90, cấp) / 3`, phép ngược của `z85`. Dùng cấp và CS của thực thể lúc chạy.
2. Gốc: `800 + 12 × bậc + 0,6 × bậc²`. Hai số hạng đầu là của map gốc.
3. Nhân hệ số loại: quái ×1, Tinh Anh ×10, boss ×25.
4. Nhân hệ số CS người chơi của map gốc: 1 / 0,6 / 0,5 / 0,4 / 0,3 / 0,2 / 0,1 (CS6+).
5. Trần khi dưới cấp 100: giá trị lớn hơn giữa quái ngang bậc người chơi và 50% kinh nghiệm lên cấp kế.
6. Nhân `(1 + ExpBonusPct)`, tính sau trần. Quái Thái Hư cộng thêm `1.000 × hệ số CS`.

7. Nhân đôi khi cộng vào nhân vật, xem mục dưới. `KillExperience.For` trả về số trước khi nhân đôi.

## Nhân đôi mọi nguồn kinh nghiệm

Theo yêu cầu người dùng (23/12/2026), mọi kinh nghiệm nhân vật nhận được ×2 để lên cấp nhanh hơn: hạ quái, nhiệm vụ, phụ bản, sự kiện, yến tiệc, vật phẩm và kinh nghiệm Hoá Cảnh.

- Hệ số nằm ở `ExperienceRate.Multiplier`. `ProgressionState.AddExp` tự nhân, nên nơi gọi truyền số gốc.
- Luật và dữ liệu giữ số gốc. Chỗ hiển thị dùng `ExperienceRate.Of`; mô tả lấy từ map được sửa số lúc nạp (`ApplyToDescriptions`).
- Vì nhân sau trần ở bước 5, một lần hạ dưới cấp 100 cho tối đa 100% kinh nghiệm lên cấp kế, chưa tính thưởng.
- Kinh nghiệm cần để lên cấp, tỉ lệ đổi Hoá Cảnh 100:1 và điểm kỹ năng thu thập không đổi.

## Người nhận

- Quái thường: chỉ người hạ.
- Boss và Tinh Anh: thêm mọi đồng đội còn sống trong 40 m, cùng khu. Mỗi người nhận đủ phần của mình.
- Cọc gỗ, mộc nhân, tháp canh (`isStaticDummy`) và rương, trận môn, tế đàn, cơ quan (`isObject`, đặt tại `import-sandbox-dump.mjs`) không cho kinh nghiệm.
- Cao Thủ Tây Hạ (`n0DJ`) có cho, dù map gốc thì không. Nó vẫn không tính vào số quái đã hạ của trận.

## Cấp 100

Mọi kinh nghiệm nhận ở cấp 100, kể cả từ nhiệm vụ, đổi sang kinh nghiệm Hoá Cảnh theo tỉ lệ 100:1 như `Vs7`; phần đổi được bằng 1 thì bỏ. Vật phẩm cộng thẳng kinh nghiệm Hoá Cảnh cũng ×2 (20.000 thay vì 10.000).

## Kiểm tra trong Godot

`exp-smoke` (bản Debug): chạy Godot với `--headless --path game -- exp-smoke`, mã thoát 0 là đạt.
