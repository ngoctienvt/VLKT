# Phase 7 — Các đợt nội dung theo chuyển sinh

Làm **tuần tự theo tiến trình người chơi**, từ thấp lên cao. Mỗi bậc là một mốc chơi được. Trong mỗi bậc, môn phái làm lần lượt từng phái; phụ bản làm theo thứ tự cấp yêu cầu. Bản "Địa Ngục"/tầng cao của phụ bản làm ở bậc tương ứng, không làm cùng bản thường.

Mỗi mục: đặc tả (`docs/specs/`) → dữ liệu/code → đối chiếu bản gốc → xong. Mỗi bậc kết thúc bằng 1 buổi chơi thử 4 người.

| Bậc | Nội dung (theo wiki) |
|---|---|
| **0 — Cấp 1–100** | Tạo nhân vật **chọn môn phái ngay lúc tạo**; nhiệm vụ tân thủ, Biện Kinh và các bãi train; **10 môn phái lần lượt** (Thiếu Lâm, Đường Gia, Nga My, Võ Đang, Đường Môn, Cái Bang, Ngũ Độc, Côn Lôn, Thuý Yên, Minh Giáo — đủ các nhánh, kỹ năng 3 nhánh × 10 cấp, yếu quyết, trang bị môn phái cấp thấp); sư môn + **Mật Thất Sư Môn**; **Boss thế giới** cấp 30–80; **Bang Hội**, **Kim Xà** cấp 1–2, **Hiệp Khách Hành**, **Hoá Cảnh** (khi đạt cấp 100); **Tàng Kiếm Sơn Trang** (cấp 50, bản thường); **Thái Hư Huyễn Cảnh** (cấp 80, bản thường); trang bị cơ bản, khảm đá, dược phẩm, thú cưỡi, đồng hành, kỹ năng sống (phần không cần chuyển sinh) |
| **CS1** | **Kinh Mạch**; hệ thống **Chuyển Sinh** (4 hướng Long/Phụng/Hổ/… , chân khí, về cấp 40); **Tử Quang Các** (thường); **Cao Thủ Môn Phái**; danh hiệu chuyển sinh |
| **CS2** | **Sát Thủ Đường**, **Tần Lăng** (tầng 1), **Yến Tiệc Long Môn**, **Thánh Hoả Đàn** (boss Hoàng Kim CS2+), trang bị Tàng Kiếm Cao Cấp |
| **CS3** | **Thiên Môn Trận**; nâng cấp trang bị yêu cầu CS3 |
| **CS4** | **Thư Viện Thạch Cổ** (thường), **Quỷ Môn Hồi Lang**; **kỹ năng Trấn Phái + Trấn Phái Bảo Điển** cho 10 phái (lần lượt) |
| **CS5** | **Lương Sơn Bạc**, **Boss Triệu Hồi** (mức CS5); vũ khí Tuyệt Thế/Phá Quân |
| **CS6** | **Tây Hạ Nhất Phẩm Đường**; Tần Lăng tầng 2 (Bạch Khởi) |
| **CS7** | **Quang Minh Đỉnh**; Tần Lăng Bí Thất (Tần Thuỷ Hoàng); Thái Hư Địa Ngục; Thư Viện Thạch Cổ Địa Ngục |
| **CS8–9** | Thái Hư 15 ải; Tử Quang Các Địa Ngục (CS9); Boss Triệu Hồi mức CS9; Nhất Phẩm Đường mức CS8 |
| **CS10–12** | Tàng Kiếm Địa Ngục (ải 8, Hạo Hãn Kiếm Tôn); Quang Minh Đỉnh CS10–11 (Ngũ Tán Nhân, Tả/Hữu Sứ, Dương Đỉnh Thiên); **Cửu Tầng Yêu Tháp** (9 tầng theo bậc); trang bị Huyết Sát Lệnh, Bạch Kim Viêm Đế |

### Hệ thống mở theo tiến trình (tra từ wiki, xác nhận lại bằng script ở phase 2)
| Hệ thống | Mở ở | Căn cứ |
|---|---|---|
| **Bang Hội** (cửa hàng bang, ngân quỹ, cấp 1–10) | Bậc 0 | Cần sớm vì Tẩy Tâm Thạch cấp 1–2 mua ở Cửa Hàng Bang Hội |
| **Kim Xà** (Áo Choàng, Giày, Huy Chương; Ngoại/Nội/Phòng) | Bậc 0, khoảng cấp 60 trở lên | Cấp 1 dùng Luyện Lô Thiết 1 (boss thế giới cấp 60) + Tẩy Tâm Thạch 1 (bang hội). Mỗi cấp Kim Xà cao hơn mở theo nguồn nguyên liệu: cấp 3 Tàng Kiếm CS1, cấp 4 Sát Thủ Đường CS2, cấp 5 Tử Quang Các CS3, cấp 6 Tàng Kiếm CS4, cấp 7 Lương Sơn Bạc CS6, cấp 8 Yến Tiệc Long Môn, cấp 9 Boss Triệu Hồi CS10. Điều kiện "lực chiến" từng cấp lấy từ script |
| **Hiệp Khách Hành** (F7) | Bậc 0 | Nguồn Linh Phách Đơn cho Hoá Cảnh |
| **Hoá Cảnh** (U, 10 mạch/cấp, tối đa cấp 6) | Cuối bậc 0 — **khi đạt cấp tối đa 100** | Kinh nghiệm sau cấp 100 chuyển thành Kinh Nghiệm Hoá Cảnh |
| **Kinh Mạch** (L, huyệt vị cấp 1–6, Đan Điền 6 cảnh giới) | **CS1** | Mỗi cấp chuyển sinh cho 8 điểm kinh mạch; chân khí đến từ Thái Hư, Thư Viện Thạch Cổ, Quỷ Môn Hồi Lang, Yến Tiệc Bang Hội, Trồng Cây |
| **Mật Tịch môn phái cao cấp** | CS3 | Yêu cầu chuyển sinh 3 + sư môn cấp 6 + Thiên Tàng Quyển |
| **Mật Tịch Giang Hồ**, Hoạt Bát, Trồng Cây Tứ Linh, Yến Tiệc Bang Hội, Tài Nguyên Chiến, sự kiện | Chưa rõ trong wiki | Xếp bậc ở phase 2 theo điều kiện trong script |

Ghi chú: Kim Xà, Kinh Mạch, Hoá Cảnh là hệ thống dài hạn — làm khung + cấp đầu ở bậc mở, các cấp sau thêm dần ở bậc có nguồn nguyên liệu tương ứng.

Nguồn yêu cầu cấp: [reference/wiki](../../reference/wiki/) (các trang `phuban__*`, `hoatdong__*`, `tinhnang__chuyensinh`).
