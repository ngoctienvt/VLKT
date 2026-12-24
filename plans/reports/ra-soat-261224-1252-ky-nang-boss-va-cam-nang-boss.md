# Rà kỹ năng boss và cẩm nang boss

## Kết quả
- Phạm vi: 162 boss có bộ chiêu, 4 ô (Tức thì, Theo hướng, Nhắm vị trí, Đòn đánh). So bằng cách chạy hàm JASS (`jass-analyzer trace`) rồi đối chiếu số lần trúng, thời điểm, hệ số sát thương với Core.
- 34 định nghĩa hàm boss: 14 sửa, 20 tạo mới. Thêm 32 ô chiêu còn thiếu, gỡ khóa đặt nhầm ở `n0BS.line` và `n0DW.instant`.
- Lỗi thường gặp đã sửa: bề rộng đạn ghi bằng bán kính, tốc độ đạn gấp đôi, đẩy lùi bị ghi thành Choáng (`zFf`), chuỗi nổ theo bước bị làm thành đạn bay (`z2E`, `zLq`), thiếu đòn phụ.
- Core: kéo một mục tiêu có khoảng dừng từng đẩy nạn nhân ra xa; đạn dò (`ProbeTravel`) nay dừng khi rìa đạn chạm địch theo `bUj74`. Luật đạn dò cũng áp cho kỹ năng Côn Lôn 11 của người chơi.
- Hình `znY` (n0CB, n0E4): đủ 3 loạt kim, trước chỉ vẽ loạt đầu.
- Test cũ sửa kỳ vọng theo JASS: `ConLonSkillRulesTests`, `BossMovingZoneBatchTests`, `BossRemainingHandlersTests`, `MobBossAreaSkillTests`.

## Cẩm nang boss
- `BossInfoPanel` hiện khi chọn boss; thu gọn được và nhớ trạng thái. Máy khách tự tính chỉ số từ loại boss, chuyển sinh, hệ: không đổi giao thức.
- Wiki F5 dùng chung nguồn mô tả.

## Kiểm tra
- Core: 3.214 đạt, 0 lỗi. Loader: 5 đạt. `game/VLKT.csproj` build 0 lỗi.
- Ảnh trong game 1920×1080 và 1280×720 (`ui-capture boss-info`), chơi đơn, Tử Quang Các ải 1 và 3.
- Chưa chạy: phòng co-op hai máy; chưa đánh thử từng boss trong game.

## Rà nốt các ô chưa kết luận (đợt 2)
- Cách so: mỗi chiêu chạy trên lưới 153 mục tiêu ở cả mã JASS lẫn Core, đếm số lần trúng từng mục tiêu trong 7 giây, tắt đẩy lùi. Chiêu ngẫu nhiên chạy 24 lần mỗi bên.
- 293 ô không ngẫu nhiên: 291 khớp hoàn toàn. Hai ô còn lại không phải lỗi port: `z2d` (n0FE) lệch 2/2634 đòn, đều ở mép xa của tầm trúng; `zFq` (n0EU) xem mục dưới.
- 252 ô có thành phần ngẫu nhiên: tổng số đòn và phân bố khớp trong phạm vi nhiễu mẫu; các ô lệch nhiều nhất đã đọc mã.
- 9 hàm không gây sát thương đọc tay, khớp: `z2A`, `zl8`, `zH2`, `zHP`, `zLB`, `zgA`, `zHH`, `z2M`, `z2K`. Bẫy `zO9` cũng đọc tay, khớp.
- Đã sửa:
  - `z2L` (n050 ba ô, n0FD.point), `z26`, `zi2`, `zoo`: vùng trúng là đĩa tròn quét từng bước, trước tính bằng hình chữ nhật. `n050.line` từng trúng 3 đạn ở chỗ map gốc chỉ trúng 1.
  - `zBE`, `zgI`, `zBT`: tầm bay ngắn hơn map gốc đúng bằng khoảng lệch lúc xuất phát (50–80wc3).
  - `zoo`: quãng bay 792wc3 (66 bước), không phải 800.
  - `ProbeTravel` (`znS`, Côn Lôn 11): đạn dò nổ ở đúng bước 25wc3 đầu tiên chạm địch.
- `n050` và `n054.line` viết tay: số liệu khớp JASS sau khi sửa.
- Công cụ trace: thêm nguồn ngẫu nhiên tự cấp, cờ loại đơn vị của boss, tham số `null/true/false`.
- Kiểm tra: Core 3.223 đạt, 0 lỗi; jass-analyzer 12 đạt; loader 5 đạt. Chưa đánh thử trong game.

## Chưa giải quyết
- `zFq` (n0EU, Tức thì): map gốc lặp vô tận khi trong vùng có đơn vị không phải địch (chính boss), nên chiêu bị hủy giữa chừng. Game đang làm theo ý định của mã (trúng mọi địch trong 1200wc3). Giữ như vậy hay làm giống lỗi của map?
- Bốn kỹ năng người chơi nghi sai tốc độ đạn: đã sửa, xem `sua-261224-1343-toc-do-dan-ky-nang-nguoi-choi.md`.
