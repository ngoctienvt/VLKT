# Danh sách texture terrain semi-realistic

## Đợt 2: cần tạo lại sau lần chạy thử (18/12/2026)
Đặt file vào `terrain/semi-realistic/` đúng tên, rồi chạy `python -I tools/terrain/prepare-semi-realistic-terrain-textures.py`.
Phần chung thêm vào cuối mọi prompt (trừ dải viền):
`seamless tileable texture, orthographic top-down view, flat even lighting, no shadows, no perspective, uniform density, semi-realistic hand-painted PBR game texture, ancient Chinese city, square 1:1`

1. **`Zsan-border.webp`**: dải viền hồi văn quanh vùng gạch lớn (bắt buộc). Ảnh ngang 4:1, ví dụ 2048×512.
   `horizontal seamless border strip, a single carved stone curb band filling the whole image height, Chinese meander key pattern (hui wen, greek key) carved in relief and repeating left to right, weathered grey-green granite, dark moss in the carved grooves, thin darker edge lines along top and bottom, orthographic top-down view, flat even lighting, no shadows, no background, semi-realistic game texture, tileable horizontally, 4:1 aspect ratio`
2. **`cBc2.webp`**: gạch nhỏ lát đường, nền chính của Biện Kinh (bắt buộc làm lại vì đang xám lạnh).
   `small rectangular paving bricks laid in tight staggered running bond, about 20 rows of bricks across the image, warm olive green and ochre grey bricks with slight color variation, thin mossy brown grout lines, slightly worn edges, ancient Chinese city street` + phần chung
3. **`Zsan-v0.webp`**: ô gạch xám xanh khối lớn bên trong viền (nên làm lại để tách khỏi gạch nhỏ).
   `large rectangular grey-green stone blocks laid in staggered courses, about 8 rows of blocks across the image, cool sage-grey stone, smooth worn surface, wide dark green moss-filled joints, imperial plaza paving` + phần chung
4. **`Zsan-v4.webp`**: gạch đất nung Quang Minh Đỉnh (tuỳ chọn, bản hiện tại hồng quá).
   `square terracotta floor tiles, about 8 by 8 tiles across the image, faded sandy beige and pale tan clay color, low saturation, small moss tufts at tile corners, thin earthy grout` + phần chung

Số liệu lấy từ `data/raw/terrain.bin`: 15 tile mặt đất có dùng (Lrok khai báo nhưng 0 ô), 1 loại vách, nước.
Ảnh tham chiếu: `ref-wc3-all-tiles.jpg` (mọi tile WC3) và `ref-wc3-floor-variations.jpg` (các loại sàn Zsan, cIc2 thực sự được dùng).

**Đặt tên file mới theo mã tile** để script nhận tự động, ví dụ `terrain/semi-realistic/Zsan-v16.webp`, `cBc2.webp`.
Yêu cầu chung: ảnh vuông 1024 px, lặp liền, nhìn thẳng từ trên xuống, ánh sáng đều, không bóng đổ.

## A. Đã có, dùng được
| Mã | % bản đồ | Nội dung WC3 | Texture đang dùng |
|---|---|---|---|
| Lgrd | 24.1% | Cỏ xanh tươi, lấm tấm hoa vàng, mảng đất | grass_green |
| Lgrs | 0.9% | Cỏ xanh | grass_green |
| Ldrt | 6.3% | Đất nâu sáng, nứt nhẹ, sỏi | dirt_path (bản mới) |
| Ldro | 2.8% | Đất nứt nẻ có đá | dirt_brown |
| cVc2 | 4.5% | Đất ô liu có búi cỏ | dirt_dry_grass |
| Fdrg | 1.3% | Cỏ khô vàng | dirt_dry_grass |
| cIc1, Idki | 1.4% | Băng tuyết | snow |
| Vách (CLdi) | | Vách đất đá | rock_cliff |
| Cụm cỏ 3D | | | grass_clumps_atlas |

