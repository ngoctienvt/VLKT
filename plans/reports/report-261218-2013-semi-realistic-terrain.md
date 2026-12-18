# Terrain semi-realistic: bước 1–3

Terrain semi-realistic đã chạy trong game và được bật mặc định. Nó thay autotile WC3 bằng 10 vật liệu PBR lặp liền, trộn tự nhiên giữa các loại mặt đất. Ảnh so sánh nằm trong `plans/261218-2013-semi-realistic-terrain/` (`compare-*.jpg`; ảnh gốc ở `captures/`).

## Đã làm
- `tools/terrain/prepare-semi-realistic-terrain-textures.py`: đọc `terrain/semi-realistic/*.webp`, xoá watermark (vá bằng mảng lấy từ chính ảnh), cân độ sáng, sinh độ cao, normal và roughness. Kết quả ghi vào `data/raw/textures/semi/`. Script cũng làm sạch atlas cụm cỏ (`grass_clumps_atlas.png`) cho bước rải cỏ sau này.
- `game/Presentation/Shaders/terrain_semi.gdshader`: phủ texture theo toạ độ thế giới (6 m mỗi lần lặp), trộn 4 góc ô theo nhiễu và độ cao, thêm mẫu xoay và biến thiên sáng tối tầm rộng để che chỗ lặp. Vách đá chiếu 3 hướng. Shader giữ nguyên bóng nướng sẵn và biên bản đồ của WC3.
- `game/World/SemiRealisticTerrainMaterials.cs`: thứ tự layer và bảng ánh xạ mã tile WC3 sang vật liệu. Mã không có trong bảng thì giữ ảnh WC3.
- `WorldManager`: hàm `SetSemiRealisticTerrain(bool)` đổi kiểu terrain ngay khi đang chạy. Tham số `-- wc3-terrain` giữ terrain cũ.
- Chế độ chụp so sánh: `Godot --path game --resolution 1600x900 -- ui-capture terrain`.

## Cách cập nhật khi đổi ảnh
1. Thay ảnh trong `terrain/semi-realistic/`, giữ nguyên tên file. Nếu thêm vật liệu mới thì thêm vào `MATERIALS` trong script và `LayerNames` trong C#, cùng thứ tự.
2. Chạy `python -I tools/terrain/prepare-semi-realistic-terrain-textures.py`.
3. Chạy game. Texture được nạp lúc khởi động, không cần import trong Godot.

## Đã kiểm tra
- Build C#: 0 lỗi, 0 cảnh báo. Log Godot không có lỗi shader.
- Chụp 5 điểm (sân chùa, cổng Hoa Dung Đạo, vùng tuyết, khu lát đá, đường đất), mỗi điểm có bản WC3 và semi, đúng cùng vị trí.
- Cảnh báo "Vector3 cannot be normalized" trong log đến từ `TryLoadDoodadGlbMeshes` (nạp doodad), không liên quan đến terrain.

## Lưu ý
- Bộ nhớ GPU: texture nén S3TC lúc nạp (xem phần cập nhật bên dưới).
- Vùng mang cờ ô 8 vẫn bị làm tối ×0.12 như shader cũ (vấn đề đã ghi trong báo cáo không khí Thiếu Lâm). Vùng này trông tối ở cả hai bản.

## Câu hỏi còn mở
- Màu nền cỏ đang chọn ở giữa WC3 (xanh gắt) và ảnh gốc (vàng nhạt). Cần người dùng xác nhận mức xanh mong muốn.

## Cập nhật: ánh xạ theo tile × biến thể, viền hồi văn
- 22 layer (thêm 16 texture người dùng bổ sung). Thứ tự layer ghi trong `data/raw/textures/semi/layers.json`, game đọc file này.
- Tile Zsan là bộ 12 loại sàn; shader tra bảng `tile_lut` (18 biến thể × 16 tile) để chọn layer theo cặp (mã tile, biến thể) ở từng góc ô.
- Nền nhân tạo có ranh giới gọn và không trộn mẫu phụ; đất cỏ vẫn trộn theo nhiễu và độ cao.
- Viền hồi văn: WC3 vẽ dải viền này trong hình chuyển tiếp của Zsan, ở chỗ Zsan giáp tile có chỉ số thấp hơn. Shader vẽ lại dải viền phía trong vùng Zsan, hoa văn chạy dọc mép. Texture viền tạm cắt từ WC3; khi có `Zsan-border.webp` thì script tự dùng ảnh đó.
- Texture nén S3TC lúc nạp: 22 layer mất khoảng 1,7 giây khi vào game.
- Giảm mức cân sáng (0.5 → 0.25) để giữ tương phản giữa các loại sàn.
- Ảnh so sánh: `plans/261218-2013-semi-realistic-terrain/compare-v2-*.jpg`, `compare-bien-kinh-border.jpg`.
- Ảnh cần tạo lại: mục "Đợt 2" trong `plans/261218-2013-semi-realistic-terrain/texture-checklist.md`.

## Cập nhật: viền vuông, chỉnh tông, nước mới (18/12/2026, tối)
- Nền nhân tạo và vùng Zsan chia ranh giới theo phần tư ô như WC3 (mỗi đỉnh sở hữu ô vuông quanh nó), nên mép thẳng, góc vuông. Đất cỏ vẫn loang theo nhiễu.
- Dải viền hồi văn đo theo khoảng cách thẳng góc tới mép; dùng ảnh `Zsan-border.webp` người dùng tạo.
- Script có thêm `tint` (hệ số nhân RGB) theo từng layer, đo từ ảnh chụp trong game so với WC3. Đã chỉnh: gạch nhỏ, gạch xám lớn, đất nung, gỗ đỏ, gạch mạch đỏ, đá phiến xanh lam, đá phiến xanh xám, nền đá cAc1, tuyết (ngả xanh băng như WC3) và 3 loại nền cỏ (xanh hơn nhưng dịu hơn WC3).
- Nước: shader mới `water_semi.gdshader` dùng khi bật terrain semi. Màu theo độ sâu đọc từ depth buffer, khúc xạ đáy, sóng nhỏ bằng normal nhiễu, bọt mỏng ở mép bờ, phản chiếu trời theo fresnel. Hồ trong map nông (tối đa ~0,6 m) nên hệ số độ sâu được chỉnh cho mức đó.
- Cỏ 3D: đã thử (thẻ cỏ MultiMesh theo chunk) nhưng quá nổi bật so với nền; theo yêu cầu đã gỡ hẳn, chỉ giữ nền texture cỏ.
- Lưu ý dữ liệu: cờ đỉnh bit 4 ("nước") bật ở ~99% bản đồ; muốn biết ô nào thật sự là nước phải so mực nước với mặt đất (như `TerrainChunkBuilder`, chênh > 0,22 m).
- Ảnh so sánh: `plans/261218-2013-semi-realistic-terrain/compare-v4-1.jpg`, `compare-v4-2.jpg` (trái WC3, phải semi).
