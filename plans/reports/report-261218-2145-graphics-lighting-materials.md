# Báo cáo: ánh sáng, hậu kỳ và vật liệu model WC3

Ngày 18/12/2026. Ảnh so sánh nằm trong `plans/261218-2145-graphics-lighting-materials/captures/`, gồm ba bộ: `before/` (trước khi sửa), `after-a/` (sau phần A) và `after-b/` (sau phần B). Tấm ghép phóng to từng chỗ là `plans/261218-2145-graphics-lighting-materials/so-sanh-truoc-sau.jpg`. Để chụp lại, chạy `-- ui-capture lighting [spot=temple]`.

## Kết quả

Hai phần đều đã commit, `dotnet build game/VLKT.csproj` không lỗi, không cảnh báo.

- **A, commit `673010e`.** Ánh sáng nền lấy từ bầu trời, SSAO bật ở mọi mức, chỉnh màu theo vùng bằng LUT 3D, bóng mặt trời tập trung vào tầm camera.
- **B.** Có script nâng texture model, vật liệu semi gắn vào doodad và đổi cùng công tắc semi, và vật liệu cộng sáng được sửa. Nhờ vậy D069 và D018 không còn phải ẩn.

Thay đổi được giữ ở mức kín đáo, đúng ý ưu tiên hoà vào nhau. Độ sáng trung bình mỗi ảnh lệch không quá 3% so với trước. Phần dễ thấy nhất là viền bóng sắc hơn và texture nhà, đá nét hơn khi nhìn gần.

## A. Ánh sáng và hậu kỳ

| Hạng mục | Trước | Sau |
|---|---|---|
| SSAO | Chỉ bật khi `ultraQuality` (bán kính 1.0, cường độ 0.55) | Luôn bật: mức thường bán kính 0.9 / cường độ 0.8, ultra 1.2 / 1.1 |
| Ánh sáng nền | Màu phẳng | 60% lấy từ ProceduralSky của vùng, 40% màu phẳng (`AmbientSkyContribution`). Radiance 64 vì trời đổi màu khi chuyển vùng |
| Chỉnh màu | Không có | `GradeShadowTint` / `GradeHighlightTint` trong hồ sơ vùng, dựng thành LUT 3D 24³, cập nhật tại chỗ khi chuyển vùng. Tông đã chuẩn hoá độ sáng nên chỉ đổi sắc. Hồ sơ mặc định để trung tính (không dùng LUT). Thiếu Lâm: bóng ngả lạnh, chỗ sáng ấm |
| Bóng mặt trời | Tối đa 240 m, split mặc định | Tối đa 120 m, split ở 30 / 48 / 78 m, có trộn giữa các split, bias 0.04 / normal bias 0.9 |

- **Kiểm tra LUT.** Chạy với `VLKT_LUT_CALIBRATE=1`, ép LUT trung tính, rồi so với ảnh không dùng LUT: lệch dưới 0,2/255. Như vậy cách lấy mẫu tại tâm texel là đúng.
- **Độ sáng.** Ánh sáng nền lấy từ trời làm Biện Kinh và cổng Hoa Dung Đạo tối đi khoảng 5%. Đã nâng `AmbientEnergy` mặc định từ 0.62 lên 0.74 để bù. Phần còn tối thêm 2–3% là do SSAO, đúng ý đồ.
- **Bóng ở toàn cảnh.** Ảnh toàn cảnh sân chùa (zoom 70) không thấy chỗ bóng bị cắt.
- **FPS tại Biện Kinh**, zoom 36, tắt VSync, trung bình 5 giây: trước 103.6, sau A 97–105. Chênh nằm trong dao động giữa các lần đo.

## B. Vật liệu model WC3

**Texture nằm ở đâu.** Ảnh PNG nhúng trong GLB (`images[].bufferView`), tên ảnh là đường dẫn BLP gốc. Cùng một BLP có thể lặp lại trong nhiều GLB. Doodad trên map dùng 487 GLB với 827 ảnh. Script bỏ 62 ảnh chỉ dùng cho lớp cộng sáng hoặc quá nhỏ, còn 765 ảnh cần nâng.

**Script `tools/terrain/prepare-semi-realistic-model-textures.py`**, ghi kết quả vào `data/raw/textures/models-semi/` (đã gitignore), chạy hết khoảng 4 phút. Các bước:

- **Phóng to.** Không có upscaler AI trên máy (không có Real-ESRGAN, không có file `.onnx`), nên dùng Lanczos kèm unsharp mask. Hàm `ai_upscale` để sẵn chỗ cắm.
  - Hệ số ×4 nhưng cạnh dài tối đa 1024 px, vì ×4 cho tất cả sẽ cần khoảng 2 tỉ pixel.
  - Kênh alpha phóng riêng, không làm nét.
  - Màu pixel đục được loang sang vùng trong suốt trước khi phóng, để màu nền tím của WC3 không thành viền tím quanh lá cây (lỗi này có ở lần chạy đầu, đã sửa).
- **Chỉnh màu.** Đo thống kê màu của terrain semi so với tile WC3, rồi kéo 30% về phía đó: bão hoà ×0.825, sắc ×(1.034, 0.984, 1.056). Độ sáng giữ nguyên.
- **Normal và roughness** sinh từ độ sáng, theo quy ước OpenGL, ở nửa độ phân giải. Normal xy nằm ở RG, roughness ở B. Đã kiểm trong shader Godot 4.7 rằng z được dựng lại từ xy.
- **Nén sẵn.** Ghi DDS BC1 (albedo không alpha và normal) hoặc BC3 (albedo có alpha), đủ chuỗi mipmap. Pillow ghi sai trường linear size trong header nên script tự sửa header.

