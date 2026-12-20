# 03 — Hàm ngẫu nhiên: mở rộng đối chiếu, rồi port 31 hàm

Mục tiêu: hàm dùng `GetRandom*` cũng có kiểm tra tự động, thay vì test viết tay từng hàm.

## Cách kiểm (người dùng chốt 20/12/2026)

So biên, không khớp từng lần rút số. Ví dụ hàm rơi 10 thiên thạch trong bán kính 5 m: kiểm đủ 10 viên, viên nào cũng trong 5 m, đúng nhịp thời gian. Cho mọi giá trị ngẫu nhiên lấy mức nhỏ nhất rồi lớn nhất; hai đầu phải khớp trace JASS. Cách này đủ bắt sai bán kính, sai số viên, sai thời gian.

## Mở rộng công cụ (làm trước)

- [ ] Trace mỗi hàm hai lần với `--rng min` và `--rng max`; fixture ghi cả hai (số đòn, thời điểm, hệ số, vị trí) và đánh dấu trường nào là khoảng.
- [ ] `BossTraceParityTests` chạy Core với bộ sinh ngẫu nhiên tương ứng (cận dưới, cận trên) và so từng đầu. Với giá trị nằm giữa (góc, điểm rơi), kiểm Core luôn trong khoảng trace qua nhiều seed.
- [ ] Phân loại cách hàm dùng số ngẫu nhiên (điểm rơi, góc lệch, chọn mục tiêu, xác suất hiệu ứng) và ghi vào `index.json`, để biết kiểu kiểm nào áp dụng.
- [ ] Test cho phần mở rộng trong `jass-analyzer.test.mjs` và một test Core cho bộ sinh cận dưới.

## Port

- 15 hàm ngẫu nhiên có sát thương trước, theo họ.
- 16 hàm ngẫu nhiên không sát thương trong kịch bản chuẩn: xem hồ sơ để biết cần điều kiện gì (điểm rơi ngẫu nhiên trượt mục tiêu, cần mục tiêu đứng gần hơn), rồi đặt kịch bản riêng trong fixture.
- Chỗ nào host phải chốt giá trị ngẫu nhiên cho VFX (như `zi8`, `z2w`) thì giữ cách làm protocol hiện có.

## Kiểm đóng phase

31 hàm có fixture min/max và qua test; mỗi kiểu ngẫu nhiên có ít nhất một test nhiều seed.

## Rủi ro

Bộ sinh của Core có thể rút số theo thứ tự khác JASS, nên chỉ so được biên và khoảng. Đây là giới hạn đã chấp nhận; ghi vào docs.
