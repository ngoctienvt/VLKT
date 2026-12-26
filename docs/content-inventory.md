# Kho Nội Dung — Võ Lâm Kỳ Truyện (Godot 4.7 Remake)

Danh mục toàn bộ nội dung trích từ 63 trang wiki (`reference/wiki/`) và đối chiếu cụm script (`data/raw/script-callgraph.json`).

Trạng thái: `đặc tả` → `code` → `đối chiếu` → `xong`.

## 1. Mười Môn Phái (Bậc 0 — chọn ngay lúc tạo nhân vật; Trấn Phái ở CS4)
| # | Môn phái | Ngũ hành | Hệ phái / Nhánh | Wiki | Cụm script | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | Thiếu Lâm | Kim | Tục Gia (Ngoại), Võ Tông (Nội), Thiền Tông (Nội) | [monphai__thieulam.txt](../reference/wiki/monphai__thieulam.txt) | `mon_phai` | `code` (Vertical Slice) |
| 2 | Đường Gia (Dương Gia) | Kim | Thương Kỵ, Cung Kỵ | [monphai__duonggia.txt](../reference/wiki/monphai__duonggia.txt) | `mon_phai` | `code` |
| 3 | Nga My | Thủy | Phật Gia (Hỗ trợ/Nội), Tục Gia (Cầm/Buff) | [monphai__ngamy.txt](../reference/wiki/monphai__ngamy.txt) | `mon_phai` | `code` |
| 4 | Võ Đang | Thổ | Đạo Gia (Kiếm/Nội), Tục Gia (Bút/Ngoại) | [monphai__vodang.txt](../reference/wiki/monphai__vodang.txt) | `mon_phai` | `code` |
| 5 | Đường Môn | Mộc | Ám Khí / Bẫy (Ngoại + Độc) | [monphai__duongmon.txt](../reference/wiki/monphai__duongmon.txt) | `mon_phai` | `code` |
| 6 | Cái Bang | Hỏa | Tịnh Y (Chưởng/Nội), Ô Y (Côn/Ngoại) | [monphai__caibang.txt](../reference/wiki/monphai__caibang.txt) | `mon_phai` | `code` |
| 7 | Ngũ Độc | Mộc | Tà Hiệp (Độc/Nội), Cổ Sư (Triệu hồi/Độc) | [monphai__ngudoc.txt](../reference/wiki/monphai__ngudoc.txt) | `mon_phai` | `code` |
| 8 | Côn Lôn | Thổ | Thiên Sư (Lôi/Nội), Kiếm Tôn (Ngoại) | [monphai__conlon.txt](../reference/wiki/monphai__conlon.txt) | `mon_phai` | `code` |
| 9 | Thuý Yên | Thủy | Vũ Tiên (Quạt/Nội), Linh Nữ (Sáo/Triệu hồi) | [monphai__thuyyen.txt](../reference/wiki/monphai__thuyyen.txt) | `mon_phai` | `code` |
| 10 | Minh Giáo | Hỏa | Thánh Chiến (Ngoại), Trận Binh (Nội), Huyết Nhân (Ngoại, dùng chung bộ Thánh Chiến) | [monphai__minhgiao.txt](../reference/wiki/monphai__minhgiao.txt) | `mon_phai` | `code` |

