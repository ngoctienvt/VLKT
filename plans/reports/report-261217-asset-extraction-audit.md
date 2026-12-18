# Rà soát bộ trích xuất asset (17/12/2026)

## Kết quả
Bộ trích xuất đã được sửa tận gốc và toàn bộ asset liên quan đã được trích lại. Có kiểm thử tự động chặn lỗi tái diễn.

## Lỗi tìm thấy và cách sửa
1. **Sidecar ghi sai dạng.** Một số mảng của parser bị JSON hoá thành object khoá số, nên game không đọc được cả file (ví dụ `CLTS_vanloitiaset`). Đã thêm `sidecarJson()` trong `tools/extract/src/parsers/mdx2glb.mjs` và cho mọi script trích dùng nó.
2. **Buffer nhỏ bị giải mã lệch (lỗi gốc lớn nhất).** File nhỏ hơn khoảng 4 KB do Node cấp nằm chung vùng nhớ. Thư viện giải mã BLP/MDX lại đọc từ đầu vùng nhớ đó nên báo `WrongMagicNumber` hoặc JPEG hỏng, rồi texture bị bỏ qua mà không báo gì. Đã thêm `ownBytes()` trong `parsers/blp.mjs`, dùng cho BLP, TGA và MDX.
3. **Mip 0 hỏng.** Hai texture JPEG của map (`wj_1.10mu qiao5`, `wj_2.27tai zi4`) có ảnh 512 px hỏng dữ liệu. Nay lấy mip đọc được đầu tiên (256 px) thay vì bỏ trống.
4. **Thiếu model hiệu ứng.** Trước đây chỉ trích model có tiền tố phái, nên 149 model mà JASS gọi tới bị thiếu (hiệu ứng boss, EFF_*, DMB_*, model WC3 chung). Nay `extract-skill-models.mjs` lấy mọi chuỗi model trong JASS, trừ model nhân vật. Kết quả là 432 model; còn thiếu duy nhất `NMD_duongquantamdiep7.mdx`, vì file này không có trong kho gốc.
5. **Thiếu icon kỹ năng.** 5 icon bị mất cùng nguyên nhân với lỗi 2, trong đó có 2 icon game đang dùng (`BTNSpell_DMAK13`, `BTNSpell_NMK4`). Đã khôi phục bằng `recover-missing-skill-icons.mjs`.

## Đã trích lại
- 432 model hiệu ứng trong `data/raw/vfx`: không có file lỗi, mọi texture được tham chiếu đều có.
- 930 model nhân vật/quái/công trình/vật phẩm trong `data/raw/models`, bằng `reconvert-models.mjs`. Trong đó 77 model trước bị mất 89 texture, nay đã có. Bản cũ được sao lưu ở `data/_backup-models-261217` (796 MB, có thể xoá).
- UI 435 ảnh: không lỗi. Đất: 14 ô đủ; ô Felwood không có trong kho gốc và game không dùng.

## Kiểm chứng
- `dotnet test`: 357/357. Bài mới `Core.Tests/VfxDataTests.cs` kiểm 4 điều: (a) mọi sidecar được bộ nạp của game đọc được; (b) mọi texture tham chiếu đều tồn tại; (c) mọi model trong JASS đều đã trích, hoặc có ghi trong báo cáo là thiếu trong kho; (d) mọi model mà skills.json dùng đều tồn tại.
- Không còn texture nào giải mã lỗi trên toàn bộ 1624 texture của 930 model.
- `castall-smoke sects=all`: 102/104, `modelsMissing=0`. `ngu_doc_04` đạt khi chạy lại (lỗi ngẫu nhiên). `thieu_lam_07` Nhiên Mộc Đao Pháp trượt ổn định (hits=0). Lỗi này thuộc logic chiến đấu, không do asset: Core vừa bị một phiên khác sửa lúc 20:24–20:27.

## Câu hỏi còn mở
- Có cần điều tra `thieu_lam_07` ở phiên đang sửa Core không?
