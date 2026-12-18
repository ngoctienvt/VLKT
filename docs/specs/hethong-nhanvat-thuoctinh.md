# Đặc tả: Hệ thống Nhân Vật và Thuộc Tính

- **Phân loại**: Hệ thống lõi
- **Bậc mở**: Bậc 0 (Cấp 1–100)
- **Trạng thái**: `đặc tả` → `code`
- **Nguồn**: [tinhnang__nhanvat.txt](../../reference/wiki/tinhnang__nhanvat.txt), `data/raw/unit-types.json`

## 1. Tiềm năng (4 chỉ số gốc)
- Mỗi lần lên cấp nhận **4 điểm tiềm năng**, tối đa phân phối **2 điểm/dòng** mỗi cấp.
- 4 dòng: **Sức mạnh (`-sm`)**, **Nội công (`-nc`)**, **Thân pháp (`-tp`)**, **Gân cốt (`-gc`)**.
- Quy đổi tiềm năng sang chỉ số chiến đấu phụ thuộc từng hệ phái (Ngoại công / Nội công / Hỗ trợ).

## 2. Kỹ năng & Trấn Phái
- Mỗi cấp nhận **1 điểm kỹ năng**; tiêu hao 1–5 điểm tùy cấp độ kỹ năng (tối đa cấp **10**).
- Chia **3 nhánh**; trong mỗi nhánh cần tối thiểu **3 điểm** ở kỹ năng trước để mở kỹ năng sau.
- **Kỹ năng Trấn Phái**: mở ở **CS4** (+ 1000 vàng + Sư Môn cấp 7, 90.000 điểm + Trấn Phái Bảo Điển); hồi chiêu cố định **180 giây**.

## 3. Công thức chiến đấu (giữ nguyên bản gốc)
| Chỉ số | Công thức / Giới hạn |
|---|---|
| **Vô cụ (%)** | Nhân sát thương nhận vào với `1 / (1 + voCu)` — áp dụng cho **cả độc sát** |
| **Giảm ST phải chịu (%)** | Nhân sát thương nhận vào với `1 / (1 + giamST)` — **không** áp dụng cho độc sát |
| **Phá địch (%)** | Khuếch đại tổng sát thương gây ra `× (1 + phaDich)` (kể cả độc sát) |
| **Tốc độ tấn công** | Tối đa **400** điểm = **2.0 đòn/giây** (`0.5s` giãn cách) |
| **Tốc độ di chuyển** | Tối đa **522** (đi bộ), **840** (cưỡi ngựa; Dương Môn Thương/Cung Kỵ **640** trước khi nâng Kỵ Thuật) |
| **Tốc độ xuất chiêu (%)** | Thời gian thi triển `= baseCastTime / (1 + tdxc)` |
| **Bạo kích** | Tỉ lệ cuối `clamp(crit - targetCritDef * (1 - ignoreCritDef), 5%, 40%)` (trừ hệ phái đặc biệt) |
| **Né tránh** | Tỉ lệ né `clamp(dodge * (1 - ignoreDodge) - accuracy, 5%, 40%)` |
| **Triệt tiêu ST Ngoại/Nội (%)** | Giảm trực tiếp % sát thương nhận vào, tối đa **40%** |
| **Tỉ lệ phát động chiêu phụ** | Tối đa **80%** (tính cả tỉ lệ gốc của kỹ năng) |
| **Độc sát** | Bỏ qua toàn bộ ngoại/nội phòng và giảm ST thường; chịu ảnh hưởng của Phá địch, Vô cụ, Tỉ lệ độc sát, Kháng độc |

## 4. Ngũ Hành (8 hệ)
- Tương khắc vòng tròn: **Kim → Mộc → Thổ → Thủy → Hỏa → Kim** (`+25%` khi khắc, chịu `+25%` khi bị khắc).
- **Vô hệ**: chịu `+15%` từ 5 ngũ hành; đánh **Âm hệ** giảm `90%`.
- **Âm hệ**: giảm `50%` từ 5 ngũ hành, giảm `90%` từ Vô hệ.
- **Quang hệ**: gây `100%` lên mọi hệ (kể cả Âm hệ).

## 5. Trạng thái khống chế (CC)
1. **Làm chậm**: giảm tốc chạy & tốc đánh.
2. **Choáng**: cấm di chuyển, tấn công, dùng chiêu; ngắt thi triển.
3. **Tê liệt**: cấm di chuyển; ngắt thi triển.
4. **Thọ thương**: tăng **+30%** sát thương nhận vào; trúng liên tiếp ngắt thi triển.
5. **Điểm huyệt / Phong bế**: giảm tối đa tốc chạy, cấm dùng kỹ năng; ngắt thi triển.
6. **Hỗn loạn**: mất quyền điều khiển nhân vật.
7. **Đẩy lùi / Kéo tới**: cưỡng chế dịch chuyển vị trí.
8. **Đánh ngã**: cấm di chuyển, tấn công, dùng kỹ năng.
