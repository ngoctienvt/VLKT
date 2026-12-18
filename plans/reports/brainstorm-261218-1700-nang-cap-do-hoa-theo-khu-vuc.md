# Brainstorm — Nâng cấp đồ hoạ: chân thật, trữ tình, mỗi khu một bản sắc

Ngày: 2026-12-18 · Phạm vi: định hướng, chưa phải plan triển khai.

## 1. Hiện trạng (đã đọc code)

- `game/Presentation/GraphicsUpgrade.cs`: **một** WorldEnvironment dùng chung cho mọi khu. ProceduralSky mặc định, tonemap Filmic, SSAO bật; **SDFGI, SSIL, volumetric fog đều đang tắt**. Ánh sáng môi trường là màu phẳng (`AmbientSource.Color`) nên bóng râm trông xám, thiếu chiều sâu. Ngày–đêm có nhưng tắt mặc định; thời tiết chỉ là hạt hộp/cầu.
- `terrain_pbr.gdshader`: splat 16 tile WC3 + shadow map nướng sẵn + cliff. Chưa có normal/roughness, chưa có macro-variation, nên nhìn gần bị lặp ô và phẳng.
- `WorldManager.Zones`: 4 khu ngoài trời (Biện Kinh, Ngoại Ô, Núi Thiếu Lâm, toàn map) + 14 phụ bản có biên WC3. Đổi khu hiện chỉ dựng lại chunk, **không đổi không khí** (ánh sáng, sương, màu trời, âm thanh nền).
- Plan cũ `phase-08-graphics-upgrade.md` liệt kê đúng kỹ thuật nhưng thiếu trục "bản sắc vùng" và chưa có hướng mỹ thuật thống nhất.

Kết luận: nút thắt lớn nhất không phải thiếu tính năng render, mà là **thiếu hệ thống "hồ sơ khu vực"** và **thiếu ngôn ngữ mỹ thuật chung**. Bật thêm hiệu ứng mà không có hai thứ này thì game sẽ "bóng bẩy nhưng vô hồn".

## 2. Hướng mỹ thuật đề xuất: "Thuỷ mặc sống động"

Giữ nét võ hiệp bằng cách lấy **tranh sơn thuỷ** làm kim chỉ nam, còn độ chân thật đến từ ánh sáng và vật liệu chứ không từ chi tiết hoá quá mức.

Nguyên tắc:
1. **Tầng xa nhạt dần như mực loãng** (atmospheric perspective): sương theo độ cao + fog theo khoảng cách, núi xa chuyển xanh lam/xám tro. Đây là thứ tạo cảm giác "trữ tình" mạnh nhất với chi phí thấp nhất.
2. **Ánh sáng thật, màu sắc có chủ ý**: GI + bóng mềm cho khối, nhưng mỗi khu có bảng màu riêng (color grading LUT) thay vì để màu tự nhiên trôi nổi.
3. **Thứ gì cũng hơi chuyển động**: cỏ lay, lá rơi, cờ bay, khói bếp, mây trôi, nước gợn. Thế giới đứng im là thứ làm game cũ trông "chết" nhất.
4. **Không photoreal hoàn toàn**: model WC3 low-poly đặt cạnh texture siêu thực sẽ lệch tông. Chọn mức "stylized-realistic" (kiểu Ghost of Tsushima / Naraka nhìn từ góc cao) để model cũ và mới sống chung được.

## 3. Nền tảng kỹ thuật (làm một lần, mọi khu dùng chung)

