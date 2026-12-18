# Đặc tả VFX & Kiểm Toán Kỹ Năng (100% Khớp Dữ Liệu Map VLKT v2.396)

> **Trạng thái (17/12/2026): đã bị thay thế.** File này do `tools/extract/src/audit-and-fix-skills.mjs` sinh ra, archetype đoán theo từ khóa và số liệu là công thức tạm. Đừng sửa tay. Kế hoạch thay thế: `plans/261217-1534-vfx-combat-rework/plan.md`; bảng duyệt mới sẽ là `docs/specs/vfx-skill-table.md` (sinh tự động, có nguồn số liệu). Bảng màu ngũ hành ở mục 1 vẫn dùng.

> Tài liệu này được sinh trực tiếp từ `Units/CampaignAbilityStrings.txt` để đối chiếu 1-1 **Icon ↔ Tên tiếng Việt ↔ Mô tả gốc**, đồng thời mô tả chi tiết cách biểu thị VFX cho từng kỹ năng để rework bằng Godot 4.7 (`GPUParticles3D` + Shader + Mesh/Ribbon).

## 1. Điểm tích hợp trong codebase Godot 4.7
- Dữ liệu kỹ năng: `game/Content/skills.json` (mỗi kỹ năng có `id`, `name`, `hotkey`, `iconPath`, `description`, `effects`, `branchIndex`).
- Điểm sinh VFX khi đánh / dùng chiêu: `MainController.SpawnCombatVfx(string skillId, float x, float z, float dmg, bool isCrit)` trong `game/MainController.cs`.
- Nơi dọn vật liệu GLB & texture hạt tròn mềm: `game/Presentation/VfxSidecarLoader.cs`.
- Bảng màu ngũ hành chuẩn:
  - **Kim** (Thiếu Lâm, Dương Gia): Vàng kim `#FFD15C` + trắng sáng `#FFF6D6`
  - **Mộc** (Đường Môn, Ngũ Độc): Xanh ngọc độc `#3CE66B` + tím độc `#9D4EDD`
  - **Thủy** (Nga My, Thuý Yên): Xanh băng `#4CC9F0` + trắng tuyết `#E0FBFC`
  - **Hỏa** (Cái Bang, Minh Giáo): Cam lửa `#FF5400` + vàng rực `#FFBD00`
  - **Thổ** (Võ Đang, Côn Lôn): Tím lôi `#8338EC` + vàng đất `#E9C46A`

## 2. Danh sách 8 Archetype VFX cần xây dựng (Tái sử dụng cho toàn bộ 100 chiêu)
| Archetype | Mô tả hiển thị Godot 4.7 |
|---|---|
| `ConeSlash` | Quạt chém hình nón (mesh vòng cung + shader UV cuộn nhanh 0.25s + tia lửa va chạm theo hướng mặt). |
| `LinearProjectile` | Thực thể bay tốc độ cao (đầu năng lượng + ribbon đuôi + `GPUParticles3D` trail + nổ khi va chạm). |
| `GroundSlam` | Vòng sóng xung kích phẳng mở rộng nhanh + decal nứt đất mờ dần + tia sáng dựng đứng. |
| `MultiWaveAoE` | Vòng trận pháp xoay trên mặt đất + 3–5 đợt đạn/kiếm/sét rơi từ độ cao +8m xuống trong 1.8s. |
| `AuraBuff` | Vòng hào quang / chuông / bát quái bám trực tiếp lên `Node3D` nhân vật trong suốt thời gian buff. |
| `PoisonNova` | Đám mây khói độc bán trong suốt (`Subtracted/Alpha` noise shader) + bong bóng độc bốc lên. |
| `DashTrail` | 3 bóng mờ (afterimage) để lại dọc đường lướt + vòng khí bùng tại điểm đáp (Khinh Công). |
| `TranPhaiUltimate` | Hiệu ứng toàn vùng bán kính 8m, cột sáng lớn + trận đồ + rung camera nhẹ + `OmniLight3D` mạnh. |

## 3. Bảng kiểm toán 100% Kỹ năng 10 Môn Phái (Icon ↔ Tên ↔ Mô tả gốc ↔ VFX)

