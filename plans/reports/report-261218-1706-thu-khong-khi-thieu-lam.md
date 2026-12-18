# Thử không khí riêng cho Thiếu Lâm (RegionProfile)

Ngày: 2026-12-18 · Trạng thái: chạy được, đã chụp kiểm tra, chưa commit.

## Đã làm

- `Presentation/RegionAtmosphereProfile.cs`: hồ sơ không khí của một khu (mặt trời, bầu trời, ánh sáng nền, sương độ sâu, sương sát đất, sương thể tích, hậu kỳ, hạt môi trường). Có hàm nội suy để chuyển khu mượt.
- `Presentation/RegionAtmosphereCatalog.cs`: `Default` giữ nguyên diện mạo cũ (mọi khu khác không đổi); `ThieuLam` là nắng sớm màu mật ong, bóng dài, phần xa nhạt dần, lá khô rơi và bụi hương.
- `Presentation/AmbientParticleField.cs`: lá rơi và bụi sáng bám theo camera, sinh ở toạ độ thế giới.
- `GraphicsUpgrade.cs`: áp hồ sơ, chuyển mượt 2.5 giây khi đổi khu (`ApplyRegion`), thêm `PreviewProfile` để tinh chỉnh.
- `WorldManager.ZoneEntered` (sự kiện mới) được nối vào `MainController`.
- Công cụ chụp: `-- ui-capture atmosphere` (`UI/AtmosphereCaptureSteps.cs`), thêm `Wc3Camera.SetZoom`.

## Bài học khi tinh chỉnh

- Sương hàm mũ và sương thể tích dày làm đục cả mặt đất, vì camera kiểu WC3 cách đất 30–60m. Đã chuyển sang sương theo độ sâu (bắt đầu từ 78m) để vùng chơi luôn trong, chỉ phần xa nhạt dần.
- Ảnh so sánh: `plans/261218-1706-thieu-lam-atmosphere/temple-sheet.jpg` (trên: gần, dưới: rộng; trái/phải xem chú thích trong file `captures/`).

## Phát hiện phụ

1. **Điểm dịch chuyển "Núi Thiếu Lâm" sai chỗ.** `WorldManager.Zones` đặt `thieu_lam_son` ở (-329.75, 71.25), trước cổng "华容道" (Hoa Dung Đạo). Chùa thật (Huyền Từ Phương Trượng, Vô Danh Tăng, Thủ Khố, Huyền Diệt Tôn Giả) nằm quanh (-73, 303). Đã xác minh quy ước toạ độ qua NPC Biện Kinh.
2. **Mảng đen lớn** là mặt đất mang cờ ô 8 trong `terrain.bin` (cờ "boundary" của WC3). Shader địa hình nhân màu ×0.12, và màu đỉnh lưới đặt (0.08, 0.08, 0.10) cho các ô này. Cờ 8 phủ khoảng 35% bản đồ, cả sát các công trình. Cờ 16 (chỉ khoảng 11 nghìn ô, nằm ở viền) mới giống biên map thật. Đã loại trừ: nước, vật thể trang trí, NPC, bóng nướng sẵn (ảnh `black-diag.jpg` và `captures/*black-*`).
3. Các khu ngoài trời đều dùng chung biên toàn map, nên không khí chỉ đổi khi dịch chuyển chứ chưa đổi khi đi bộ qua ranh giới.

## Câu hỏi chưa giải quyết

1. Có dời điểm dịch chuyển `thieu_lam_son` về sân chùa không (khu này đang ghi là "Bãi Train Lv30–60")?
2. Trong map WC3 gốc, vùng cạnh cổng Hoa Dung Đạo có đen thật không? Nếu không, nên chỉ tô đen ô cờ 16.