## 2. Mười Lăm Phụ Bản (Theo bậc chuyển sinh)
| # | Phụ bản | Bậc mở | Wiki | Cụm script | Trạng thái |
|---|---|---|---|---|---|
| 1 | Mật Thất Sư Môn | Bậc 0 | [phuban__matthatsumon.txt](../reference/wiki/phuban__matthatsumon.txt) | `mon_phai` | `code` |
| 2 | Tàng Kiếm Sơn Trang (7 ải, ải 8 từ CS10) | Bậc 0 (Lv50) / CS10 | [phuban__tangkiem.txt](../reference/wiki/phuban__tangkiem.txt) | `tang_kiem` | `code` ([spec](specs/phuban-tangkiem.md)) |
| 3 | Thái Hư Huyễn Cảnh (10 / 12 / 15 ải theo CS) | Bậc 0 (Lv80) / CS7 / CS8 | [phuban__thaihu.txt](../reference/wiki/phuban__thaihu.txt) | `thai_hu` | `code` |
| 4 | Tử Quang Các (6 ải, ải 7 từ CS9) | CS1 / CS9 | [phuban__tuquangcac.txt](../reference/wiki/phuban__tuquangcac.txt) | `tu_quang_cac` | `code` |
| 5 | Sát Thủ Đường | CS2 | [phuban__satthuduong.txt](../reference/wiki/phuban__satthuduong.txt) | `sat_thu_duong` | `code` |
| 6 | Tần Lăng (Tầng 1 / Tầng 2 Bạch Khởi / Bí Thất Tần Thủy Hoàng) | CS2 / CS6 / CS7 | [phuban__tanlang.txt](../reference/wiki/phuban__tanlang.txt) | `tan_lang` | `code` |
| 7 | Yến Tiệc Long Môn | CS2 | [phuban__yentieclongmon.txt](../reference/wiki/phuban__yentieclongmon.txt) | `bang_hoi` | `code` |
| 8 | Thiên Môn Trận | CS3 | [phuban__thienmontran.txt](../reference/wiki/phuban__thienmontran.txt) | — | `code` |
| 9 | Thư Viện Thạch Cổ (5 ải, ải 6 từ CS7) | CS4 / CS7 | [phuban__thuvienthachco.txt](../reference/wiki/phuban__thuvienthachco.txt) | `thu_vien_thach_co` | `code` |
| 10 | Quỷ Môn Hồi Lang (khu mở ngoài bản đồ) | CS4 | [phuban__quymonhoilang.txt](../reference/wiki/phuban__quymonhoilang.txt) | `quy_mon` | `code` |
| 11 | Lương Sơn Bạc | CS5 | [phuban__luongsonbac.txt](../reference/wiki/phuban__luongsonbac.txt) | `luong_son_bac` | `code` |
| 12 | Boss Triệu Hồi (dùng vật phẩm, không phải phụ bản) | CS5 / CS9 / CS10 | [phuban__trieuhoiboss.txt](../reference/wiki/phuban__trieuhoiboss.txt) | — | `code` |
| 13 | Tây Hạ Nhất Phẩm Đường | CS6 / CS8 | [phuban__nhatphamduong.txt](../reference/wiki/phuban__nhatphamduong.txt) | — | `code` |
| 14 | Quang Minh Đỉnh | CS7 / CS10–11 | [phuban__quangminhdinh.txt](../reference/wiki/phuban__quangminhdinh.txt) | `quang_minh_dinh` | `code` |
| 15 | Cửu Tầng Yêu Tháp (9 tầng, tầng n cần CS n+1) | CS2–CS10 | [phuban__cuutangyeuthap.txt](../reference/wiki/phuban__cuutangyeuthap.txt) | `cuu_tang_yeu_thap` | `code` |

Bảng đo sát thương boss phụ bản (tiện ích, không có ở map gốc): host đo từng boss từ đòn đầu tới khi boss chết, gồm kỹ năng, đánh thường, cương thi và thú, phản đòn; bảng cũ giữ tới khi boss kế tiếp nhận đòn đầu. Mã: `BossDamageMeter`, `CoopBossDamageMeter`, `BossDpsBoard`, `BossDpsWindow` (phím F10). Kiểm tra: `boss-meter-smoke`, `host-dedicated boss-meter-net` cùng `join-smoke boss-meter-net`, `ui-capture boss-dps`.

Cẩm nang boss (tiện ích, không có ở map gốc): chọn boss thì hiện chỉ số, giai đoạn, cơ chế riêng của ải, từng chiêu (hồi chiêu, sát thương trước phòng thủ, trạng thái dính, cách né). Lời mô tả sinh từ dữ liệu chiêu đang chạy, trang boss trong wiki F5 dùng chung nguồn. Mã: `BossGuide`, `BossMoveText`, `BossMechanicNotes`, `BossInfoPanel`. Kiểm tra: `BossGuideTests`, `ui-capture boss-info`.

Build môn phái và dòng trang bị trong wiki F5 (tiện ích, không có ở map gốc): mọi số đọc từ dữ liệu và công thức đang chạy, gợi ý đồ theo mốc do `BuildAdvisor` chấm. Mã: `game/Core/Wiki/` (`WikiBuilder.Builds`, `WikiBuilder.Gear`, `GearFamilies`, `GearCosts`), `WikiGearView`. Kiểm tra: `WikiBuildTests`, `ui-capture wiki`.

