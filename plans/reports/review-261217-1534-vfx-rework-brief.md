# Review: docs/specs/vfx-rework-brief.md

Kết luận: brief có khung tốt (8 archetype tái sử dụng, bảng màu ngũ hành, đối chiếu icon/tên) nhưng chưa đủ để giao việc. Phần mapping archetype được sinh tự động theo từ khóa nên sai nhiều chỗ, và pipeline sự kiện VFX hiện tại không mang đủ dữ liệu để vẽ phần lớn archetype.

## 1. Lỗi nhất quán nội bộ
- Mục 2 định nghĩa 8 archetype nhưng bảng dùng `ElementalBurst` (không có định nghĩa), còn `TranPhaiUltimate` được định nghĩa mà không chiêu nào dùng. 10 chiêu Trấn Phái đang rải ra AuraBuff/DashTrail/PoisonNova.
- Cột "Biểu thị VFX" copy nguyên văn theo archetype: mọi AuraBuff đều "chuông vàng", mọi PoisonNova đều "xanh lục/tím", kể cả Thiếu Lâm (Kim) hay Nga My (Thủy). Bảng màu ngũ hành ở mục 1 không được áp vào bảng.
- Mô tả gốc bị cắt ở ~95 ký tự giữa chữ, mất đúng thông tin VFX cần (số đòn, bán kính, số tia sét, thời gian).
- Tên ngũ hành trong tiêu đề mất dấu ("Thuy", "Tho", "Hoa", "Moc").
- "100 chiêu" thực chất là 91 chiêu riêng + Khinh Công lặp 10 lần.

## 2. Mapping archetype sai (ví dụ, chưa phải toàn bộ)
| Chiêu | Brief | Mô tả gốc nói | Nên là |
|---|---|---|---|
| Nhiên Mộc Đao Pháp (TL) | PoisonNova | Đao pháp đánh hệ mộc | ConeSlash màu Kim |
| Liên Hoa Tâm Kinh (NM) | PoisonNova | Buff tốc xuất chiêu | AuraBuff Thủy |
| Thâu Long Chuyển Phụng (CB) | LinearProjectile | Buff học trộm võ công | AuraBuff |
| Huyền Vũ Kiếm Trận (VĐ) | LinearProjectile | Khiên nội khí chặn đòn | AuraBuff (khiên) |
| Thiên Kiếp Phần (MG) | AuraBuff | Đâm đao gây sát thương | ConeSlash/thrust |
| Cuồng Diễm Bôn (MG, Trấn Phái) | AuraBuff | Xông thẳng tới địch | DashTrail lửa |
| Dẫn Hồn Tà Chú (NĐ) | AuraBuff | Nguyền lên mục tiêu | Debuff bám mục tiêu |
| Ngự Thi Thuật (NĐ) | PoisonNova | Triệu hồi cương thi | Summon (thiếu archetype) |
| Truy Tâm Tiễn (ĐM) | ConeSlash | Phóng ám khí liên tiếp | LinearProjectile nhiều viên |
| Chích Phong Tuyền, Thiên Hoành Thương | ConeSlash 120° | Xoay vòng quanh thân | Whirl 360° |
| Bá Hoàng Đoạn (MG) | MultiWaveAoE | Đánh theo đường thẳng phía trước | Line/wave |
| Đảo Hải Thương (DG, Trấn Phái) | DashTrail | Tấn công diện rộng | TranPhaiUltimate |
| Phá Quan Thuật (ĐM) | ElementalBurst | Gỡ bẫy | Hiệu ứng nhỏ tại bẫy |

Đề xuất: làm lại mapping thủ công dựa trên mô tả đầy đủ + `effects.kind`, cho từng chiêu một hàng có kiểm duyệt.

## 3. Thiếu archetype
- `Whirl360` (xoay vòng), `LineWave` (sóng/đường thẳng), `TargetDebuff` (độc/chậm/nguyền bám địch), `Trap` (bẫy Đường Môn: đặt, chờ, kích nổ), `Summon` (cương thi Ngũ Độc), `Heal` (Phổ Tế Chúng Sinh, hồi máu đồng đội).
- Chiêu bị động (29/100) không nên có aura bám thân suốt trận. Đề xuất `None` hoặc chỉ một lần sáng khi học/tăng cấp; tránh 3-4 aura chồng nhau trên một nhân vật.

## 4. Pipeline code không đủ dữ liệu (chặn việc làm)
- `SpawnCombatVfx(skillId, x, z, dmg, isCrit)` chỉ có vị trí trúng đòn. ConeSlash, LinearProjectile, DashTrail cần vị trí người ra chiêu + hướng; AuraBuff cần node mục tiêu + thời lượng. Cần mở rộng sự kiện, ví dụ tách `OnSkillCast(casterId, skillId, origin, dir, target)` và `OnSkillHit(...)`.
- Sự kiện này đi qua RPC `RpcCombatVfx` (`Net/CoopNetworkManager.cs:1098`), nên đổi payload là đổi giao thức co-op; brief cần ghi rõ.
- `EmitCombatVfx` gọi một lần cho mỗi nạn nhân (`CoopNetworkManager.cs:773`). AoE trúng 10 quái sẽ sinh 10 bộ VFX, mỗi bộ có `OmniLight3D` riêng. Cần: VFX chiêu sinh một lần khi cast, hit spark nhẹ cho từng nạn nhân, giới hạn số light động.
- Màu hiện chọn bằng `skillId.Contains(...)` trong `MainController.cs:548`. Nên đưa `element`/`vfxArchetype` vào dữ liệu thay vì đoán theo chuỗi.

## 5. Dữ liệu
- Mapping nên nằm trong dữ liệu máy đọc được (`skills.json` thêm `vfx: { archetype, element, radius, durationOverride, model }`), bảng md chỉ là bản sinh ra để duyệt. Nếu không, hai nguồn sẽ lệch nhau.
- `effects` trong `skills.json` đang là placeholder: radius chỉ có 2.5/4.5/7, dashDistance gần như luôn 6. Muốn VFX khớp vùng sát thương thì phải đọc radius từ effect, và cần ghi nhận số liệu gameplay này chưa đúng.
- `data/raw/vfx/` có ~40 model VFX gốc VLKT đã trích (`DGT_effect*`, `NDTH_doctrao`, `MGD_CanKhonDaiNaDi`, ...) kèm `.vfx.json`, còn `vfxModelPath` của cả 100 chiêu đều trống. Brief nên quyết định: dùng lại model gốc khi có, archetype procedural làm fallback.

## 6. Thiếu để nghiệm thu
- Thông số theo archetype: thời lượng, pha (cast/travel/impact/linger), điểm gắn (chân/tay/vũ khí), scale theo radius.
- Ngân sách hiệu năng: số hạt tối đa, số light động, pooling thay vì `new` + `QueueFree` mỗi lần.
- Âm thanh (có `AudioManager.cs`), rung camera chỉ cho Trấn Phái.
- Thứ tự làm và tiêu chí xong: ví dụ làm hạ tầng sự kiện trước, rồi 1 phái mẫu (Thiếu Lâm có spec riêng `monphai-thieulam.md`), rồi nhân rộng.

## Câu hỏi chưa giải quyết
- Ưu tiên model VFX gốc hay procedural hoàn toàn?
- Có chấp nhận đổi giao thức RPC co-op (client cũ không tương thích)?
- Có sửa `effects` (radius, số đòn) theo mô tả gốc trong cùng đợt, hay tách riêng?