**Lúc chạy.**

- `ModelTextureUpgrades` đọc `manifest.json` và nạp DDS bằng `Image.LoadDdsFromBuffer`, không nén lại.
- `DoodadSurfaceMaterials` gắn vật liệu semi vào từng surface của mesh doodad. Ảnh nào không có bản nâng cấp thì giữ vật liệu cũ.
- `SetSemiRealisticTerrain` đổi luôn vật liệu model.
- Chạy với `wc3-terrain` thì không nạp bản nâng cấp.

**Vật liệu cộng sáng.**

- filterMode thật lấy từ sidecar `.vfx.json`, vì `extras` trong GLB chỉ có lớp thấp nhất. Surface thứ i ứng với geoset thứ i.
- filterMode 3/4 vẽ bằng blend Add, unshaded, không ghi độ sâu, alpha lấy theo lớp. filterMode 5 vẽ bằng Mul.
- Có 6 surface được sửa trong cảnh chụp. `HiddenDoodadIds` giờ để trống.
- Cổng dịch chuyển hiện thành đĩa sáng cộng màu, không còn cột đen. Đĩa nhỏ vì model hiệu ứng đứng ở tư thế gốc, không chạy animation. Khói D018 gần như không thấy (chụp riêng ở `smoke-*`) và không còn mảng xám đen.

**Đo đạc** trên cả lượt chụp (Biện Kinh, sân chùa, cổng Hoa Dung Đạo, hai cổng dịch chuyển, khói):

| | Không nâng cấp | Có nâng cấp |
|---|---|---|
| Bộ nhớ texture (RenderTextureMemUsed) | 756 MB | 1205 MB (+449) |
| Chỉ cảnh Biện Kinh | 567 MB | 904 MB (+337) |
| Thời gian nạp GLB doodad | 2,5 s | 3,3 s khi file DDS đã nằm trong cache đĩa (nạp 457 texture mất 0,6 s); 8,3 s ngay sau khi vừa sinh file (5,5 s) |
| FPS Biện Kinh | 107 | 98–107 |

Nếu nạp toàn bộ 765 ảnh thì tốn tối đa khoảng 914 MB VRAM. Thực tế chỉ phần đang stream được nạp.

## Cập nhật 19/12: giảm bộ nhớ và tránh khựng

Theo yêu cầu, đã làm hai việc. Ảnh chụp nằm ở `captures/after-c/`.

1. **Hạ cạnh tối đa xuống 512 px.** Tổng dung lượng còn 193 Mpx, trên đĩa 221 MB (trước là 731 MB). Ở tầm camera thường, ảnh 512 và 1024 nhìn gần như y hệt.
2. **Nạp texture ở luồng nền.**
   - Việc đọc file và giải DDS chạy trên thread pool.
   - Luồng chính chỉ đẩy lên GPU tối đa 6 cặp texture mỗi khung hình.
   - Trong lúc chờ, vật liệu semi trông y như bản gốc, khi xong mới gắn texture vào.

| | Không nâng cấp | Bản 1024, nạp đồng bộ | Bản 512, nạp nền |
|---|---|---|---|
| Bộ nhớ texture (cả lượt chụp) | 756 MB | 1205 MB | 888 MB (+132) |
| Thời gian luồng chính tốn cho texture nâng cấp | 0 | 0,6–5,5 s, chặn khung hình | Tổng 41 ms, khung hình tốn nhất 2,1 ms |
| Thời gian giải DDS ở luồng nền | — | — | 216 ms |
| FPS Biện Kinh | 107 | 98–107 | 102,5 |

## Ghi chú

- `UiCapture.cs` và `MainController.cs` đang có thay đổi chưa commit của phiên vũ khí hero. Hai commit này chỉ lấy dòng `lighting` của tôi; phần của phiên kia vẫn nằm nguyên trong working tree.
- `tools/terrain/__pycache__/` sinh ra khi tôi nạp script để vá header. Hook chặn không cho tôi xoá; thư mục chưa được gitignore, nhưng tôi không commit nó.
- Trong một lần chụp, cửa sổ "Nhân Vật" tự bật lên (có lẽ do một phím bấm lọt vào cửa sổ Godot). Đã chụp lại.

## Câu hỏi còn mở

1. Có muốn tải model Real-ESRGAN (ONNX khoảng 67 MB, chạy bằng `onnxruntime` đã có sẵn) để thay Lanczos không? Việc này cần bạn đồng ý tải file. Script đã có chỗ cắm `ai_upscale`.
2. Đã hạ cạnh tối đa xuống 512 px (xem phần cập nhật). Nếu cần nhẹ hơn nữa, có thể giải phóng texture WC3 gốc khi đang ở chế độ semi (khi đó bật/tắt lúc chạy sẽ phải nạp lại).
3. Cổng dịch chuyển và khói chỉ ở tư thế tĩnh vì doodad vẽ bằng MultiMesh, không có animation. Có muốn chạy animation cho các doodad hiệu ứng không?
4. Hồ sơ vùng mặc định để chỉnh màu trung tính. Có muốn đặt tông riêng cho Biện Kinh và các vùng khác không?
