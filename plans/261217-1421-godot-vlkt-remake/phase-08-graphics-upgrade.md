# Phase 8 — Nâng cấp đồ hoạ (làm dần từ M1, mục tiêu: tốt nhất có thể)

Không giới hạn theo máy yếu; mặc định chất lượng cao nhất. Ngân sách tham chiếu: ≥ 60 FPS trên RTX 3060 ở khu đông nhất với 4 người.

1. Renderer Forward+: directional light + bóng mềm nhiều tầng, **SDFGI** hoặc VoxelGI theo khu, SSAO + SSIL, SSR, glow/bloom cho VFX, **volumetric fog**, tone mapping ACES; chu kỳ ngày–đêm, thời tiết (mưa, tuyết) theo khu.
2. Vật liệu PBR: giữ texture gốc làm albedo, sinh normal/roughness/AO; **upscale texture bằng AI** (model + terrain + icon UI); alpha-to-coverage cho lá.
3. Địa hình: shader nhiều lớp có normal/parallax, decal; cỏ/hoa instanced dày, gió lay cây và cỏ.
4. Nước: phản chiếu, khúc xạ, sóng, bọt ven bờ, caustics.
5. VFX kỹ năng: dựng lại từ sidecar particle rồi làm đẹp hơn từng môn phái (GPU particles, trail, distortion, ánh sáng động).
6. Nhân vật: shader viền khi chọn, outline mục tiêu, bóng đổ đầy đủ, nội suy anim mượt.
7. Tuỳ chọn trong menu vẫn có để tắt bớt nếu ai đó cần, nhưng không thiết kế quanh máy yếu.
8. Dài hạn: thay dần model/texture Blizzard bằng asset tự làm.