| # | Hạng mục | Thay đổi cụ thể | Tác động |
|---|---|---|---|
| A | **RegionProfile** (resource `.tres` mỗi khu) | Gom: sky/HDRI, màu & góc mặt trời, ambient, fog (mật độ, màu, height fog), LUT màu, glow, thời tiết mặc định & xác suất, hạt môi trường, bảng màu cỏ, nhạc/âm nền. `WorldManager.LoadZoneAt` gọi `GraphicsUpgrade.ApplyProfile(profile, blend: 2s)` | **Cao nhất** — đây là xương sống của "mỗi khu một bản sắc" |
| B | Ánh sáng | Ambient lấy từ Sky thay vì màu phẳng; bật SDFGI cho ngoài trời (hoặc VoxelGI nướng cho phụ bản kín); bật SSIL; ACES thay Filmic; bóng mềm hơn, tăng shadow contrast | Khối hình rõ, bóng râm có màu |
| C | Bầu trời & khí quyển | Sky shader riêng: gradient + mây 2 lớp trôi + mặt trời/trăng; volumetric fog + height fog; god-ray qua tán cây | Tầng xa, cảm giác sơn thuỷ |
| D | Địa hình | Thêm normal/roughness cho 16 tile (sinh bằng tool), macro-noise phá lặp ô, triplanar cho vách đá, decal (vết bánh xe, lá rụng, rêu) | Hết cảm giác "lưới ô vuông" khi nhìn gần |
| E | Thảm thực vật | Cỏ/hoa instanced (MultiMesh) rải theo loại tile, gió dùng chung một uniform toàn cục; cây WC3 thêm shader lay gió ở đỉnh | Thế giới "thở" |
| F | Nước | Nâng `water.gdshader`: phản chiếu SSR, khúc xạ, bọt ven bờ theo depth, hoa sen/lục bình instanced ở khu hồ | Khu Thuý Yên, Lương Sơn Bạc lên hẳn |
| G | Hạt môi trường | Bộ hạt nhẹ theo profile: đom đóm, phấn hoa, lá phong, tuyết, tro bay, bào tử độc, cánh hoa đào | Rẻ mà tạo bản sắc rất mạnh |
| H | Hậu kỳ | LUT theo khu, vignette nhẹ, bloom có kiểm soát, depth-of-field rất nhẹ ở rìa khi camera WC3 nghiêng cao (tilt-shift) | Thống nhất tông |
| I | Âm thanh nền | Ambience theo profile (chim, suối, chuông chùa, chợ, gió tuyết) | Nhập vai không kém đồ hoạ |

## 4. Bản sắc từng khu (đề xuất cảm xúc + công cụ)

Khu ngoài trời hiện có:

| Khu | Cảm xúc chủ đạo | Ánh sáng / màu | Sương & thời tiết | Hạt & chi tiết | Âm nền |
|---|---|---|---|---|---|
| **Biện Kinh** (thành chính) | Phồn hoa Tống triều, ấm áp, an toàn | Nắng vàng chiều, LUT ấm, đêm có đèn lồng đỏ (OmniLight giới hạn số lượng) | Trong, chút khói bếp | Cờ hiệu bay, lồng đèn lắc, khói, hoa rơi ở cây ven đường | Tiếng chợ, rao hàng, chuông xa |
| **Ngoại Ô Biện Kinh** (Lv1–30) | Đồng quê thanh bình, tân thủ | Sáng trong, xanh lá tươi, bão hoà cao nhẹ | Sương sớm mỏng sát mặt ruộng | Cỏ cao lay, bướm, phấn hoa, đom đóm khi đêm | Chim, ếch, gió đồng |
| **Núi Thiếu Lâm** (Lv30–60) | Thiền, uy nghiêm, núi cao | Nắng xiên mạnh, LUT hơi vàng đất, tương phản cao | Height fog dày dưới chân núi → đứng trên cao nhìn xuống biển mây | Lá thông, khói hương, tia sáng xuyên rừng | Chuông chùa, mõ, gió núi |

Phụ bản (gợi ý theo tên/cốt truyện, cần đối chiếu wiki):

| Phụ bản | Bản sắc đề xuất |
|---|---|
| Mật Thất Sư Môn | Trong nhà, đèn dầu ấm, bụi bay trong luồng sáng, VoxelGI nướng |
| Tàng Kiếm Sơn Trang | Sơn trang Giang Nam: hồ, cầu đá, trúc; địa ngục = trời đỏ, tro, LUT bão hoà đỏ |
| Thái Hư Huyễn Cảnh | Huyễn cảnh: trời tím–xanh ngọc, nền phản chiếu như mặt nước, hạt sáng lơ lửng, đổi tông theo ải |
| Tử Quang Các | Ánh tím (đúng tên), đèn ma trơi tím, sương tím thấp |
| Sát Thủ Đường | Đêm, trăng lạnh, mưa, tương phản cao, ít đèn |
| Tần Lăng | Lăng mộ: tối, bụi đất, đuốc bập bùng, ánh đồng xanh rỉ; tầng Bạch Khởi lạnh xám, Bí Thất ánh vàng kim |
| Yến Tiệc Long Môn | Khách điếm sa mạc biên ải: nắng gắt, cát bay, LUT vàng cam |
| Thiên Môn Trận | Trận đồ: nền phát sáng ký hiệu bát quái, mây cuộn |
| Thư Viện Thạch Cổ | Đá cổ, rêu, ánh sáng xanh lục xuyên khe, trang sách bay |
| Quỷ Môn Hồi Lang | Âm u: sương xanh lục, LUT giảm bão hoà, ma trơi |
| Lương Sơn Bạc | Thuỷ trại: lau sậy, sóng nước, mưa phùn, chiều tà |
| Tây Hạ Nhất Phẩm Đường | Kiến trúc Tây Hạ, gió cát lạnh, màu đất son |
| Quang Minh Đỉnh | Đỉnh núi lửa thánh Minh Giáo: tuyết + ngọn lửa, ánh cam trên nền trắng |
| Cửu Tầng Yêu Tháp | Mỗi tầng một profile, tông tối dần, yêu khí đỏ/tím tăng dần |

