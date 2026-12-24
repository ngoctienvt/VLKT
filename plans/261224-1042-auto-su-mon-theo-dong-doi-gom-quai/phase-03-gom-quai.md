# Giai đoạn 3: Gom quái thông minh

## Mục tiêu
Trước khi ra chiêu diện rộng, chạy ngang để quái đuổi theo, đứng vào chỗ khiến quái tụ đúng hình chiêu, rồi mới đánh.

## File
- Mới: `game/Core/AutoPlay/AutoPullPlanner.cs`, `AutoPullSizer.cs`, test tương ứng, `game/Core.Tests/AutoPullSimulationTests.cs`.
- Sửa: `AutoPlayBrain.cs`, `AutoPlayState.cs`, `AutoPlayConfig.cs`, `AutoPlayWindow.cs`.

## Bốn bước

**1. Quyết định có gom hay không.** Chỉ gom khi mọi điều sau đúng:
- Có chiêu diện rộng đã học, đang bật, đủ nội lực và hồi xong trước lúc quái tụ.
- Dự đoán số quái trúng sau khi gom đạt ngưỡng đánh lan và nhiều hơn số trúng nếu đánh ngay.
- Thời gian gom không quá 8 giây.
- Máu từ 70% trở lên.

**2. Chọn đường và số con.**
- Đường đi qua cách quái tối đa 12 m (tầm phát hiện 14 m, trừ hao 2 m).
- Điểm tụ phải nằm trong **80% tầm kéo tính từ chỗ đứng gốc của từng con** (22,4 m với quái 28 m). Con nào không thỏa thì bỏ khỏi lượt gom.
- Đường và điểm tụ phải đi được theo `Pathfinder`, không cắt ngang tường.
- Quái khác loại nằm trong tầm phát hiện dọc đường tính là nguy hiểm, không tính là lợi.
- Chấm điểm: số quái trúng ÷ (thời gian gom + thời gian quái tụ). Chọn điểm cao nhất.

**3. Chọn chỗ đứng theo hình chiêu và tầm đánh của quái.**

| Chiêu | Quái cận chiến | Quái tầm xa |
|---|---|---|
| Nổ quanh thân, bán kính đủ phủ vòng quái | Đứng giữa, để quái vây quanh | Đứng giữa nếu bán kính phủ được khoảng 7 m; nếu không thì bỏ gom |
| Vòng tròn đặt điểm nhỏ | Vượt qua đàn rồi quay lại, để quái dồn về một phía | Như bên trái, dự đoán không đủ thì bỏ gom |
| Đường thẳng, hình quạt | Chạy thẳng rồi quay lại, quái xếp hàng phía sau | Như bên trái |
| Bẫy, trận (preset có `KeepMobsInZone`) | Đặt trước ở điểm tụ, rồi dẫn quái qua | Như bên trái |

**4. Đợi và ra chiêu.** Ra chiêu khi số trúng dự đoán đạt mục tiêu, hoặc không tăng thêm trong 1 giây. Buff bộc phát dùng ngay trước chiêu chính. Trong lúc gom không đánh lẻ, trừ khi phải tự vệ.

## Tự chỉnh số con
- Bắt đầu ở ngưỡng đánh lan (mặc định 3), giới hạn 2–8, nhớ theo loại quái trong phiên.
- Xong một lượt mà máu thấp nhất trên 70%: tăng 1.
- Máu thấp nhất dưới 45% hoặc phải uống thuốc: giảm 1.
- Hết thuốc máu: tối đa 3 con.

## Hủy gom ngay
- Máu dưới 50%, hoặc mất hơn 20% trong 3 giây: đánh luôn những con đã tới.
- Bị choáng, trói, hoặc kẹt đường.
- Một con sắp quá tầm kéo: quay về phía chỗ đứng gốc của nó.
- Không gom quái đang đánh người khác hoặc boss.

## Giao diện
Mục "Gom quái cho chiêu diện rộng": Bật, Tắt (mặc định, người dùng chốt 24/12/2026); và số con tối đa. Chỉ hiện khi nhánh có chiêu diện rộng. Áp dụng cho Luyện tại chỗ và Sư Môn; khi theo đồng đội thì mặc định tắt.

## Kiểm thử
- Mô phỏng bằng `MobAiController` thật: gom 4 con cách nhau 10–18 m, không con nào chuyển sang `ReturnHome`, chiêu trúng ít nhất 3.
- Điểm tụ cách chỗ gốc 23 m bị loại, 22 m được nhận.
- Quái tầm xa với chiêu bán kính 3,1 m: không gom.
- Máu 69% không bắt đầu gom; đang gom mà còn 49% thì hủy.
- Số con tăng, giảm đúng theo các mốc trên.
- Chơi thử có và không gom, 10 phút mỗi lần, ở ba nhánh: Thiếu Lâm Tục Gia (quanh thân), Côn Lôn Thiên Sư (đặt điểm), Minh Giáo Trận Binh (trận).