## B. Cần bổ sung: mặt đất tự nhiên
| # | Mã | % | Ở đâu | Cần ảnh gì |
|---|---|---|---|---|
| 1 | Adrg | 19.3% | Ngoại Ô Biện Kinh, Lương Sơn Bạc, Núi Thiếu Lâm | Cỏ dày màu xanh ô liu sẫm, đều, không lộ đất. grass_moss hiện tại quá nhiều đất và lá khô |
| 2 | cAc1 | 10.3% | Núi Thiếu Lâm, Quỷ Môn Hồi Lang, Cửu Tầng Yêu Tháp, Quang Minh Đỉnh | Nền núi đất đá vụn màu xám ô liu, đá dăm lẫn đất. Đang dùng nhầm ảnh tường đá xếp khối |
| 3 | Zdrg | 5.0% | Tàng Kiếm Sơn Trang | Cỏ ngắn xanh vàng, sáng hơn Lgrd. Không bắt buộc: có thể dùng grass_green nhuộm vàng |

## C. Cần bổ sung: nền nhân tạo (giữ cấu trúc thành, phụ bản)
| # | Mã | Số ô | Ở đâu | Cần ảnh gì |
|---|---|---|---|---|
| 4 | cBc2 | 15.184 | Biện Kinh, Nhất Phẩm Đường, Thư Viện Thạch Cổ, Tàng Kiếm | **Gạch nhỏ lát đường**: viên chữ nhật nhỏ xám xanh, xếp so le dày. Dùng cho đường và viền quảng trường, phải khác hẳn gạch to |
| 5 | Zsan v16 | 7.818 | Tần Lăng, Yến Tiệc Long Môn, Mật Thất Sư Môn | Đá phiến vuông lớn màu be, mạch mảnh |
| 6 | Zsan v17 | 7.190 | Mật Thất Sư Môn, Lương Sơn Bạc, Tần Lăng | Đá phiến vuông lớn xám xanh nhạt, hơi cũ |
| 7 | cIc2 | 10.705 | Tử Quang Các, Quỷ Môn Hồi Lang | Đá phiến không đều màu xanh lam sẫm (xanh đá phiến), khe nứt sâu |
| 8 | Zsan v4 | 3.546 | Quang Minh Đỉnh | Gạch vuông đất nung hồng cam, rêu xanh trong mạch |
| 9 | Zsan v11 | 2.645 | Sát Thủ Đường, Yến Tiệc Long Môn, Cửu Tầng Yêu Tháp | Sàn gỗ nâu đỏ, ván dọc bóng nhẹ |
| 10 | Zsan v0 | 2.459 | Biện Kinh, Ngoại Ô | Gạch xám xanh khối chữ nhật lớn, xếp so le, mạch rêu (quảng trường Biện Kinh) |
| 11 | Zsan v6 | 1.536 | Tử Quang Các | Nền đá hoa hoặc vữa trắng xám trơn, vân nhẹ |
| 12 | Zsan v10 | 1.487 | Thiên Môn Trận | Gạch xám có mạch vữa đỏ nâu, viên không đều |
| 13 | Zsan v5 | 1.193 | Tử Quang Các | Đá cuội vuông nhỏ màu xanh rêu, xếp dày như khảm |
| 14 | Qstp | 1.762 | rải rác | Đường đá cuội phẳng không đều màu xám sẫm |
| 15 | Zsan v12, v14, v15 | 222 | Tần Lăng | Ván gỗ xám cũ (một ảnh, shader xoay ngang/dọc) |
| 16 | Zsan v3 | 79 | Tử Quang Các | Đá cuội nhiều màu không đều. Không bắt buộc (rất ít ô) |

## D. Không cần
- Lrok, Ldrg, Wsng, Wrok: không có ô nào trên bản đồ.
- Biến thể glyph/phù văn của cIc2 (v1–15): gần như không dùng.
- Vách CLgr: bản đồ chỉ dùng một loại vách.
- Nước: dùng shader nước riêng, không nằm trong terrain (làm sau nếu cần normal map sóng).

## E. Ảnh hiện có bị dư
- `rock_layered` (tường đá xếp khối) và `gravel`: sau khi có texture cAc1 thì không còn tile nào dùng hai ảnh này. Có thể giữ làm biến thể vách đá.