Mở rộng theo môn phái (nếu map có khu sư môn, hoặc dùng cho Mật Thất/nhiệm vụ sư môn): Nga My mây núi sương trắng, Võ Đang rừng tùng đạo quán, Côn Lôn tuyết trắng, Đường Môn trúc Thục mưa phùn, Ngũ Độc đầm lầy bào tử, Thuý Yên hồ sen, Cái Bang đường phố đông người, Minh Giáo sa mạc lửa.

## 5. Nhân vật & cảm giác nhập vai

- Shader nhân vật: rim light theo màu ngũ hành môn phái (Kim/Mộc/Thuỷ/Hoả/Thổ), giữ outline chọn mục tiêu hiện có.
- Vải & tóc lay theo gió toàn cục (vertex shader nhẹ ở phần áo choàng, Kim Xà áo choàng là nơi lợi nhất).
- Dấu chân/bụi khi chạy, bắn nước khi lội, tuyết đọng.
- Khi vào khu: banner tên khu kiểu thư pháp + 2 giây chuyển profile, camera tự hạ góc nhẹ để khoe phong cảnh.
- Thời gian & thời tiết thay đổi theo khu (Côn Lôn hay tuyết, Lương Sơn hay mưa), không phải toàn cục.

## 6. Thứ tự đề xuất (giá trị / công sức)

1. **RegionProfile + chuyển profile khi đổi khu** (A) — rẻ, mở khoá mọi thứ phía sau.
2. **Khí quyển**: sky shader, height fog, ambient từ sky, ACES, LUT (B, C, H) — thay đổi cảm nhận lớn nhất.
3. **Gió + cỏ + hạt môi trường** (E, G) — thế giới sống.
4. **Làm đẹp 3 khu ngoài trời** làm "vertical slice mỹ thuật", chốt tông rồi mới nhân rộng.
5. Địa hình normal/macro + nước (D, F).
6. Profile cho 14 phụ bản.
7. Nhân vật (mục 5) và âm nền (I).
8. Dài hạn: thay asset.

## 7. Rủi ro & lưu ý

- **Asset Blizzard**: model/texture đang trích từ map WC3. Đồ hoạ càng đầu tư vào asset gốc thì càng khó thay sau. Nên đầu tư vào **ánh sáng, shader, hạt, profile** (độc lập asset) trước; phần upscale texture AI chỉ làm khi đã chắc giữ asset đó. Nếu định phát hành rộng, việc thay asset là bắt buộc chứ không chỉ "dài hạn".
- **Lệch tông model cũ**: tránh texture terrain quá chi tiết cạnh model low-poly; dùng LUT + fog để kéo mọi thứ về một tông.
- **Hiệu năng**: SDFGI + volumetric fog + 4 người co-op + VFX kỹ năng có thể vượt ngân sách 60 FPS/RTX 3060. Cần đo sau bước 2; phụ bản kín dùng VoxelGI nướng thay SDFGI.
- **Camera góc cao kiểu WC3** ít thấy bầu trời → đầu tư sky vừa phải, đầu tư fog/height-fog và mặt đất nhiều hơn.
- Đọc được chiến đấu: LUT/fog không được làm chìm VFX kỹ năng và vòng chọn mục tiêu.

## Câu hỏi chưa giải quyết

1. Map có khu sư môn riêng cho 10 môn phái không, hay chỉ Biện Kinh / Ngoại Ô / Thiếu Lâm + phụ bản?
2. Chấp nhận hướng "thuỷ mặc sống động / stylized-realistic", hay muốn nghiêng hẳn photoreal?
3. Game có dự định phát hành công khai không (quyết định độ gấp của việc thay asset Blizzard)?
4. Có muốn thử nghiệm nhanh trên một khu (ví dụ Núi Thiếu Lâm) trước khi lập plan đầy đủ?
