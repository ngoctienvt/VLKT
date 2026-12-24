# Giai đoạn 2: Ngắm chiêu diện rộng đúng hình

## Vấn đề hiện tại
- `DecideOffensiveRotation` luôn đếm quái quanh **mục tiêu**. Chiêu nổ quanh bản thân (`SelfCircle`, ví dụ Sư Tử Hống 9,4 m, Vô Thường Côn Pháp 6,3 m) phải đếm quanh **nhân vật**. Đếm sai thì chiêu có thể ra khi quái chưa tới, hoặc không ra dù đang bị vây.
- Chiêu đặt điểm dùng trung bình vị trí quanh mục tiêu, không phải điểm trúng nhiều nhất.
- Chiêu đường thẳng và hình quạt chưa xét hướng.

## File
- Mới: `game/Core/AutoPlay/AoeHitPredictor.cs`, `AoeHitPredictorTests.cs`.
- Sửa: `AutoRotationRules.cs`, `AutoComboPlanner.cs`, `AutoSequence.cs` nếu đang đếm riêng.

## Việc
1. `Predict(chiêu, cấp, vị trí người, danh sách quái)` trả về điểm ngắm và số quái trúng, theo `SkillShape` và `Cast.Targeting`. Dùng lại `SkillHitShapeResolver.Inside` để kết quả khớp với combat.
2. Vòng tròn đặt điểm: thử tâm tại từng quái và giao điểm của từng cặp vòng tròn, chọn điểm trúng nhiều nhất trong tầm chiêu. Hòa thì chọn điểm gần mục tiêu hơn.
3. Đường thẳng, hình quạt: thử hướng tới từng quái và hướng giữa từng cặp.
4. Tính theo vị trí quái lúc chiêu trúng: cộng thời gian ra chiêu nhân tốc độ, dừng ở tầm đánh của quái.
5. Thay chỗ đếm ở xoay vòng, combo và ngưỡng bộc phát. Giữ `AoeSkillThreshold` người chơi đã đặt.
6. Chiêu diện rộng không đủ quái vẫn được dùng như chiêu đơn, đúng hành vi hiện nay.

## Kiểm thử
- Chiêu quanh thân: 4 con quanh người, mục tiêu ở rìa → đếm 4. Quái quanh mục tiêu nhưng ngoài bán kính quanh người → đếm 0.
- Vòng tròn 3,1 m với 5 con: tìm đúng điểm trúng nhiều nhất.
- Kết quả dự đoán khớp với đòn thật của `CombatWorld` khi quái đứng yên, chạy qua mọi chiêu diện rộng có trong `skills.json`.
