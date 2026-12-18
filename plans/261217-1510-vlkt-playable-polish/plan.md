---
status: completed
created: 2026-12-17
builds_on: ../261217-1421-godot-vlkt-remake/plan.md
---

# Kế Hoạch Hoàn Thiện Gameplay & Hình Ảnh "Võ Lâm Kỳ Truyện" (Giống Bản Gốc WC3)

## Hiện trạng đã đạt (vừa kiểm chứng trong Godot 4.7.2)
- Thành Biện Kinh 3D đã hiển thị đủ 2.155 công trình/cây/tượng Kỳ Lân/cổng thành từ dữ liệu thật `war3map.w3e` + `war3map.doo`.
- Nhân vật Thiếu Lâm có model `.glb` + animation thật, di chuyển chuột phải, camera kiểu WC3.
- Lõi tính toán `VLKT.Core` (công thức sát thương, Ngũ hành, Vô cụ, Phá địch, Hoá Cảnh, Kinh Mạch, Chuyển Sinh, Save/Load) đã có unit test PASS; mạng Co-op ENet 4 người đã chạy.

## Khoảng trống cần làm để chơi hoàn chỉnh giống bản gốc

### Đợt 1 — NPC thật, Tương tác & Giao diện bấm nút được (Ưu tiên cao nhất)
1. **Model 3D thật cho toàn bộ NPC & Quái**:
   - Chạy bộ trích xuất `tools/extract` mở rộng cho **toàn bộ model unit/NPC/quái/boss** (hiện mới trích 260 model, còn ~700 model unit/NPC trong `UnitUI.slk`).
   - Nâng cấp `WorldManager.RebuildZoneSpawns` và `MainController.CreateActorVisual`: nạp đúng file `.glb` theo `unit-types.json` cho từng NPC/quái thay cho viên trụ đỏ; gắn animation `Stand` / `Walk` / `Attack` / `Death`.
   - Cải tiến `tools/script-analysis/analyze.mjs` để trích thêm các NPC tạo động trong hàm khởi tạo Biện Kinh (Dã Tẩu, Chủ Tiệm Dược, Thợ Rèn, Sứ Giả Tàng Kiếm, Chưởng Môn 10 phái, Quản Lý Bang, Bắc Đẩu Lão Nhân) kèm đúng tọa độ đứng.
2. **Tương tác NPC trực tiếp (Click chuột phải/trái vào NPC)**:
   - Hiển thị vòng chọn xanh dương + bảng tên vàng cho NPC thân thiện; tự chạy tới gần khi click chuột phải vào NPC.
   - Mở hộp thoại tương tác thực tế có nút bấm:
     - **Nhiệm vụ**: Nhận nhiệm vụ, theo dõi tiến độ góc phải màn hình, trả nhiệm vụ nhận kinh nghiệm/bạc/đồ.
     - **Cửa hàng (Shop)**: Danh sách vật phẩm có icon thật (`.png` trích từ BLP), bấm **Mua / Bán** trực tiếp.
     - **Dịch chuyển (Xa Phu / Sứ Giả)**: Bấm nút dịch chuyển sang Ngoại Ô Biện Kinh, Núi Thiếu Lâm, Tàng Kiếm Sơn Trang, Thái Hư, Quang Minh Đỉnh...
     - **Chức năng đặc biệt**: Chế tạo Kim Xà, Chuyển Sinh (CS1–CS12), Cửa Hàng Bang Hội.
3. **Nâng cấp các bảng UI (B / K / I / U / L / M) từ xem text → tương tác thật**:
   - **Nhân vật (B)**: Nút `+1 / +5 / +10` cộng trực tiếp Sức mạnh / Nội công / Thân pháp / Gân cốt; hiển thị chỉ số màu xanh khi đang dùng dược phẩm.
   - **Kỹ năng (K)**: Lưới 3 nhánh kỹ năng có icon thật, nút **Học / Tăng cấp (+)**, thanh cooldown trực quan trên thanh phím tắt `Q W E R T`.
   - **Túi đồ & Trang bị (I)**: Lưới 48 ô túi đồ + 11 ô trang bị (Vũ khí, Nón, Áo, Quần, Nhẫn, Kim Xà, Thú Cưỡi, Mật Tịch); click chuột phải để **Dùng / Mặc / Tháo**, hỗ trợ **Khảm đá** & **Cường hóa (+1..+15)**.
   - **Minimap tương tác**: Hiển thị `minimap.png` ở góc dưới-trái, chấm vị trí người chơi/đồng đội/boss, click lên minimap để kéo camera như WC3.