### Thiếu Lâm (Ngũ hành: Kim — Prefix gốc: `TLTG`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_TLTG1.png` | **Hỗn Nguyên Nhất Khí Công** | `AuraBuff` | Hỗ trợ bị động - Thiếu lâm tục gia nhập môn tâm pháp, giúp nâng cao sinh lực bản thân - Sinh lự... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_TLTG2.png` | **Thiếu Lâm Đao Pháp** | `AuraBuff` | Hỗ trợ bị động - Thiếu lâm tục gia đao thuật căn bản, nâng cao kỹ xảo dùng đao - Công kích ngoạ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_TLTG3.png` | **Trảm Ma Đao Pháp** | `ConeSlash` | Chủ động tấn công - Thiếu lâm đao thuật sơ cấp, ra đòn nhanh khi đối kháng - Vung đao liên tiếp... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `R` | Nhánh 2 | `BTNSpell_TLTG4.png` | **Kim Chung Tráo** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Thiếu lâm độc môn tâm pháp, tăng phòng ngự ngoại công - Phòng ngự... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_TLTG5.png` | **Thiếu Lâm Côn Pháp** | `AuraBuff` | Hỗ trợ bị động - Thiếu lâm tục gia côn thuật căn bản, nâng cao kỹ xảo dùng côn - Tốc độ tấn côn... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `F` | Nhánh 2 | `BTNSpell_TLTG6.png` | **Xá Thân Quyết** | `DashTrail` | Chủ động tấn công - Thiếu lâm ngoại gia tuyệt học, dễ dàng khống chế đối phương - Lao vào kẻ đị... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `Z` | Nhánh 3 | `BTNSpell_TLTG7.png` | **Nhiên Mộc Đao Pháp** | `PoisonNova` | Chủ động tấn công - Thiếu lâm đao pháp trung cấp, hiệu quả khi đối kháng hệ mộc - Tấn công địch... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `X` | Nhánh 3 | `BTNSpell_TLTG8.png` | **Phong Ma Côn Pháp** | `GroundSlam` | Chủ động tấn công - Thiếu lâm côn thuật trung cấp, tấn công mục tiêu nhiều mục tiêu phía trước ... → *Vòng chấn động nứt đất lan rộng 360° + cột bụi/khí ngũ hành bốc lên từ tâm.* |
| `T` | Trấn Phái | `BTNSpell_TLTG10.png` | **Vô Thường Côn Pháp** | `GroundSlam` | Chủ động tấn công - Thiếu lâm côn thuật cao cấp, đẩy lùi đối phương - Xoay côn tấn công mục tiê... → *Vòng chấn động nứt đất lan rộng 360° + cột bụi/khí ngũ hành bốc lên từ tâm.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Dương Gia (Ngũ hành: Kim — Prefix gốc: `DGT`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_DGT1.png` | **Dương Gia Thương Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Dương môn thương kỵ tâm pháp, tăng phòng thủ và kỵ thuật - Tốc độ tấn công tăn... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_DGT2.png` | **Dương Gia Thương Pháp Tổng Quyết** | `AuraBuff` | Hỗ trợ bị động - Dương môn thương pháp cơ bản, tăng lực tấn công khi sử dụng thương - Sát thươn... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_DGT3.png` | **Dương Gia Phá Phong Thương** | `ConeSlash` | Chủ động tấn công - Dương môn thương pháp sơ cấp, liên tục tấn công mục tiêu - Thức thứ 1, tấn ... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `R` | Nhánh 2 | `BTNSpell_DGT4.png` | **Dương Gia Bôn Lang Thương** | `ElementalBurst` | Chủ động tấn công - Dương Môn thương pháp sơ cấp, tấn công cực nhanh cùng lúc nhiều mục tiêu - ... → *Bùng nổ nội lực hệ Kim dạng sóng khí + hạt phát sáng.* |
| `D` | Nhánh 2 | `BTNSpell_DGT5.png` | **Dương Gia Ngự Mã Thuật** | `AuraBuff` | Hỗ trợ bị động - Dương môn mã thuật sơ cấp, tăng phòng ngự khi cưỡi ngựa Khi cưỡi ngựa nhận đượ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `F` | Nhánh 2 | `BTNSpell_DGT6.png` | **Dương Gia Thiên Hoành Thương** | `ConeSlash` | Chủ động tấn công - Dương Môn thương pháp trung cấp, chuyển thương xoay vòng khiến kẻ địch bị c... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `Z` | Nhánh 3 | `BTNSpell_DGT7.png` | **Dương Gia Xảo Chiến Quyết** | `ElementalBurst` | Hỗ trợ chủ động - Dương môn kỵ thuật trung cấp, tăng uy lực của đòn tấn công kế tiếp - Lập tức ... → *Bùng nổ nội lực hệ Kim dạng sóng khí + hạt phát sáng.* |
| `X` | Nhánh 3 | `BTNSpell_DGT8.png` | **Dương Gia Chiến Định Quyết** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Tâm pháp trung cấp Dương Môn, sừng sững như Thái Sơn giữa vạn quâ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `T` | Trấn Phái | `BTNSpell_DGT9.png` | **Dương Gia Đảo Hải Thương** | `DashTrail` | Chủ động tấn công - Dương Môn thương pháp cao cấp, tấn công diện rộng phá giải đội hình kẻ địch... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Nga My (Ngũ hành: Thuy — Prefix gốc: `NMK`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_NMK1.png` | **Ngọc Nữ Tâm Kinh** | `AuraBuff` | Hỗ trợ bị động - Xuất gia nhập môn tâm pháp, tăng nội khí - Phòng ngự nội công tăng  - Nội lực ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_NMK2.png` | **Ngọc Nữ Kiếm Pháp** | `ConeSlash` | Chủ động tấn công - Nga my nội công sơ cấp, đánh mục tiêu theo đường thẳng - Liên tiếp tấn công... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `E` | Nhánh 1 | `BTNSpell_NMK3.png` | **Phổ Tế Chúng Sinh** | `AuraBuff` | Hồi phục - Nga my phật pháp sơ cấp, giúp phe mình hồi phục sinh lực - Khiến bản thân và đồng độ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `R` | Nhánh 2 | `BTNSpell_NMK4.png` | **Nga My Phật Ý** | `AuraBuff` | Hỗ trợ bị động - Nga my tâm pháp, tăng hiệu quả phật pháp - Sinh lực tối đa tăng % - Tỉ lệ hồi ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_NMK5.png` | **Độ Nguyên Quyết** | `AuraBuff` | Hỗ trợ bị động - Nga my tâm pháp trung cấp, giúp gia tăng nội khí - Nội lực tối đa tăng % - Tỉ ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `F` | Nhánh 2 | `BTNSpell_NMK6.png` | **Phật Quang Phổ Chiếu** | `AuraBuff` | Hỗ trợ phòng thủ - Nga my phật pháp trung cấp, tăng phòng ngự ngoại công phe mình Hỗ trợ cho tấ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `Z` | Nhánh 3 | `BTNSpell_NMK7.png` | **Liên Hoa Tâm Kinh** | `PoisonNova` | Hỗ trợ tấn công chính diện - Nga my phật pháp trung cấp, đả thông kinh mạch, giúp xuất chiêu nh... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `X` | Nhánh 3 | `BTNSpell_NMK8.png` | **Lưu Thủy Quyết** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Nga my phật pháp trung cấp, nâng cao tốc độ di chuyển - Tốc độ di... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `T` | Trấn Phái | `BTNSpell_NMK9.png` | **Thanh Âm Phạn Xướng** | `ElementalBurst` | Hỗ trợ chủ động - Nga my phật pháp cao cấp, giải trừ hiệu quả phụ cho phe mình - Tỉ lệ % khiến ... → *Bùng nổ nội lực hệ Thuy dạng sóng khí + hạt phát sáng.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Võ Đang (Ngũ hành: Tho — Prefix gốc: `VDK`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_VDK1.png` | **Võ Đang Kiếm Kinh** | `AuraBuff` | Hỗ trợ bị động - Võ Đang đệ tử đạo gia nhập môn tâm pháp, giúp hồi phục nội khí - Nội lực tối đ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_VDK2.png` | **Võ Đang Kiếm Pháp** | `LinearProjectile` | Chủ động tấn công - Võ Đang kiếm pháp căn bản, dùng kiếm khí tấn công đường thẳng - Lực tấn côn... → *Đạn khí / kiếm khí / rồng năng lượng bay theo đường thẳng từ tay nhân vật tới mục tiêu, để lại đuôi hạt sáng và nổ khi trúng.* |
| `E` | Nhánh 1 | `BTNSpell_VDK3.png` | **Thái Thanh Kiếm Khí** | `LinearProjectile` | Chủ động tấn công - Võ Đang kiếm pháp trung cấp, kiếm khí dũng mãnh sát thương kẻ địch - Kiếm k... → *Đạn khí / kiếm khí / rồng năng lượng bay theo đường thẳng từ tay nhân vật tới mục tiêu, để lại đuôi hạt sáng và nổ khi trúng.* |
| `R` | Nhánh 2 | `BTNSpell_VDK4.png` | **Tích Dương Kiếm Khí** | `LinearProjectile` | Chủ động tấn công - Võ Đang kiếm pháp trung cấp, kiếm khí mạnh mẽ đốt cháy kẻ địch - Kiếm khí h... → *Đạn khí / kiếm khí / rồng năng lượng bay theo đường thẳng từ tay nhân vật tới mục tiêu, để lại đuôi hạt sáng và nổ khi trúng.* |
| `D` | Nhánh 2 | `BTNSpell_VDK5.png` | **Bôn Lôi Kiếm Quyết** | `ConeSlash` | Chủ động tấn công - Võ Đang kiếm pháp sơ cấp, vận khí khiến kẻ địch bị chấn động - Kiếm khí sấm... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `F` | Nhánh 2 | `BTNSpell_VDK6.png` | **Vô Ngã Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Võ Đang độc môn tâm pháp, dùng nội khí chống lại sức tấn công bên ngoài - Dùng... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `Z` | Nhánh 3 | `BTNSpell_VDK7.png` | **Triền Mộng Kiếm Ý** | `MultiWaveAoE` | Chủ động tấn công - Võ đang kiếm pháp trung cấp, khiến đối phương di chuyển chậm chạp - Mỗi giâ... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `X` | Nhánh 3 | `BTNSpell_VDK8.png` | **Huyền Vũ Kiếm Trận** | `LinearProjectile` | Chủ động tấn công - Võ Đang kiếm pháp trung cấp, chặn lực đánh bên ngoài - Nội khí tạo thành mộ... → *Đạn khí / kiếm khí / rồng năng lượng bay theo đường thẳng từ tay nhân vật tới mục tiêu, để lại đuôi hạt sáng và nổ khi trúng.* |
| `T` | Trấn Phái | `BTNSpell_VDK9.png` | **Lạc Sương Kiếm Ý** | `ElementalBurst` | Chủ động tấn công - Võ đang kiếm pháp trung cấp, khiến động tác đối phương chậm chạp - Mỗi giây... → *Bùng nổ nội lực hệ Tho dạng sóng khí + hạt phát sáng.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Đường Môn (Ngũ hành: Moc — Prefix gốc: `DMAK`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_DMAK00.png` | **Phá Quan Thuật** | `ElementalBurst` | Bí thuật - Đường môn bí thuật, tháo gỡ tất cả các cạm bẫy đã cài đặt - Xóa bỏ tất cả cạm bẫy đã... → *Bùng nổ nội lực hệ Moc dạng sóng khí + hạt phát sáng.* |
| `W` | Nhánh 1 | `BTNSpell_DMAK1.png` | **Đường Môn Ám Khí** | `AuraBuff` | Hỗ trợ bị động - Đường Môn nhập môn tâm pháp, nâng cao kỹ xảo sử dụng ám khí - Tốc độ tấn công ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_DMAK2.png` | **Tâm Nhãn** | `AuraBuff` | Hỗ trợ bị động - Đường Môn ám khí thuật căn bản, tăng sát thương khi sử dụng ám khí - Né tránh ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `R` | Nhánh 2 | `BTNSpell_DMAK3.png` | **Độc Thích Cốt** | `PoisonNova` | Cạm Bẫy - Đường Môn cạm bẫy sơ cấp, trong phạm vi nhất định khiến đối phương trúng độc - Tiêu h... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `D` | Nhánh 2 | `BTNSpell_DMAK4.png` | **Truy Tâm Tiễn** | `ConeSlash` | Chủ động tấn công - Đường Môn ám khí thuật trung cấp, ra đòn liên tiếp lên kẻ địch - Tung ra ph... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `F` | Nhánh 2 | `BTNSpell_DMAK5.png` | **Câu Hồn Tĩnh** | `PoisonNova` | Cạm Bẫy - Đường Môn cạm bẫy trung cấp, trong phạm vi nhỏ khiến đối phương bị chậm - Tiêu hao 1 ... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `Z` | Nhánh 3 | `BTNSpell_DMAK6.png` | **Tôi Độc Bí Thuật** | `AuraBuff` | Hỗ trợ bị động - Đường Môn độc môn tâm pháp, bôi độc vào vũ khí - Độc sát tăng thêm  - Độc sát ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `X` | Nhánh 3 | `BTNSpell_DMAK7.png` | **Xuyên Tâm Thích** | `PoisonNova` | Cạm Bẫy - Đường Môn cạm bẫy trung cấp, trong phạm vi nhất định khiến đối phương trúng độc - Tiê... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `T` | Trấn Phái | `BTNSpell_DMAK8.png` | **Đoạt Phách Phiên** | `PoisonNova` | Cạm Bẫy - Đường Môn cạm bẫy trung cấp, trong phạm vi nhất định khiến đối phương bị phong bế - T... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Cái Bang (Ngũ hành: Hoa — Prefix gốc: `CBB`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_CBB1.png` | **Thiên Hành Khí Công** | `AuraBuff` | Hỗ trợ bị động - Cái Bang ô y đệ tử nhập môn tâm pháp, tăng thân pháp - Tốc độ tấn công tăng  -... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_CBB2.png` | **Cái Bang Côn Pháp** | `AuraBuff` | Hỗ trợ bị động - Cái Bang côn pháp cơ bản, nâng cao kỹ xảo dùng côn - Sát thương ngoại công tăn... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_CBB3.png` | **Khu Xà Côn Pháp** | `GroundSlam` | Chủ động tấn công - Cái Bang côn pháp sơ cấp, liên tục xuất chiêu - Tấn công mục tiêu trong phạ... → *Vòng chấn động nứt đất lan rộng 360° + cột bụi/khí ngũ hành bốc lên từ tâm.* |
| `R` | Nhánh 2 | `BTNSpell_CBB5.png` | **Nê Thu Công** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Cái Bang tâm pháp trung cấp, di chuyển nhanh nhẹn - Mỗi 3 giây có... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_CBB7.png` | **Thâu Long Chuyển Phụng** | `LinearProjectile` | Hỗ trợ chủ động - Cái bang ô y độc môn tâm pháp, học trộm võ công môn phái khác - Nhận được trạ... → *Đạn khí / kiếm khí / rồng năng lượng bay theo đường thẳng từ tay nhân vật tới mục tiêu, để lại đuôi hạt sáng và nổ khi trúng.* |
| `F` | Nhánh 2 | `BTNSpell_CBB10.png` | **Bá Vương Tạ Giáp** | `GroundSlam` | Chủ động tấn công - Cái Bang bổng pháp cao cấp, phá hỏng phòng cụ đối phương - Kẻ địch khi nhận... → *Vòng chấn động nứt đất lan rộng 360° + cột bụi/khí ngũ hành bốc lên từ tâm.* |
| `Z` | Nhánh 3 | `BTNSpell_CBB11.png` | **Đả Cẩu Bổng Pháp** | `GroundSlam` | Chủ động tấn công - Cái Bang côn pháp thượng thừa, đánh liên tục khiến đối thủ khó thoát - Thức... → *Vòng chấn động nứt đất lan rộng 360° + cột bụi/khí ngũ hành bốc lên từ tâm.* |
| `X` | Nhánh 3 | `BTNSpell_CBB12.png` | **Thâu Thiên Hoán Nhật** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Cái Bang tâm pháp thượng thừa, khiến bản thân bất hoại - Nhận đượ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `T` | Trấn Phái | `BTNSpell_CBB13.png` | **Đả Cẩu Côn Trận** | `MultiWaveAoE` | Chủ động tấn công - Côn trận trấn phái cái bang, phong kín kẻ địch gây uy lực lớn trên phạm vi ... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Ngũ Độc (Ngũ hành: Moc — Prefix gốc: `NDTH`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_NDTH1.png` | **Vạn Độc Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Ngũ Độc tà hiệp nhập môn tâm pháp, tăng tà khí cơ thể - Tạo ra Tà Linh bằng th... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_NDTH2.png` | **Ngự Thi Thuật** | `PoisonNova` | Tà chú triệu hồi - Ngũ Độc tà chú sơ cấp, biến thi thể thành cương thi tấn công kẻ địch - Sử dụ... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `E` | Nhánh 1 | `BTNSpell_NDTH3.png` | **Ngũ Độc Đao Pháp** | `AuraBuff` | Hỗ trợ bị động - Ngũ Độc tà hiệp đao pháp cơ bản, tấn công kèm theo độc sát - Đánh thường tạo r... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `R` | Nhánh 2 | `BTNSpell_NDTH4.png` | **Dẫn Hồn Tà Chú** | `AuraBuff` | Tà chú tấn công - Ngũ Độc tà hiệp độc môn tà chú, người trúng phải sẽ bị cương thi tấn công - K... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_NDTH5.png` | **Thi Độc Thuật** | `PoisonNova` | Tà chú tấn công - Ngũ độc bí thuật cấp thấp, hút khí độc từ thi thể - Tạo ra một đám khói độc t... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `F` | Nhánh 2 | `BTNSpell_NDTH6.png` | **Tạp Thi Tà Khí** | `AuraBuff` | Hỗ trợ bị động - Ngũ độc tà công trung cấp, tăng sức chịu đựng của Cương Thi - Cương Thi nhận đ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `Z` | Nhánh 3 | `BTNSpell_NDTH7.png` | **Vạn Độc Đoạt Mệnh Đao** | `ConeSlash` | Chủ động tấn công - Ngũ Độc đao pháp trung cấp, song đao bay lượn, ra đòn hiểm độc - Thức thứ 1... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `X` | Nhánh 3 | `BTNSpell_NDTH8.png` | **Âm Tà Hấp Hồn Khí** | `AuraBuff` | Tà chú hồi phục - Ngũ độc tà công trung cấp, hấp thụ âm khí trên cương thi để hồi phục cơ thể -... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `T` | Trấn Phái | `BTNSpell_NDTH9.png` | **Thôi Thi Tà Khí** | `PoisonNova` | Tà chú hỗ trợ tấn công - Ngũ độc tà công cao cấp, dùng nội khí điều khiển cương thi tấn công - ... → *Làn sương độc xanh lục/tím cuộn xoáy lan rộng quanh mục tiêu, kèm bọt khí độc nổi lên.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Côn Lôn (Ngũ hành: Tho — Prefix gốc: `CLTS`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_CLTS1.png` | **Thái Ất Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Tâm pháp nhập môn đệ tử Côn Lôn, gia tăng nội khí - Nội lực tối đa tăng  - Tỉ ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_CLTS2.png` | **Lôi Tế** | `AuraBuff` | Hỗ trợ bị động - Bùa pháp côn lôn, đốt bùa tế trời gọi sấm chớp - Tăng sát thương kỹ năng lôi h... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_CLTS3.png` | **Thiên Lôi Phù** | `MultiWaveAoE` | Chủ động tấn công - Bùa pháp hệ lôi sơ cấp Côn Lôn, dùng sức mạnh Thiên Lôi đâm xuyên tà ác - D... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `R` | Nhánh 2 | `BTNSpell_CLTS4.png` | **Phong Tế** | `AuraBuff` | Hỗ trợ bị động - Bùa pháp côn lôn, đốt bùa tế trời gọi gió - Tốc độ tấn công tăng  - Tốc độ thi... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_CLTS5.png` | **Cuồng Lôi Phù** | `MultiWaveAoE` | Chủ động tấn công - Bùa pháp hệ lôi sơ cấp Côn Lôn, tạo cuồng lôi hủy diệt yêu ma - Phạm vi ngẫ... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `F` | Nhánh 2 | `BTNSpell_CLTS6.png` | **Ngự Phong Quyết** | `AuraBuff` | Hỗ trợ phòng thủ chính diện - Bùa pháp hệ phong sơ cấp Côn Lôn, gió lốc bao bọc, tăng nhanh tốc... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `Z` | Nhánh 3 | `BTNSpell_CLTS7.png` | **Oanh Lôi Phù** | `MultiWaveAoE` | Chủ động tấn công - Bùa pháp hệ lôi trung cấp Côn Lôn, sấm chớp giáng xuống tác động đến kẻ thù... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `X` | Nhánh 3 | `BTNSpell_CLTS8.png` | **Ngũ Lôi Chính Pháp Phù** | `MultiWaveAoE` | Chủ động tấn công - Bùa pháp hệ lôi trung cấp Côn Lôn, năm luồng sét chiếu vào yêu ma - Gọi 5 l... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `T` | Trấn Phái | `BTNSpell_CLTS9.png` | **Dương Sa Quyết** | `AuraBuff` | Hỗ trợ bị động - Bùa pháp Côn Lôn trung cấp, cuồng sa hộ thể, huyết khí dâng trào - Sinh lực tố... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Thuý Yên (Ngũ hành: Thuy — Prefix gốc: `TYVT`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_TYVT1.png` | **Phong Vũ Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Tâm pháp nhập môn Thúy Yên Vũ Tiên, giúp hồi phục nội khí đồng thời tăng linh ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_TYVT2.png` | **Khởi Vũ** | `AuraBuff` | Hỗ trợ bị động - Động tác vũ đạo cơ bản của Thúy Yên Vũ Tiên, tiền đề để biểu diễn vũ đạo khác ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_TYVT3.png` | **Linh Miêu Vận** | `DashTrail` | Chủ động tấn công - Vũ đạo sơ cấp Thúy Yên Vũ Tiên, bước nhảy linh hoạt khiến kẻ thù rối loạn -... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `R` | Nhánh 2 | `BTNSpell_TYVT4.png` | **Vũ Vân Tâm Pháp** | `AuraBuff` | Hỗ trợ bị động - Thân pháp sơ cấp Thúy Yên Vũ Tiên, thân thể mềm mại, né tránh sát thương - Chí... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_TYVT5.png` | **Mị Hoa** | `DashTrail` | Chủ động tấn công - Vũ đạo sơ cấp Thúy Yên Vũ Tiên, bước nhảy tuyệt mỹ khiến kẻ địch mất đi ý t... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `F` | Nhánh 2 | `BTNSpell_TYVT6.png` | **Đoạn Vân Quyết** | `DashTrail` | Chủ động tấn công - Tâm pháp trung cấp Thúy yên Vũ Tiên, ngưng vũ đạo và tăng tốc độ di chuyển ... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `Z` | Nhánh 3 | `BTNSpell_TYVT7.png` | **Thu Nguyệt Phú** | `DashTrail` | Chủ động tấn công - Vũ đạo trung cấp Thúy Yên Vũ Tiên, múa điệu tương tư làm kẻ thù giảm phòng ... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `X` | Nhánh 3 | `BTNSpell_TYVT8.png` | **Điệp Oán** | `DashTrail` | Chủ động tấn công - Vũ đạo cao cấp Thúy Yên Vũ Tiên, nhảy điệu ai oán khiến tâm trạng kẻ thù nặ... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
| `T` | Trấn Phái | `BTNSpell_TYVT9.png` | **Thiên Lại Tâm Kinh** | `AuraBuff` | Hỗ trợ bị động - Tâm pháp trung cấp Thúy Yên Vũ Tiên, giúp bản thân giảm hỗn loạn và choáng, đồ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |

### Minh Giáo (Ngũ hành: Hoa — Prefix gốc: `MGTC`)
| Phím | Nhánh | Icon thật | Tên kỹ năng gốc | Archetype VFX | Mô tả ngắn & Biểu thị VFX |
|---|---|---|---|---|---|
| `Q` | Nhánh 1 | `BTNSpell_MGTC1.png` | **Thánh Hỏa Kim Lư Công** | `AuraBuff` | Hỗ trợ bị động - Tâm pháp nhập môn Minh Giáo, tăng sinh lực, chính xác và giới hạn số ô Nộ Khí ... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `W` | Nhánh 1 | `BTNSpell_MGTC2.png` | **Thánh Hỏa Đao Pháp** | `AuraBuff` | Hỗ trợ bị động - Đao pháp sơ cấp Minh Giáo, giúp tăng Nộ Khí khi tấn công thường - Công kích ng... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `E` | Nhánh 1 | `BTNSpell_MGTC3.png` | **Liệt Diệm Trảm** | `ConeSlash` | Chủ động tấn công - Đao pháp sơ cấp Minh Giáo, tấn công liên tục 2 lần - Lực tấn công % công kí... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `R` | Nhánh 2 | `BTNSpell_MGTC4.png` | **Kim Lô Hộ Thể** | `AuraBuff` | Hỗ trợ phòng ngự chủ động - Võ công sơ cấp Minh Giáo, tăng điểm phòng thủ ngoại công - Phòng ng... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `D` | Nhánh 2 | `BTNSpell_MGTC5.png` | **Thiên Kiếp Phần** | `AuraBuff` | Chủ động tấn công - Đao pháp trung cấp Minh Giáo, dùng mũi đao nóng đả thương kẻ thù. Kèm sát t... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `F` | Nhánh 2 | `BTNSpell_MGTC6.png` | **Ngưng Bích Hỏa** | `ElementalBurst` | Hỗ trợ phòng ngự chủ động - Võ công trung cấp Minh Giáo. Cầm đao chống đỡ, tăng tỷ lệ phòng ngự... → *Bùng nổ nội lực hệ Hoa dạng sóng khí + hạt phát sáng.* |
| `Z` | Nhánh 3 | `BTNSpell_MGTC7.png` | **Bá Hoàng Đoạn** | `MultiWaveAoE` | Chủ động tấn công - Đao pháp trung cấp Minh Giáo, tấn công tất cả kẻ thù trước mặt theo đường t... → *Vòng trận pháp hiện dưới chân vùng mục tiêu, giáng nhiều đợt kiếm/lôi/băng/độc từ trên trời xuống trong 1.5–2.5s.* |
| `X` | Nhánh 3 | `BTNSpell_MGTC8.png` | **Chích Phong Tuyền** | `ConeSlash` | Chủ động tấn công - Đao pháp trung cấp Minh Giáo, vung đao xoay vòng tấn công kẻ địch xung quan... → *Quạt chém hình nón (120°) theo hướng mặt nhân vật, vệt ribbon sáng sắc nét + tia lửa va chạm (2 nhịp nếu chiêu liên kích).* |
| `T` | Trấn Phái | `BTNSpell_MGTC9.png` | **Cuồng Diễm Bôn** | `AuraBuff` | Chủ động tấn công - Võ công trung cấp Minh Giáo, nhanh chóng tiếp cận kẻ thù - Xông thẳng về ph... → *Vòng hào quang / chuông vàng / trận đồ xoay bám theo chân & thân nhân vật trong suốt thời gian hiệu lực.* |
| `C` | Nhánh 4 | `BTNSpell_khinhcong.png` | **Khinh Công** | `DashTrail` | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 Cần 1 thể lực để sử dụng khinh công Thể lực mỗi... → *Vệt tàn ảnh + luồng khí lướt theo hướng di chuyển, bùng khói nhẹ tại điểm xuất phát và đáp đất.* |
