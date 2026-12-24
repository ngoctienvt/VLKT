---
phase: 3
title: "Nghiệm thu từng nhánh và kiểm tra cuối"
status: pending
priority: P1
dependencies: [2]
---
# Phiếu nghiệm thu

Áp dụng lặp lại cho từng nhánh ở bước 2. Cuối cùng tổng hợp toàn bộ [CSV](skills.csv).

- [ ] **Dữ liệu và Core.** Khi sửa dữ liệu kỹ năng hoặc script extract, chạy lần lượt `node --test tools/extract/src/mob-skill-functions-loader.test.mjs`, `node tools/extract/src/build-skills.mjs`, `node tools/extract/src/build-mob-skills.mjs`. So diff theo ID, không sửa JSON sinh tự động. Chạy `dotnet test game/Core.Tests --filter "FullyQualifiedName~<TestClass>"` cho luật liên quan. Build `dotnet build game/VLKT.csproj -v q` khi đổi mã Godot.
- [ ] **Đúng hình và nhịp.** Dùng tools/vfx-lab-sheet.ps1 với -Hero sectId:branch. Chụp lấy đà, trúng, tan và đợt cuối nếu nhiều đợt. So host với hình trên nền sáng, tối và dốc. Quy đổi khoảng cách JASS / 64 sang mét, phân biệt đường kính và bán kính. Đặt tâm cọc sát trong và ngoài biên, thử cả hai bên luồng. Kiểm mục tiêu di chuyển, hụt, ngắt gồng, chết, zoneend, giải buff và kích hoạt lại. Không để hình gây hiểu nhầm sau hủy.
- [ ] **Trong game.** Godot `castall-smoke sects=<sectId>`. So số lần trúng và nạn nhân theo quy tắc từng chiêu. Nếu nghi né ở đòn đơn, chạy lại một lần và lưu cả hai kết quả. Với hỗ trợ, kiểm đúng người, chỉ số và thời gian hoàn trả. Ghi log chẩn đoán ID, cấp, thời điểm, mục tiêu, đợt, preset và sai lệch trong _tmp/ khi triển khai. Chép kết luận vào CSV trước khi dọn log.
- [ ] **Đồng bộ.** Host `castall-smoke sects=<sectId> startat=24`, sau 7 giây client `join-smoke watch secs=75`. So thứ tự đợt, vị trí, người mang, thời điểm hủy. Ghi rõ nếu chỉ chạy cùng máy.
- [ ] **Hiệu năng.** Cùng máy, camera, mục tiêu và tổ hợp nặng nhất, chạy riêng `bench=<phím> quality=High` rồi Low trước/sau. Ghi GPU, FPS và mức giảm. Low vẫn thấy biên và hướng khi tắt đèn động. Nếu tụt lặp lại, giảm khói, hạt hoặc chi phí shader rồi đo lại. Giữ hình cũ nếu chưa đạt, không thay đổi gameplay để giảm tải.
- [ ] **Chốt.** Chạy toàn bộ `dotnet test game/Core.Tests` một lần cuối đợt triển khai. Rà diff, ghi số pass/blocked/pending từng nhánh, nguồn, ảnh, kết quả co-op và trường hợp chưa thử. Nếu preset chung đổi, kiểm lại các nhánh dùng chung. Khi cần lùi, chỉ gỡ ánh xạ mới và khôi phục phần đã sửa từ bản trước của đợt.