## 3. Mười Bốn Hệ Thống Tính Năng
| # | Hệ thống | Bậc mở | Wiki | Trạng thái |
|---|---|---|---|---|
| 1 | Nhân Vật & Thuộc Tính | Bậc 0 | [tinhnang__nhanvat.txt](../reference/wiki/tinhnang__nhanvat.txt) | `code` ([spec](specs/hethong-nhanvat-thuoctinh.md)) |
| 2 | Trang Bị, Khảm Đá, Cường Hóa, Bộ Đồ | Bậc 0 | [tinhnang__trangbi.txt](../reference/wiki/tinhnang__trangbi.txt) | `code` (số đọc từ JASS: `GemRules`, `EquipmentEnhanceLogic`, `ShopParity`, `NpcServiceExchange`; chưa rõ: giá bộ Tướng Quân JASS 120 vàng, mô tả 160; mốc quà Lực Chiến 76.700 dùng thang lực chiến của bản port) |
| 3 | Dược Phẩm Bổ Trợ | Bậc 0 | [tinhnang__duocphambotro.txt](../reference/wiki/tinhnang__duocphambotro.txt) | `code` |
| 4 | Thú Cưỡi | Bậc 0 | [tinhnang__thucuoi.txt](../reference/wiki/tinhnang__thucuoi.txt) | `code` ([spec](specs/lich-duyet.md)) |
| 5 | Đồng Hành | Bậc 0 | [tinhnang__donghanh.txt](../reference/wiki/tinhnang__donghanh.txt) | `code` ([spec](specs/lich-duyet.md)) |
| 6 | Kỹ Năng Sống | Bậc 0 | [tinhnang__kynangsong.txt](../reference/wiki/tinhnang__kynangsong.txt) | `code` (rê vào icon nghề để xem nơi thu thập từng cấp đã đạt: `PlaceNames`) |
| 7 | Bang Hội (Cấp 1–10, Cửa hàng, Ngân quỹ) | Bậc 0 | [tinhnang__banghoi.txt](../reference/wiki/tinhnang__banghoi.txt) | `code` (cấp bang và thưởng Phá địch, Vô cụ tính từ cống hiến theo mốc của JASS: `GuildRank`) |
| 8 | Kim Xà (Cấp 1–9: Áo Choàng, Giày, Huy Chương) | Bậc 0 (Lv60+) → CS10 | [tinhnang__kimxa.txt](../reference/wiki/tinhnang__kimxa.txt) | `code` |
| 9 | Danh Hiệu | Bậc 0 → CS12 | [tinhnang__danhhieu.txt](../reference/wiki/tinhnang__danhhieu.txt) | `code` ([spec](specs/lich-duyet.md)) |
| 10 | Hoá Cảnh (U — 6 cấp × 10 mạch) | Cuối Bậc 0 (Lv100) | [tinhnang__hoacanh.txt](../reference/wiki/tinhnang__hoacanh.txt) | `code` |
| 11 | Chuyển Sinh (CS1–CS12, 4 hướng) | CS1 | [tinhnang__chuyensinh.txt](../reference/wiki/tinhnang__chuyensinh.txt) | `code` |
| 12 | Kinh Mạch (L — 6 cảnh giới Đan Điền, 8 điểm/CS) | CS1 | [tinhnang__kinhmach.txt](../reference/wiki/tinhnang__kinhmach.txt) | `code` |
| 13 | Mật Tịch Môn Phái (Thường / Cao cấp) | Bậc 0 / CS3 | [tinhnang__mattich.txt](../reference/wiki/tinhnang__mattich.txt) | `code` |
| 14 | Mật Tịch Giang Hồ | Bậc 0 (Lv50+) | [tinhnang__mattichgiangho.txt](../reference/wiki/tinhnang__mattichgiangho.txt) | `code` |
| 15 | Chế Độ Auto (Sinh tồn / Chiến đấu / Treo máy, 21 nhánh, DPS & Nhật ký; tự làm Sư Môn, theo đồng đội, gom quái, né vùng có cảnh báo; chiêu không có cảnh báo trong dữ liệu thì không né được) | Bậc 0 | — | `code` ([hướng dẫn](che-do-auto.md)) |

## 4. Mười Hoạt Động
1. Nhiệm vụ Tân Thủ & Sư Môn (`hoatdong__nhiemvu.txt`) — Bậc 0. Khác bản gốc: mọi nguồn điểm cống hiến sư môn ×4 (`SuMonRules.EarnRate`), lượt tích lũy nhiệm vụ sư môn ×2 (`SuMonRules.QuestRate`, quyết định bậc khó), điểm mốc quà Sư Môn ×4 mỗi nhiệm vụ (`SuMonRules.MilestoneRate`, Mật Tịch ở nhiệm vụ 13, Yếu Quyết từ 15), chân khí, danh vọng, công trạng, quân công, hiệp nghĩa, bạc và vàng từ nhiệm vụ, sự kiện, phụ bản, rương và quái rơi ×4 (`GoldRate`; bán đồ, hoàn tiền và đổi vật phẩm lấy vàng giữ nguyên), tích lũy Tàng Kiếm / Tử Quang và điểm sự kiện ×4 (`PointRate`, chỉ khi kiếm được, không khi đổi điểm); mốc, giá đổi, số quái và quà mốc giữ nguyên. Yêu cầu có và nâng yếu quyết giảm một nửa (`yeu-quyet-costs.mjs`, `YeuQuyetRules.UpgradeCost`)
2. Boss Thế Giới cấp 30–80 (`hoatdong__bossthegioi.txt`) — Bậc 0
3. Hiệp Khách Hành F7 (`hoatdong__hiepkhachhanh.txt`) — Bậc 0
4. Cao Thủ Môn Phái (`hoatdong__caothumonphai.txt`) — CS1+
5. Thánh Hoả Đàn (`hoatdong__thanhhoadan.txt`) — CS2+
6. Hoạt Bát (`hoatdong__hoatbat.txt`) — Bậc 0+
7. Trồng Cây Tứ Linh (`hoatdong__trongcay.txt`) — CS1+
8. Yến Tiệc Bang Hội (`hoatdong__yentiecbanghoi.txt`) — CS1+
9. Tài Nguyên Chiến (`hoatdong__tainguyenchien.txt`) — CS1+
10. Sự kiện đặc biệt (`hoatdong__event.txt`) — Theo mùa
