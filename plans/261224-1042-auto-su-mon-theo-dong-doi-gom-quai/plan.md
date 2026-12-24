# Auto: tự làm Sư Môn, theo đồng đội, gom quái cho chiêu diện rộng

Status: đã viết xong cả 6 giai đoạn (24/12/2026), chưa commit. Phần chưa kiểm: xem [báo cáo nghiệm thu](../reports/nghiem-thu-261224-auto-su-mon-theo-dong-doi.md).
Nguồn: [bản brainstorm](../reports/brainstorm-261224-1042-nang-cap-auto-su-mon-theo-dong-doi.md). Chỗ nào khác nhau thì theo kế hoạch này.

## Hợp đồng

**Kết quả mong muốn**
- Bật một lần, nhân vật tự nhận, đánh, trả Sư Môn và nhận mốc liên tục.
- Chọn một đồng đội, nhân vật tự chạy theo và đánh cùng, kể cả khi người đó đi Xa Phu hoặc vào phụ bản.
- Phái có chiêu diện rộng tự gom quái lại rồi mới ra chiêu, theo đúng hình và bán kính của chiêu.

**Ràng buộc**
- Không đổi số liệu chiêu, quái, thưởng, AI của quái.
- Auto chỉ gửi lệnh mà người chơi cũng gửi được. Host vẫn kiểm tra.
- Luật nằm trong `game/Core/AutoPlay`, không gắn với id chiêu, có test đúng con số.
- Bản lưu cũ vẫn mở được: mọi trường mới có giá trị mặc định.
- Không giới hạn lượt theo ngày hoặc trận.

**Đã chốt**
- Không tự đi mua thuốc. Hết thuốc thì gom ít hơn và nghỉ hồi máu, không dừng ngay.
- Sư Môn và theo đồng đội là hai chế độ riêng, không ghép với nhau (người dùng chốt 24/12/2026).
- Đi thật tới Chưởng Môn để trả nhiệm vụ (đề xuất ở brainstorm, người dùng không đổi).

**Ngoài phạm vi:** Dã Tẩu, Bang Hội, cốt truyện, tự đánh phụ bản một mình, Mật Thất Sư Môn, chạy khi đã tắt game.

**Tiêu chí nghiệm thu**
- 20 nhiệm vụ Sư Môn liên tiếp không chạm tay, có đủ quét quái, Tinh Anh và boss.
- Mọi mục tiêu quét quái có trong bảng Sư Môn đều đi tới được, kiểm bằng chạy thử tự động.
- Cùng nhân vật, cùng bãi, 10 phút: bật gom quái hạ nhiều quái hơn tắt gom ở các nhánh thử, và không chết nhiều hơn.
- Không con quái nào bị gom mà bỏ về hồi đầy máu do kéo quá tầm trong bài thử 10 phút.
- Người dẫn chạy 5 phút, có một chuyến Xa Phu: người theo bắt kịp trong 15 giây sau khi người dẫn dừng.
- Host và client đều chạy đúng. Toàn bộ Core.Tests qua, build `game/VLKT.csproj` sạch.

## Số liệu nền (đo ngày 24/12/2026)

| Số liệu | Giá trị | Hệ quả |
|---|---|---|
| Số quái cùng loại quanh một con, trung vị theo từng loại quái Sư Môn | trong 5 m: 1; 10 m: 1–4; 18 m: 2–7 | Ngưỡng đánh lan mặc định là 3 con, nên không gom thì hiếm khi đạt |
| Tầm phát hiện của quái Sư Môn | 14 m | Chỉ cần chạy ngang là quái đuổi, không cần đánh |
| Tầm kéo | `max(18, 2 × tầm phát hiện)` = 28 m từ chỗ đứng gốc | Quá tầm thì quái bỏ về và **hồi đầy máu** |
| Tốc chạy | quái 3,4 m/s; nhân vật gốc 5,0 m/s | Nhân vật vượt trước được, gom một vòng rồi quay lại |
| Tầm đánh của quái | 3,1 m hoặc 6,25 m, cộng bán kính thân | Quái tầm xa dừng thành vòng rộng, chiêu nhỏ không phủ hết |
| Hồi sinh quái thường | 10 giây | Gom chậm hơn mức này thì mất lợi |

## Kiến trúc

```
AutoTask: Luyện tại chỗ | Sư Môn | Theo đồng đội
   → điểm neo, bộ lọc mục tiêu, lệnh đi / nói chuyện
      → AutoPullPlanner: có nên gom, gom con nào, đứng ở đâu
         → AutoPlayBrain: sinh tồn, combo, chiêu (dùng AoeHitPredictor để ngắm)
            → lệnh mạng có sẵn
```

Mỗi nhịp 0,2 giây chỉ một tầng được ra lệnh di chuyển, theo thứ tự: sinh tồn → né vùng → việc (đi đường) → gom → tiếp cận.

## Giai đoạn

| # | Giai đoạn | Phụ thuộc | Trạng thái |
|---|---|---|---|
| 1 | [Nền móng: lớp việc và dữ liệu đồng bộ](phase-01-nen-mong.md) | — | xong |
| 2 | [Ngắm chiêu diện rộng đúng hình](phase-02-ngam-chieu-dien-rong.md) | 1 | xong |
| 3 | [Gom quái thông minh](phase-03-gom-quai.md) | 2 | xong |
| 4 | [Tự làm Sư Môn](phase-04-su-mon.md) | 1 (tốt nhất sau 3) | xong |
| 5 | [Theo và đánh cùng đồng đội](phase-05-theo-dong-doi.md) | 1, 4 | xong |
| 6 | [Né vùng, bảng trạng thái, nghiệm thu](phase-06-ne-vung-va-nghiem-thu.md) | 3, 4, 5 | xong |

Làm lần lượt, vì nhiều giai đoạn cùng sửa `AutoPlayBrain` và `AutoPlayDriver`. Mỗi giai đoạn xong đều chơi được.

## Rủi ro chính

- **Gom quá tay làm chết nhân vật.** Số con bắt đầu thấp và tăng dần theo máu thật còn lại.
- **Ngắm chiêu mới đổi cả mức Chiến đấu.** Đây là thay đổi có chủ ý: Auto vẫn không tự đi hay đổi mục tiêu ở mức này, chỉ đặt chiêu đúng chỗ hơn.
- **Đổi giao thức.** `NetProtocol.Version` 15 → 16, cả phòng phải cập nhật cùng bản.