### Đợt 2 — Chiến đấu, Đánh thường, VFX kỹ năng & Nhặt đồ rơi
1. **Combat kiểu Warcraft III hoàn chỉnh**:
   - **Đánh thường (Auto-attack)**: Chuột phải vào quái hoặc `A-click` sẽ tự áp sát trong tầm đánh, phát hoạt ảnh `Attack`, gây sát thương theo `EffectiveAttacksPerSecond` (tối đa 2.0 đòn/giây).
   - **Thanh máu (HP bar) & Trạng thái CC** nổi trên đầu nhân vật/quái/boss (hiện biểu tượng Choáng, Làm chậm, Thọ thương, Trúng độc).
   - **Hồi sinh & Quái hồi sinh (Respawn)**: Nhân vật chết hồi sinh về quảng trường Biện Kinh; quái bãi train tự hồi sinh sau 10–15 giây.
2. **Hiệu ứng kỹ năng (VFX) & Vật phẩm rơi trên đất**:
   - Nạp đúng hiệu ứng hạt/ánh sáng từ `.vfx.json` + projectile bay thật (kiếm khí, ám khí, chưởng rồng, vòng AoE trên mặt đất, vòng chỉ báo tầm chiêu).
   - Khi quái/boss chết, rơi rương/vật phẩm + bạc ngay trên mặt đất kèm nhãn tên theo phẩm chất màu (Trắng / Xanh lá / Xanh lam / Tím / Hoàng Kim / Bạch Kim); click chuột phải để nhặt.

### Đợt 3 — Địa hình & Đồ họa giống (và đẹp hơn) bản gốc
1. **Terrain Multi-Tile Splatting (Hết sọc kẻ ô)**:
   - Nạp đủ texture atlas cho cả 16 loại gạch/cỏ/đất/đá/tuyết của map (`Lgrd`, `Ldrt`, `Lgrs`, `Qstp`, `Lrok`, `Zsan`...) và hòa trộn theo 4 góc ô giống engine WC3 để nền đá quảng trường Biện Kinh, bãi cỏ và đường đất mượt mà, sắc nét.
2. **Vách đá & Nước nâng cao**:
   - Dựng mesh vách đá chuẩn độ dốc + bóng đổ `war3map.shd` mềm; mặt nước hào thành Biện Kinh có phản chiếu và bọt ven bờ.
3. **Âm thanh & Nhạc nền**:
   - Trích xuất âm thanh đánh, chiêu thức, lên cấp, nhặt đồ và nhạc nền kiếm hiệp theo khu vực (thành chính / bãi train / boss / phụ bản).

### Đợt 4 — Hoàn thiện Nội dung Bậc 0 → Chuyển Sinh 12
1. **Model & Bộ kỹ năng đầy đủ cho 10 Môn Phái**:
   - Gán đúng model `.glb` riêng cho từng phái (Thiếu Lâm, Dương Gia, Nga My, Võ Đang, Đường Môn, Cái Bang, Ngũ Độc, Côn Lôn, Thuý Yên, Minh Giáo) và thú cưỡi (animation cưỡi ngựa).
   - Hoàn thiện đủ 3 nhánh × 10 cấp + Yếu Quyết + Trấn Phái (CS4) + chiêu thức phụ (proc tối đa 80%).
2. **Kịch bản 15 Phụ Bản chơi được end-to-end (Co-op 4 người)**:
   - Bắt đầu từ **Tàng Kiếm Sơn Trang (Lv50)** và **Thái Hư Huyễn Cảnh (Lv80)** (Bậc 0): vào cổng → đồng hồ đếm ngược → diệt quái từng ải → Boss dùng State Machine (triệu hồi, né vùng đỏ, chuyển pha) → mở rương chia thưởng tổ đội.
   - Mở rộng lần lượt sang **CS1–CS12**: Tử Quang Các, Sát Thủ Đường, Tần Lăng (3 tầng), Yến Tiệc Long Môn, Thiên Môn Trận, Thư Viện Thạch Cổ, Quỷ Môn Hồi Lang, Lương Sơn Bạc, Boss Triệu Hồi, Nhất Phẩm Đường, Quang Minh Đỉnh, Cửu Tầng Yêu Tháp (9 tầng).
3. **Các hệ thống phụ trợ bản gốc**:
   - **Đồng Hành** (kéo chọn nhiều unit cùng nhân vật như WC3), **Thú Cưỡi**, **Kỹ Năng Sống**, **Bang Hội** (cửa hàng bang, ngân quỹ, yến tiệc), **Trồng Cây Tứ Linh**, **Hiệp Khách Hành (F7)**, **Boss Thế Giới** hẹn giờ thông báo toàn server.

### Đợt 5 — Kiểm thử Co-op 4 người qua Radmin & Đóng gói `.exe`
- Test thực tế 2–4 máy qua IP Radmin VPN (26.x.x.x): đánh quái, đi Tàng Kiếm, nhặt đồ, save/load, rớt mạng vào lại.
- Xuất bản `.exe` độc lập (Godot Export Windows) để gửi thẳng cho bạn bè giải nén và chơi không cần cài Godot.
