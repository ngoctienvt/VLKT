# Bảng kỹ năng & VFX (sinh tự động)

> Sinh bởi `tools/extract/src/write-skill-docs.mjs` từ `game/Content/skills.json`. Số hiệu ô, yêu cầu học, mana, hồi chiêu lấy từ JASS map gốc. `Nguồn` ghi "jass" khi bám bảng cấp/handler của map; "description" khi chỉ lấy từ chữ mô tả; phái Côn Lôn đã truy vết handler từng chiêu, 9 phái còn lại là bản nháp tự động (`autoDrafted`) — xem `plans/reports/` để biết phần chưa đối chiếu.

## Thiếu Lâm (Kim)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `thieu_lam_01` | Hỗn Nguyên Nhất Khí Công | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass |
| 2 | `thieu_lam_02` | Thiếu Lâm Đao Pháp | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass/passive |
| 3 | `thieu_lam_03` | Trảm Ma Đao Pháp | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 15+3 | 0s | 350%→1295% ×2 | GroundSlam | TLTG_target2.mdl, TLTG_target2.mdl | jass/description/description+jass |
| 4 | `thieu_lam_04` | Kim Chung Tráo | T | Chủ động | CS0 Lv20+2/cấp, 2đ | 0+0 | 5s | - | AuraBuff | - | default/jass |
| 5 | `thieu_lam_05` | Thiếu Lâm Côn Pháp | - | Bị động | CS0 Lv30+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 6 | `thieu_lam_06` | Xá Thân Quyết | E | Chủ động | CS0 Lv40+2/cấp, 2đ | 35+5 | 15s | 1000%→3700% | DashTrail | TLTG_buffcast1.mdl, TLTG_BuddhaSpirit.mdl | jass/description+jass/objectData |
| 7 | `thieu_lam_07` | Nhiên Mộc Đao Pháp | R | Chủ động | CS0 Lv50+2/cấp, 2đ | 40+8 | 3s | 1200%→4440% | LinearProjectile | TLTG_nhienmocdp3.mdl, TLTG_BuddhistRoar.mdl | jass/description+jass |
| 8 | `thieu_lam_08` | Phong Ma Côn Pháp | W | Chủ động | CS0 Lv60+2/cấp, 3đ | 18+3 | 0s | 600%→2400% | ConeSlash | TLTG_datmavk1.mdl, TLTG_datmavk1.mdl | jass/description/description+jass |
| 9 | `thieu_lam_09` | La Hán Trận | - | Bị động | CS0 Lv70+2/cấp, 3đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 10 | `thieu_lam_10` | Vô Thường Côn Pháp | D | Chủ động | CS0 Lv80+2/cấp, 3đ | 40+8 | 5s | 1500%→5550% | Whirl360 | TLTG_phongmaconeffect.mdl, TLTG_phongmaconeffect.mdl | jass/description/description+jass |
| 11 | `thieu_lam_11` | Đạt Ma Võ Kinh | F | Chủ động | CS1 Lv40+4/cấp, 5đ | 48+8 | 5s | 800%→2960% | GroundSlam | TLTG_datmavk2.mdl, TLTG_datmavk2.mdl | jass/description+jass |
| 12 | `thieu_lam_12` | Đại Thừa Như Lai Tâm Pháp | - | Bị động | CS2 Lv40+4/cấp, 5đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 13 | `thieu_lam_13` | Dịch Cân Kinh ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450+50 | 180s | 1500%→5550% ×15 | TranPhaiUltimate | TLTG_tranphai.mdl, TLTG_tranphai4.mdl | jass/description |
| - | `thieu_lam_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Dương Gia (Kim)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `duong_gia_01` | Dương Gia Thương Tâm Pháp | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass |
| 2 | `duong_gia_02` | Dương Gia Thương Pháp Tổng Quyết | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 3 | `duong_gia_03` | Dương Gia Phá Phong Thương | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 15+3 | 0s | 250%→925% ×2 | GroundSlam | DGT_phaphongthuong.mdl, DGT_targeteffect.mdl | jass/description/description+jass |
| 4 | `duong_gia_04` | Dương Gia Bôn Lang Thương | W | Chủ động | CS0 Lv20+2/cấp, 2đ | 35+5 | 3s | 1000%→3700% | GroundSlam | DGT_bonlangthuong.mdl, DGT_slide.mdl | jass/description+jass |
| 5 | `duong_gia_05` | Dương Gia Ngự Mã Thuật | - | Bị động | CS0 Lv30+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 6 | `duong_gia_06` | Dương Gia Thiên Hoành Thương | E | Chủ động | CS0 Lv40+2/cấp, 2đ | 35+5 | 8s | 300%→1110% ×4 | MultiWaveAoE | DGT_effect4.mdl, DGT_effect12.mdl | jass/description/description+jass |
| 7 | `duong_gia_07` | Dương Gia Xảo Chiến Quyết | S | Chủ động | CS0 Lv50+2/cấp, 2đ | 50+10 | 20s | 30%→75% | GroundSlam | - | jass/default/description+jass |
| 8 | `duong_gia_08` | Dương Gia Chiến Định Quyết | T | Chủ động | CS0 Lv60+2/cấp, 3đ | 50+10 | 60s | - | AuraBuff | - | description/jass |
| 9 | `duong_gia_09` | Dương Gia Đảo Hải Thương | R | Chủ động | CS0 Lv70+2/cấp, 3đ | 40+8 | 10s | 1500%→5550% | DashTrail | DGT_slide.mdl, DGT_effect16.mdl | jass/description+jass/objectData |
| 10 | `duong_gia_10` | Dương Gia Anh Hùng Khí | G | Chủ động | CS0 Lv80+2/cấp, 3đ | 50+10 | 15s | - | AuraBuff | - | description/jass |
| 11 | `duong_gia_11` | Dương Gia Ngự Mã Thương | D | Chủ động | CS1 Lv40+4/cấp, 5đ | 40+8 | 15s | 1800%→6660% | Whirl360 | DGT_effect17.mdl, DGT_effect17.mdl | jass/description+jass |
| 12 | `duong_gia_12` | Bích Nguyệt Phi Tinh Thương | F | Chủ động | CS2 Lv40+4/cấp, 5đ | 48+8 | 20s | 400%→1480% ×6 | Whirl360 | DGT_caster.mdl, TLVT_target1.mdl | jass/description/description+jass |
| 13 | `duong_gia_13` | Liên Hoàn Toàn Long Thương ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450+50 | 90s | 500%→1850% | TranPhaiUltimate | DGT_caster.mdl, DGT_slide.mdl | jass/description |
| - | `duong_gia_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Nga My (Thủy)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `nga_my_01` | Ngọc Nữ Tâm Kinh | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 2 | `nga_my_02` | Ngọc Nữ Kiếm Pháp | Q | Chủ động | CS0 Lv5+1/cấp, 2đ | 30+10 | 0s | 500%→1850% ×2 | LinearProjectile | NMK_missile.mdl, NMK_missile.mdl | jass/description/description+jass |
| 3 | `nga_my_03` | Phổ Tế Chúng Sinh | W | Chủ động | CS0 Lv10+1/cấp, 2đ | 30+10 | 5s | 1000%→3700% | GroundSlam | NMK_buffcast11.mdl, ManaDrainTarget.mdl | jass/description+jass |
| 4 | `nga_my_04` | Nga My Phật Ý | - | Bị động | CS0 Lv20+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 5 | `nga_my_05` | Độ Nguyên Quyết | - | Bị động | CS0 Lv30+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m |
| 6 | `nga_my_06` | Phật Quang Phổ Chiếu | S | Chủ động | CS0 Lv40+2/cấp, 2đ | 60+20 | 3s | - | AuraBuff | - | default/jass |
| 7 | `nga_my_07` | Liên Hoa Tâm Kinh | E | Chủ động | CS0 Lv50+2/cấp, 2đ | 60+20 | 15s | - | AuraBuff | NMK_buffcast4.mdl, NMK_buff7.mdl | description+jass/description/jass |
| 8 | `nga_my_08` | Lưu Thủy Quyết | D | Chủ động | CS0 Lv60+2/cấp, 3đ | 60+20 | 10s | - | AuraBuff | NMK_buffcast2.mdl, NMK_buffcast8.mdl | description+jass/description/jass |
| 9 | `nga_my_09` | Thanh Âm Phạn Xướng | R | Chủ động | CS0 Lv70+2/cấp, 3đ | 60+20 | 6s | 400%→1480% ×5 | MultiWaveAoE | NMK_cast1.mdl, NMK_buffcast8.mdl | jass/description/description+jass |
| 10 | `nga_my_10` | Bất Diệt Tâm Pháp | F | Chủ động | CS0 Lv80+2/cấp, 3đ | 120+40 | 15s | - | AuraBuff | NMK_buffcast5.mdl, NMK_buff2.mdl | description+jass/description/jass |
| 11 | `nga_my_11` | Phật Âm Chiến Ý | T | Chủ động | CS1 Lv40+4/cấp, 5đ | 120+40 | 15s | 20%→38% | GroundSlam | NMK_buffcast10.mdl, NMK_buffcast10.mdl | jass/description+jass |
| 12 | `nga_my_12` | Đại Từ Đại Bi Chú | G | Chủ động | CS2 Lv40+4/cấp, 5đ | 300+100 | 30s | - | AuraBuff | NMK_buffcast10.mdl, NMK_buffcast9.mdl | description+jass/default/jass |
| 13 | `nga_my_13` | Vạn Tướng Thần Công ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 600+100 | 180s | 14%→50% ×7 | TranPhaiUltimate | NMK_VanTuongThanCong3.mdl, ResurrectTarget.mdl | jass/description |
| - | `nga_my_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Võ Đang (Thổ)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `vo_dang_01` | Võ Đang Kiếm Kinh | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/z8m |
| 2 | `vo_dang_02` | Võ Đang Kiếm Pháp | Q | Chủ động | CS0 Lv5+1/cấp, 2đ | 30+10 | 0s | 200%→740% ×3 | MultiWaveAoE | SpiritOfVengeanceMissile.mdl, VDK_vodangkp.mdl | jass/description/description+jass |
| 3 | `vo_dang_03` | Thái Thanh Kiếm Khí | W | Chủ động | CS0 Lv10+1/cấp, 2đ | 30+10 | 10s | 800%→2960% | GroundSlam | VDK_thaithanhkiem.mdl, VDK_thaithanhkiem.mdl | jass/description+jass |
| 4 | `vo_dang_04` | Tích Dương Kiếm Khí | E | Chủ động | CS0 Lv20+2/cấp, 2đ | 60+20 | 2s | 1500%→5550% | GroundSlam | VDK_tichduongkiem1.mdl, VDK_caster3.mdl | jass/description+jass |
| 5 | `vo_dang_05` | Bôn Lôi Kiếm Quyết | F | Chủ động | CS0 Lv30+2/cấp, 2đ | 60+20 | 20s | 600%→2400% | GroundSlam | BoltImpact.mdl, VDK_bonloikiem2.mdl | jass/description+jass |
| 6 | `vo_dang_06` | Vô Ngã Tâm Pháp | - | Bị động | CS0 Lv40+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/passive |
| 7 | `vo_dang_07` | Triền Mộng Kiếm Ý | T | Chủ động | CS0 Lv50+2/cấp, 2đ | 120+40 | 15s | 500%→1850% ×8 | MultiWaveAoE | VDK_lacsuongkiem2.mdl, VDK_lacsuongkiem2.mdl | jass/default/description/description+jass |
| 8 | `vo_dang_08` | Huyền Vũ Kiếm Trận | S | Chủ động | CS0 Lv60+2/cấp, 3đ | 120+40 | 45s | - | GroundSlam | VDK_chanvuthattiet.mdl, InvisibilityTarget.mdl | description+jass/không |
| 9 | `vo_dang_09` | Lạc Sương Kiếm Ý | G | Chủ động | CS0 Lv70+2/cấp, 3đ | 120+40 | 15s | 500%→1850% ×8 | MultiWaveAoE | VDK_huyenanhmtk.mdl, VDK_huyenanhmtk.mdl | jass/default/description/description+jass |
| 10 | `vo_dang_10` | Bát Quái Kiếm Khí | R | Chủ động | CS0 Lv80+2/cấp, 3đ | 150+50 | 3s | 800%→2960% ×3 | MultiWaveAoE | VDK_batquai7.mdl, VDK_batquai5.mdl | jass/description/description+jass |
| 11 | `vo_dang_11` | Thái Ất Tam Thanh Kiếm | D | Chủ động | CS1 Lv40+4/cấp, 5đ | 150+50 | 2s | 1000%→3700% | GroundSlam | VDK_thaiatcaster.mdl, VDK_tamthanhkiem.mdl | jass/description+jass |
| 12 | `vo_dang_12` | Chân Vũ Thất Tiệt | - | Bị động | CS2 Lv40+4/cấp, 5đ | 0+0 | 0s | - | - | - | jass |
| 13 | `vo_dang_13` | Vô Thượng Thái Cực Kiếm ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 600+100 | 90s | 800%→2960% | TranPhaiUltimate | VDK_chanvuthattiet.mdl, VDK_vothuongkiemcast.mdl | jass/default |
| - | `vo_dang_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Đường Môn (Mộc)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `duong_mon_01` | Đường Môn Ám Khí | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/z8m |
| 2 | `duong_mon_02` | Tâm Nhãn | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m |
| 3 | `duong_mon_03` | Độc Thích Cốt | R | Chủ động | CS0 Lv10+1/cấp, 2đ | 25+5 | 0.5s | NaN%→NaN% ×10 | Trap | - | description |
| 4 | `duong_mon_04` | Truy Tâm Tiễn | Q | Chủ động | CS0 Lv20+2/cấp, 2đ | 15+3 | 0s | 400%→1480% ×2 | GroundSlam | DMB_truytamtien2.mdl, DMB_truytamtien2.mdl | jass/description/description+jass |
| 5 | `duong_mon_05` | Câu Hồn Tĩnh | D | Chủ động | CS0 Lv30+2/cấp, 2đ | 25+5 | 0.5s | - | Trap | - | description |
| 6 | `duong_mon_06` | Tôi Độc Bí Thuật | - | Bị động | CS0 Lv40+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 7 | `duong_mon_07` | Xuyên Tâm Thích | F | Chủ động | CS0 Lv50+2/cấp, 2đ | 36+6 | 0.5s | NaN%→NaN% ×10 | Trap | - | description |
| 8 | `duong_mon_08` | Đoạt Phách Phiên | T | Chủ động | CS0 Lv60+2/cấp, 3đ | 36+6 | 0.5s | - | Trap | - | description |
| 9 | `duong_mon_09` | Bạo Vũ Lê Hoa Châm | W | Chủ động | CS0 Lv70+2/cấp, 3đ | 40+8 | 5s | 200%→740% ×8 | LinearProjectile | DMB_targeteffect3.mdl, DMB_baovu4.mdl | jass/description/description+jass |
| 10 | `duong_mon_10` | Hàm Sa Xạ ảnh | - | Bị động | CS0 Lv80+2/cấp, 3đ | 0+0 | 0s | - | - | - | jass/z8m |
| 11 | `duong_mon_11` | Tỏa Mệnh Châm | G | Chủ động | CS1 Lv40+4/cấp, 5đ | 36+6 | 0.5s | NaN%→NaN% ×10 | Trap | - | description |
| 12 | `duong_mon_12` | Mãn Thiên Hoa Vũ | E | Chủ động | CS2 Lv40+4/cấp, 5đ | 50+10 | 5s | 400%→1480% | GroundSlam | DMB_manthienhoavu322.mdl, DMB_manthieneffect2.mdl | jass/description+jass |
| 13 | `duong_mon_13` | Hấp Tinh Trận ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450+50 | 120s | 1000%→3700% ×8 | TranPhaiUltimate | DMAK_hoasen.mdl, DMAK_haptinh2.mdl | jass/default/description |
| - | `duong_mon_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Cái Bang (Hỏa)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `cai_bang_01` | Thiên Hành Khí Công | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass |
| 2 | `cai_bang_02` | Cái Bang Côn Pháp | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 3 | `cai_bang_03` | Khu Xà Côn Pháp | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 15+3 | 0s | 240%→888% ×3 | MultiWaveAoE | CBB_targeteffect41.mdl, CBB_targeteffect41.mdl | jass/description/description+jass |
| 4 | `cai_bang_04` | Diệu Thủ Quyết | W | Chủ động | CS0 Lv20+2/cấp, 2đ | 36+6 | 30s | 9%→18% | GroundSlam | CBQ_effect4.mdl, CBQ_effect4.mdl | jass/default |
| 5 | `cai_bang_05` | Nê Thu Công | T | Chủ động | CS0 Lv30+2/cấp, 2đ | 50+10 | 30s | - | AuraBuff | - | description+jass/description/jass |
| 6 | `cai_bang_06` | Thiên Cân Hạp | - | Bị động | CS0 Lv40+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m |
| 7 | `cai_bang_07` | Thâu Long Chuyển Phụng | D | Chủ động | CS0 Lv50+2/cấp, 2đ | 50+10 | 120s | - | AuraBuff | CBB_thaulong.mdl, CBB_thaulong.mdl | default/jass |
| 8 | `cai_bang_08` | Khất Thiên Thảo Địa | F | Chủ động | CS0 Lv60+2/cấp, 3đ | 50+10 | 60s | - | AuraBuff | DrainTarget.mdl, DrainTarget.mdl | description/jass |
| 9 | `cai_bang_09` | Tiêu Dao Du | - | Bị động | CS0 Lv70+2/cấp, 3đ | 0+0 | 0s | - | - | - | jass/z8m |
| 10 | `cai_bang_10` | Bá Vương Tạ Giáp | E | Chủ động | CS0 Lv80+2/cấp, 3đ | 40+8 | 5s | 12%→30% | GroundSlam | CBB_effect3.mdl, CBB_effect3.mdl | jass/default/description+jass |
| 11 | `cai_bang_11` | Đả Cẩu Bổng Pháp | R | Chủ động | CS1 Lv40+4/cấp, 5đ | 40+8 | 7s | 800%→2960% ×4 | MultiWaveAoE | CBB_dacaubong.mdl, CBQ_tuydiepcv.mdl | jass/description/description+jass |
| 12 | `cai_bang_12` | Thâu Thiên Hoán Nhật | G | Chủ động | CS2 Lv40+4/cấp, 5đ | 50+10 | 240s | 72%→99% | GroundSlam | - | jass/default |
| 13 | `cai_bang_13` | Đả Cẩu Côn Trận ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450+50 | 90s | 1500%→5550% ×6 | TranPhaiUltimate | - | jass/default/description |
| - | `cai_bang_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Ngũ Độc (Mộc)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `ngu_doc_01` | Vạn Độc Tâm Pháp | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 2 | `ngu_doc_02` | Ngự Thi Thuật | T | Chủ động | CS0 Lv5+1/cấp, 2đ | 120+20 | 5s | - | Summon | - | description |
| 3 | `ngu_doc_03` | Ngũ Độc Đao Pháp | - | Bị động | CS0 Lv10+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 4 | `ngu_doc_04` | Dẫn Hồn Tà Chú | Q | Chủ động | CS0 Lv20+2/cấp, 2đ | 100+0 | 3s | - | GroundSlam | - | không |
| 5 | `ngu_doc_05` | Thi Độc Thuật | E | Chủ động | CS0 Lv30+2/cấp, 2đ | 60+10 | 4s | - | GroundSlam | - | description/không |
| 6 | `ngu_doc_06` | Tạp Thi Tà Khí | - | Bị động | CS0 Lv40+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/passive |
| 7 | `ngu_doc_07` | Vạn Độc Đoạt Mệnh Đao | W | Chủ động | CS0 Lv50+2/cấp, 2đ | 40+8 | 2s | 200%→740% ×5 | MultiWaveAoE | NDTH_vandocdao2.mdl, NDTH_vandocdao2.mdl | jass/description/description+jass |
| 8 | `ngu_doc_08` | Âm Tà Hấp Hồn Khí | R | Chủ động | CS0 Lv60+2/cấp, 3đ | 70+20 | 15s | - | GroundSlam | - | description/không |
| 9 | `ngu_doc_09` | Thôi Thi Tà Khí | D | Chủ động | CS0 Lv70+2/cấp, 3đ | 120+20 | 10s | 15%→33% | GroundSlam | - | jass/default/description+jass |
| 10 | `ngu_doc_10` | Tà Linh Đại Pháp | G | Chủ động | CS0 Lv80+2/cấp, 3đ | 120+20 | 15s | 300%→1110% ×2 | GroundSlam | - | jass/default/description |
| 11 | `ngu_doc_11` | Tà Độc Công | S | Chủ động | CS1 Lv40+4/cấp, 5đ | 120+20 | 15s | - | GroundSlam | - | description/không |
| 12 | `ngu_doc_12` | Thi Liệt Ma Công | F | Chủ động | CS2 Lv40+4/cấp, 5đ | 170+20 | 90s | 15%→42% | GroundSlam | - | jass/default/description+jass |
| 13 | `ngu_doc_13` | Vô Thiên Ma Công ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 600+100 | 120s | - | TranPhaiUltimate | NDTH_vothieneffect.mdx, NDTH_vothieneffect.mdx | description |
| - | `ngu_doc_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Côn Lôn (Thổ)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `con_lon_01` | Thái Ất Tâm Pháp | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/hồi |
| 2 | `con_lon_02` | Lôi Tế | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 3 | `con_lon_03` | Thiên Lôi Phù | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 30+10 | 0s | 300%→1110% ×2 | MultiWaveAoE | CLTS_tiaset4.mdl, CLTS_tiaset4.mdl | jass |
| 4 | `con_lon_04` | Phong Tế | - | Bị động | CS0 Lv20+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass |
| 5 | `con_lon_05` | Cuồng Lôi Phù | W | Chủ động | CS0 Lv30+2/cấp, 2đ | 60+20 | 5s | 600%→2220% ×9 | MultiWaveAoE | CLTS_vanloi.mdl, CLTS_tiaset4.mdl | jass/jass+description |
| 6 | `con_lon_06` | Ngự Phong Quyết | T | Chủ động | CS0 Lv40+2/cấp, 2đ | 60+20 | 20s | - | AuraBuff | - | jass/proc |
| 7 | `con_lon_07` | Oanh Lôi Phù | E | Chủ động | CS0 Lv50+2/cấp, 2đ | 120+40 | 5s | 600%→2220% | GroundSlam | CLTS_tiaset5.mdl, CLTS_vanloi.mdl | jass/proc |
| 8 | `con_lon_08` | Ngũ Lôi Chính Pháp Phù | R | Chủ động | CS0 Lv60+2/cấp, 3đ | 120+40 | 20s | 400%→1480% ×7 | MultiWaveAoE | CLTS_tiaset6.mdl, CLTS_setnova.mdl | jass/description |
| 9 | `con_lon_09` | Dương Sa Quyết | - | Bị động | CS0 Lv70+2/cấp, 3đ | 0+0 | 0s | - | - | - | jass/giảm |
| 10 | `con_lon_10` | Bạo Lôi Phù | D | Chủ động | CS0 Lv80+2/cấp, 3đ | 150+50 | 9s | 800%→2960% ×8 | MultiWaveAoE | CLTS_set1.mdl, CLTS_monsoonbolt.mdl | jass |
| 11 | `con_lon_11` | Vạn Lôi Toái Tinh Phù | F | Chủ động | CS1 Lv40+4/cấp, 5đ | 150+50 | 8s | 500%→1850% ×8 | LinearProjectile | CLTS_vanloitiaset.mdl, CLTS_effect3.mdl | jass/description |
| 12 | `con_lon_12` | Huyền Phong Triền Ý Quyết | G | Chủ động | CS2 Lv40+4/cấp, 5đ | 150+50 | 60s | - | AuraBuff | CLTS_effect1.mdl | description/giảm |
| 13 | `con_lon_13` | Vô Cực Phong Lôi Quyết ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 600+100 | 120s | 800%→2960% ×20 | TranPhaiUltimate | CLTS_vocucbuff.mdl, CLTS_vanloi.mdl, CLTS_effect3.mdl | jass/10s/description |
| - | `con_lon_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Thuý Yên (Thủy)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `thuy_yen_01` | Phong Vũ Tâm Pháp | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 2 | `thuy_yen_02` | Khởi Vũ | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass/passive |
| 3 | `thuy_yen_03` | Linh Miêu Vận | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 30+10 | 1s | 500%→1850% ×5 | Whirl360 | TYVT_effect11.mdl, TYVT_effect11.mdl | jass/description/description+jass |
| 4 | `thuy_yen_04` | Vũ Vân Tâm Pháp | - | Bị động | CS0 Lv20+2/cấp, 2đ | 0+0 | 0s | - | - | - | jass/z8m |
| 5 | `thuy_yen_05` | Mị Hoa | W | Chủ động | CS0 Lv30+2/cấp, 2đ | 30+10 | 10s | 600%→2220% ×3 | Whirl360 | TYVT_effect1.mdl, TYVT_effect1.mdl | jass/description/description+jass |
| 6 | `thuy_yen_06` | Đoạn Vân Quyết | S | Chủ động | CS0 Lv40+2/cấp, 2đ | 60+20 | 0s | - | GroundSlam | - | không |
| 7 | `thuy_yen_07` | Thu Nguyệt Phú | E | Chủ động | CS0 Lv50+2/cấp, 2đ | 60+20 | 3s | 500%→1850% ×6 | Whirl360 | TYVT_effect14_2.mdl, TYVT_effect14_2.mdl | jass/description/description+jass |
| 8 | `thuy_yen_08` | Điệp Oán | R | Chủ động | CS0 Lv60+2/cấp, 3đ | 60+20 | 15s | 700%→2590% ×5 | Whirl360 | TYVT_effect5.mdl, TYVT_effect5.mdl | jass/description/description+jass |
| 9 | `thuy_yen_09` | Thiên Lại Tâm Kinh | - | Bị động | CS0 Lv70+2/cấp, 3đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 10 | `thuy_yen_10` | Mộng Xà | D | Chủ động | CS0 Lv80+2/cấp, 3đ | 120+40 | 8s | 1100%→4070% ×5 | Whirl360 | TYVT_effect18.mdl, TYVT_effect18.mdl | jass/description/description+jass |
| 11 | `thuy_yen_11` | Thiên Hỏa Diễm Hương | T | Chủ động | CS1 Lv40+4/cấp, 5đ | 120+40 | 30s | 11%→20% | GroundSlam | TYVT_thienhoa5.mdl, TYVT_effect19.mdl | jass/description+jass |
| 12 | `thuy_yen_12` | Đạp Vân Xảo Bộ | F | Chủ động | CS2 Lv40+4/cấp, 5đ | 300+100 | 15s | - | AuraBuff | - | default/jass |
| 13 | `thuy_yen_13` | Loan Phụng Cửu Thiên ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 600+100 | 120s | 1000%→3700% | TranPhaiUltimate | TYVT_tranphai.mdl, TYLN_LoanPhuongCuuThien.mdl | jass |
| - | `thuy_yen_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |

## Minh Giáo (Hỏa)

| Ô | Id | Tên | Phím | Loại | Yêu cầu học | Mana (Lv1+/cấp) | CD | Sát thương (Lv1→10) | Archetype | Model | Nguồn |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | `minh_giao_01` | Thánh Hỏa Kim Lư Công | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0+0 | 0s | - | - | - | jass |
| 2 | `minh_giao_02` | Thánh Hỏa Đao Pháp | - | Bị động | CS0 Lv5+1/cấp, 2đ | 0+0 | 0s | - | - | - | jass/passive |
| 3 | `minh_giao_03` | Liệt Diệm Trảm | Q | Chủ động | CS0 Lv10+1/cấp, 2đ | 15+3 | 0s | 350%→1295% | GroundSlam | MGD_lietdiemtram.mdl, MGD_lietdiemtram.mdl | jass/description+jass |
| 4 | `minh_giao_04` | Kim Lô Hộ Thể | S | Chủ động | CS0 Lv20+2/cấp, 2đ | 35+5 | 20s | - | AuraBuff | - | description+jass/default/jass |
| 5 | `minh_giao_05` | Thiên Kiếp Phần | T | Chủ động | CS0 Lv30+2/cấp, 2đ | 50+10 | 5s | 600%→2220% ×5 | MultiWaveAoE | LargeBuildingFire1.mdl, LargeBuildingFire1.mdl | jass/default/description/description+jass |
| 6 | `minh_giao_06` | Ngưng Bích Hỏa | G | Chủ động | CS0 Lv40+2/cấp, 2đ | 50+10 | 45s | - | AuraBuff | - | description+jass/default/jass |
| 7 | `minh_giao_07` | Chích Phong Tuyền | R | Chủ động | CS0 Lv50+2/cấp, 2đ | 60+20 | 10s | 900%→3330% ×5 | MultiWaveAoE | MGD_chichphongtuyen2.mdl, MGD_chichphongtuyen2.mdl | jass/description/description+jass |
| 8 | `minh_giao_08` | Bá Hoàng Đoạn | W | Chủ động | CS0 Lv60+2/cấp, 3đ | 50+10 | 3s | 1200%→4440% | LinearProjectile | MGD_bahoangdoan.mdl, MGD_bahoangfire.mdl | jass/description+jass |
| 9 | `minh_giao_09` | Cuồng Diễm Bôn | E | Chủ động | CS0 Lv70+2/cấp, 3đ | 50+10 | 10s | 1000%→3700% | GroundSlam | LargeBuildingFire1.mdl, MGD_effect2.mdl | jass/description+jass |
| 10 | `minh_giao_10` | Bạo Sát Kình | D | Chủ động | CS0 Lv80+2/cấp, 3đ | 52+12 | 6s | 3000%→11100% | GroundSlam | MGD_baosatkinh.mdl, MGD_baosatkinh.mdl | jass/description+jass |
| 11 | `minh_giao_11` | Dương Viêm Bạo | F | Chủ động | CS1 Lv40+4/cấp, 5đ | 52+12 | 20s | 4000%→14800% | GroundSlam | MGD_duongviembao.mdl, MGD_duongviemeffect.mdl | jass/description+jass |
| 12 | `minh_giao_12` | Khí Hóa Du Long | - | Bị động | CS2 Lv40+4/cấp, 5đ | 0+0 | 0s | - | - | - | jass/z8m/passive |
| 13 | `minh_giao_13` | Càn Khôn Đại Na Di ★Trấn Phái | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450+50 | 180s | - | TranPhaiUltimate | - | description/jass |
| - | `minh_giao_c` | Khinh Công | C | Chủ động | - | 0+0 | 3s | - | DashTrail | - | description |
