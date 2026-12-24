# Minh Giáo Thánh Chiến — vòng triển khai VFX

Ngày 24/12/2026

## Đã làm

- Kiểm tra 15 kỹ năng, gồm 12 chủ động và 3 bị động/tâm pháp.
- Đối chiếu số đợt, bán kính, thời gian, Nộ Khí, sát thương và buff theo `game/Content/skills.json`, JASS đã port và test Core hiện có.
- Gắn preset riêng cho 12 chiêu chủ động trong `vfx-custom/overrides.json`.
- Thêm preset native dựa trên kỹ thuật Eteru Apache-2.0 ở `D:\VFX`.
- Sửa phòng thử để buff có override được hiển thị dù kỹ năng không có `BuffModel`.

## Ánh xạ chính

| Chiêu | VFX |
|---|---|
| Q Liệt Diệm Trảm | hai đường đao lửa lệch nhịp, tàn lửa |
| T Thiên Kiếp Phần | cột lửa nhiều vỏ, nhịp thiêu đốt 1 giây |
| R Chích Phong Tuyền | hai cung đao quay, 5 nhịp, lửa bám mép |
| W Bá Hoàng Đoạn | rãnh lửa theo đường bay |
| E Cuồng Diễm Bôn | vệt lửa tiếp cận và dấu đáp |
| D Bạo Sát Kình | nứt đất, lõi lửa, đá và tro |
| F Dương Viêm Bạo | nứt đất rộng và trụ lửa nhiều lớp |
| Z Càn Khôn Đại Na Di | `can_khon_opening` (hút khí rồi bung) và `can_khon_reversal` (hai luồng Càn/Khôn thành thái cực, quật trả kẻ đánh); thay vòng cột vàng cũ |
| S/G/X và Khí Hóa Du Long | hình buff riêng bám theo thân và proc |

## Kiểm tra

- `dotnet build game/VLKT.csproj -v q --no-restore` — pass, 0 error.
- `dotnet test game/Core.Tests --no-restore -v q` — pass, 3288/3288.
- `castall-smoke sects=minh_giao:thanh_chien` — đã thấy Q 2 hit, T 5 hit, R 5 đợt, W 3 hit, E 1 hit trong log trước timeout.
- Ảnh trước/sau nằm ở `_tmp/mgtc/before.jpg` và `_tmp/mgtc/new.jpg`.

## Còn lại

- Chụp và chỉnh D/F trên địa hình dốc thật.
- Chạy hết các chiêu cuối trong `castall-smoke` bằng runner tự đóng đúng hạn.
- Kiểm tra host/client cho từng hiệu ứng bám người.
- Chỉ đánh dấu nhánh hoàn tất sau vòng kiểm tra trên.

## Làm lại Z Càn Khôn Đại Na Di

- Bản cũ xấu vì cột sáng dựng bằng khối đặc nên trông như cọc, và chỉ sống 10 giây trong khi buff kéo dài 11–20 giây. Hình mới bám buff nên tắt đúng lúc buff hết.
- Kỹ thuật chuyển từ `twinVortex.js`, `waterBarrier.js`, `vortexSingularity.js` của Eteru.
- Core nay báo `BuffProcKind.Reflect` khi buff `ReflectDamagePct` phản đòn kỹ năng (trước đây không báo nên hình phản đòn không bao giờ chạy). Không đổi số liệu; áp dụng chung cho mọi buff loại này.
- Chiêu không phải gồng: di chuyển vẫn giữ buff, có test khoá.
- Phòng thử, chỉ chiêu Z: 536 FPS mức Cao, 666 FPS mức Thấp. `castall-smoke` 12/12 đạt.
- Chưa thử hai máy và chưa thấy cú phản đòn với quái thật trong game (mới thử ở phòng thử và bằng test).
