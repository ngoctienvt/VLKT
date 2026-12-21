# VFX thay thế (phòng thử VFX)

Thư mục này chứa VFX lấy từ file ngoài để thay model gốc của map. Game thật đọc `overrides.json` mỗi khi vào trận.

Cách dùng: chạy phòng thử `Godot --path game res://VfxLab.tscn`, chọn nhân vật, thi triển một chiêu,
bấm **Thay VFX chiêu (file ngoài)…**, chọn bước cần thay rồi **Chọn file…**. File được chép vào đây,
bấm **Lưu vào game** để ghi `overrides.json`.

- `steps`: khoá `<mã chiêu>#<bước>` (thêm `:centre`, `:end`) hoặc `<mã chiêu>#channel`, chỉ thay đúng bước đó.
- `models`: khoá là tên model gốc (không đuôi), thay ở mọi chiêu dùng model đó.
- `kind`: `glb` (chạy hoạt hoạ đầu tiên) hoặc `flipbook` (ảnh atlas `cols` × `rows`, `fps`, `frames`, `loop`,
  `size` mét, `billboard` camera | y | ground | none, `additive`, `tint`). `shader` (tuỳ chọn): file `.gdshader`
  của bộ xuất; atlas gán vào `sampler2D` đầu tiên, các uniform `h_frames/cols`, `v_frames/rows`, `fps`, `frame` được điền nếu có.
- Chung: `scale`, `offsetY` (mét), `life` (giây, 0 = theo hoạt hoạ hoặc một vòng flipbook).
