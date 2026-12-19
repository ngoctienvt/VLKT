"""Nâng texture của model WC3 (doodad, nhà, cây) cho chế độ semi-realistic.

Texture model không nằm ở file ngoài: mỗi GLB trong data/raw/models nhúng ảnh PNG (images[].bufferView), tên ảnh là
đường dẫn BLP gốc (vd `war3mapImported\\WJ_cdmshu6.blp`). Cùng một BLP có thể nhúng trong nhiều GLB nên gộp theo tên.

Với mỗi ảnh được doodad trên map dùng (bỏ ảnh chỉ dùng cho lớp cộng sáng/nhân màu, vì hiệu ứng không cần normal):
  - phóng to tối đa ×4 nhưng cạnh dài không quá MAX_SIDE (giới hạn bộ nhớ); RGB phóng bằng upscaler AI nếu có
    (hàm `ai_upscale`, hiện chưa có model local), không thì Lanczos kèm unsharp mask. Kênh alpha phóng riêng bằng
    bicubic, không làm nét, để mép lá cây cắt alpha không bị viền;
  - giảm bão hoà và kéo sắc một phần về phía texture terrain semi (đo trên chính dữ liệu, xem `measure_terrain_grade`);
  - sinh normal (quy ước OpenGL của StandardMaterial3D: xanh lá hướng lên ảnh) và roughness từ độ sáng.
Đầu ra (data/ đã gitignore): data/raw/textures/models-semi/
    <key>_albedo.dds   BC1 nếu ảnh không có alpha, BC3 nếu có; đủ chuỗi mipmap
    <key>_nrm.dds      BC1, nửa độ phân giải albedo: RG = normal xy (Godot tự dựng z), B = roughness
    manifest.json      key → kích thước gốc/mới; game chỉ dùng ảnh có trong manifest
`key` = tên ảnh viết thường, đổi dấu gạch chéo thành "__" và ký tự lạ thành "_" (C# dùng cùng quy tắc: ModelTextureUpgrades.cs).

Chạy: python -I tools/terrain/prepare-semi-realistic-model-textures.py [--dry-run] [--limit N]
"""
from __future__ import annotations

import argparse
import io
import json
import re
import struct
import sys
import time
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / "data" / "raw"
MODELS_DIR = RAW / "models"
OUT_DIR = RAW / "textures" / "models-semi"
TERRAIN_SEMI_DIR = RAW / "textures" / "semi"

MAX_SCALE = 4
MAX_SIDE = 512                # cạnh dài tối đa: ở tầm camera WC3 mức 1024 gần như không thấy khác mà tốn gấp 4 bộ nhớ
MIN_SIDE = 16                # ảnh nhỏ hơn (đốm, gradient) không đáng nâng
NORMAL_STRENGTH = 1.6        # thấp: texture WC3 đã vẽ sẵn sáng tối, normal mạnh sẽ thành hai lần bóng
BASE_ROUGHNESS = 0.82        # khớp roughnessFactor 0.85 mà mdx2glb ghi vào GLB
GRADE_PULL = 0.3             # 0 = giữ màu WC3, 1 = ép hẳn về thống kê màu của terrain semi
ADDITIVE_FILTER_MODES = {3, 4, 5}   # WC3: 3 Additive, 4 AddAlpha, 5 Modulate


@dataclass
class ImageUse:
    png: bytes
    glbs: set[str] = field(default_factory=set)
    non_additive_uses: int = 0


def image_key(name: str) -> str:
    key = name.strip().lower().replace("\\", "/").replace("/", "__")
    return re.sub(r"[^a-z0-9._-]", "_", key)


def read_glb(path: Path) -> tuple[dict, bytes]:
    data = path.read_bytes()
    json_len = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + json_len])
    bin_start = 20 + json_len + 8
    return gltf, data[bin_start:]


def sidecar_filter_modes(glb: Path) -> list[int] | None:
    """filterMode thấp nhất (trong các lớp có texture) của từng vật liệu MDX, cùng thứ tự vật liệu glTF."""
    sidecar = glb.with_suffix(".vfx.json")
    if not sidecar.exists():
        return None
    mats = json.loads(sidecar.read_text(encoding="utf-8")).get("materials", [])
    modes = []
    for m in mats:
        layers = m.get("layers") or []
        textured = [l.get("filterMode", 0) for l in layers if l.get("texture")]
        modes.append(min(textured) if textured else (layers[0].get("filterMode", 0) if layers else 0))
    return modes


def doodad_glbs() -> list[Path]:
    types = json.loads((RAW / "doodad-types.json").read_text(encoding="utf-8"))
    placed = json.loads((RAW / "doodads.json").read_text(encoding="utf-8"))
    used_ids = {d["id"] for d in (placed["doodads"] if isinstance(placed, dict) else placed)}
    paths = set()
    for did in used_ids:
        rel = (types.get(did) or {}).get("file") or ""
        rel = rel.replace("\\", "/").lstrip("/")
        if rel.lower().endswith((".mdx", ".mdl")):
            rel = rel[:-4]
        p = MODELS_DIR / f"{rel}.glb"
        if rel and p.exists():
            paths.add(p)
    return sorted(paths)


def collect_images(glbs: list[Path]) -> dict[str, ImageUse]:
    images: dict[str, ImageUse] = {}
    for glb in glbs:
        gltf, binary = read_glb(glb)
        modes = sidecar_filter_modes(glb)
        imgs = gltf.get("images", [])
        texs = gltf.get("textures", [])
        for i, img in enumerate(imgs):
            name = img.get("name")
            if not name or "bufferView" not in img:
                continue
            key = image_key(name)
            if key not in images:
                bv = gltf["bufferViews"][img["bufferView"]]
                off = bv.get("byteOffset", 0)
                images[key] = ImageUse(png=binary[off:off + bv["byteLength"]])
            images[key].glbs.add(glb.name)
        for mi, mat in enumerate(gltf.get("materials", [])):
            tex = (mat.get("pbrMetallicRoughness") or {}).get("baseColorTexture")
            if tex is None:
                continue
            src = texs[tex["index"]].get("source")
            name = imgs[src].get("name") if src is not None and src < len(imgs) else None
            if not name:
                continue
            additive = modes is not None and mi < len(modes) and modes[mi] in ADDITIVE_FILTER_MODES
            if not additive:
                images[image_key(name)].non_additive_uses += 1
    return images


def color_stats(rgb: np.ndarray) -> tuple[np.ndarray, float]:
    """Sắc trung bình (màu chia độ sáng) và độ bão hoà trung bình của ảnh RGB 0..1."""
    luma = rgb @ np.array([0.2126, 0.7152, 0.0722])
    mx, mn = rgb.max(axis=-1), rgb.min(axis=-1)
    sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0.0)
    return rgb.reshape(-1, 3).mean(axis=0) / max(float(luma.mean()), 1e-4), float(sat.mean())


def measure_terrain_grade() -> tuple[np.ndarray, float]:
    """So thống kê màu terrain semi với tile WC3 gốc → hệ số sắc theo kênh và hệ số bão hoà cho model."""
    def mean_stats(files: list[Path]) -> tuple[np.ndarray, float]:
        stats = [color_stats(np.asarray(Image.open(f).convert("RGB"), dtype=np.float64) / 255.0) for f in files]
        return np.mean([s[0] for s in stats], axis=0), float(np.mean([s[1] for s in stats]))

    semi_files = sorted(TERRAIN_SEMI_DIR.glob("*_albedo.png"))
    wc3_files = sorted((RAW / "textures").glob("tile_*.png"))
    if not semi_files or not wc3_files:
        return np.ones(3), 1.0
    semi_chroma, semi_sat = mean_stats(semi_files)
    wc3_chroma, wc3_sat = mean_stats(wc3_files)
    tint = (semi_chroma / wc3_chroma) ** GRADE_PULL
    tint /= tint @ np.array([0.2126, 0.7152, 0.0722])          # chỉ đổi sắc, giữ độ sáng
    return tint, (semi_sat / wc3_sat) ** GRADE_PULL


def apply_grade(rgb: np.ndarray, tint: np.ndarray, sat_scale: float) -> np.ndarray:
    luma = (rgb @ np.array([0.2126, 0.7152, 0.0722]))[..., None]
    rgb = luma + (rgb - luma) * sat_scale
    return np.clip(rgb * tint, 0.0, 1.0)


def ai_upscale(rgb: Image.Image, scale: int) -> Image.Image | None:
    """Chỗ cắm upscaler AI chạy local (vd Real-ESRGAN qua onnxruntime). Chưa có model trên máy nên trả None."""
    return None


def upscale_rgb(rgb: Image.Image, size: tuple[int, int], scale: int) -> Image.Image:
    up = ai_upscale(rgb, scale) if scale > 1 else None
    if up is not None:
        return up.resize(size, Image.LANCZOS) if up.size != size else up
    up = rgb.resize(size, Image.LANCZOS)
    if scale > 1:
        up = up.filter(ImageFilter.UnsharpMask(radius=1.2 * scale / 2, percent=70, threshold=2))
    return up


def normal_and_roughness(rgb: np.ndarray, scale: int) -> tuple[np.ndarray, np.ndarray]:
    luma = rgb @ np.array([0.299, 0.587, 0.114])
    height = ndimage.gaussian_filter(luma, sigma=0.6 * scale, mode="nearest")
    lo, hi = np.percentile(height, [2, 98])
    height = np.clip((height - lo) / max(hi - lo, 1e-4), 0.0, 1.0)
    du = ndimage.sobel(height, axis=1, mode="nearest") / 8.0 * (height.shape[1] / 256.0)
    dv = ndimage.sobel(height, axis=0, mode="nearest") / 8.0 * (height.shape[0] / 256.0)
    # OpenGL: x theo cột ảnh tăng, y hướng lên ảnh (ngược chiều hàng tăng) nên dấu của dv đảo so với terrain.
    n = np.stack([-du * NORMAL_STRENGTH, dv * NORMAL_STRENGTH, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    rough = np.clip(BASE_ROUGHNESS + (0.5 - height) * 0.14, 0.0, 1.0)
    return n * 0.5 + 0.5, rough


def dds_with_mips(img: Image.Image, pixel_format: str) -> bytes:
    """DDS nén BC1/BC3 kèm đủ chuỗi mipmap (Pillow chỉ ghi một mức nên ghép từng mức rồi sửa header)."""
    levels = []
    w, h = img.size
    level = img
    header = None
    while True:
        buf = io.BytesIO()
        level.save(buf, "DDS", pixel_format=pixel_format)
        data = buf.getvalue()
        if header is None:
            header = bytearray(data[:128])
        levels.append(data[128:])
        if w == 1 and h == 1:
            break
        w, h = max(1, w // 2), max(1, h // 2)
        level = img.resize((w, h), Image.BOX)
    fix_dds_header(header, img.size, pixel_format, len(levels))
    return bytes(header) + b"".join(levels)


def fix_dds_header(header: bytearray, size: tuple[int, int], pixel_format: str, mip_count: int) -> None:
    """Sửa header DDS của Pillow: thêm số mipmap và ghi đúng dwPitchOrLinearSize = số byte của mức gốc
    (Pillow ghi pitch kiểu ảnh không nén, Godot từ chối vì cờ LINEARSIZE đi kèm giá trị sai)."""
    w, h = size
    block = 8 if pixel_format == "DXT1" else 16
    flags = struct.unpack_from("<I", header, 8)[0]
    flags = (flags & ~0x8) | 0x80000 | 0x20000                    # bỏ PITCH, đặt LINEARSIZE và MIPMAPCOUNT
    struct.pack_into("<I", header, 8, flags)
    struct.pack_into("<I", header, 20, max(1, (w + 3) // 4) * max(1, (h + 3) // 4) * block)
    struct.pack_into("<I", header, 28, mip_count)
    struct.pack_into("<I", header, 108, struct.unpack_from("<I", header, 108)[0] | 0x400008)  # COMPLEX | MIPMAP


def round4(v: int) -> int:
    """BC1/BC3 nén theo khối 4×4: cạnh không chia hết cho 4 thì Godot không nạp được."""
    return max(4, (v + 3) // 4 * 4)


def target_size(w: int, h: int) -> tuple[tuple[int, int], int]:
    scale = MAX_SCALE
    while scale > 1 and max(w, h) * scale > MAX_SIDE:
        scale //= 2
    return (round4(w * scale), round4(h * scale)), scale


def bleed_opaque_colors(rgba: np.ndarray) -> np.ndarray:
    """Tô pixel trong suốt bằng màu pixel đục gần nhất. Texture WC3 hay để nền tím/đen dưới vùng alpha = 0;
    khi phóng to, Lanczos và alpha nội suy làm màu nền đó loang thành viền tím quanh lá cây."""
    opaque = rgba[..., 3] >= 128
    if opaque.all() or not opaque.any():
        return rgba[..., :3]
    _, (iy, ix) = ndimage.distance_transform_edt(~opaque, return_indices=True)
    return rgba[iy, ix, :3]


def process_image(key: str, png: bytes, tint: np.ndarray, sat_scale: float) -> dict:
    src = Image.open(io.BytesIO(png)).convert("RGBA")
    (tw, th), scale = target_size(*src.size)
    alpha = src.getchannel("A")
    has_alpha = alpha.getextrema()[0] < 250
    rgb_src = Image.fromarray(bleed_opaque_colors(np.asarray(src)), "RGB") if has_alpha else src.convert("RGB")
    rgb_img = upscale_rgb(rgb_src, (tw, th), scale)
    rgb = apply_grade(np.asarray(rgb_img, dtype=np.float64) / 255.0, tint, sat_scale)
    a = np.asarray(alpha.resize((tw, th), Image.BICUBIC), dtype=np.float64) / 255.0

    albedo = Image.fromarray((np.dstack([rgb, a]) * 255.0).round().clip(0, 255).astype(np.uint8), "RGBA")
    (OUT_DIR / f"{key}_albedo.dds").write_bytes(dds_with_mips(albedo if has_alpha else albedo.convert("RGB"),
                                                              "DXT5" if has_alpha else "DXT1"))
    # Normal/roughness ở nửa độ phân giải, BC1: chi tiết bề mặt vẫn đủ ở khoảng cách camera WC3 mà chỉ tốn 1/8 albedo BC3.
    n, rough = normal_and_roughness(rgb, scale)
    nrm = np.dstack([n[..., 0], n[..., 1], rough])
    nrm_img = Image.fromarray((nrm * 255.0).round().clip(0, 255).astype(np.uint8), "RGB")
    nrm_img = nrm_img.resize((round4(tw // 2), round4(th // 2)), Image.BOX)
    (OUT_DIR / f"{key}_nrm.dds").write_bytes(dds_with_mips(nrm_img, "DXT1"))
    return {"src": list(src.size), "size": [tw, th], "alpha": bool(has_alpha)}


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser()
    parser.add_argument("--dry-run", action="store_true", help="chỉ thống kê số ảnh và dung lượng dự kiến")
    parser.add_argument("--limit", type=int, default=0, help="chỉ xử lý N ảnh đầu (thử nhanh)")
    args = parser.parse_args()

    glbs = doodad_glbs()
    images = collect_images(glbs)
    todo = {k: v for k, v in images.items() if v.non_additive_uses > 0}
    sizes = {}
    for k, v in todo.items():
        w, h = Image.open(io.BytesIO(v.png)).size
        if min(w, h) >= MIN_SIDE:
            sizes[k] = target_size(w, h)[0]
    todo = {k: todo[k] for k in sorted(sizes)}
    px = sum(w * h for w, h in sizes.values())
    # Albedo BC1 0.5 B/px hoặc BC3 1 B/px; normal BC1 ở 1/4 số px; mipmap thêm 1/3.
    print(f"{len(glbs)} GLB doodad, {len(images)} ảnh nhúng, {len(todo)} ảnh cần nâng "
          f"(bỏ {len(images) - len(todo)} ảnh chỉ dùng cộng sáng hoặc quá nhỏ)")
    print(f"Tổng {px / 1e6:.0f} Mpx → tối đa ~{px * (1.0 + 0.125) * 4 / 3 / 2**20:.0f} MB VRAM nếu nạp hết "
          f"(thực tế chỉ phần đang stream)")
    if args.dry_run:
        return 0

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    tint, sat_scale = measure_terrain_grade()
    print(f"Chỉnh màu theo terrain semi: sắc ×{np.round(tint, 3).tolist()}, bão hoà ×{sat_scale:.3f}")
    manifest_path = OUT_DIR / "manifest.json"
    keys = list(todo)[: args.limit] if args.limit else list(todo)
    manifest: dict[str, dict] = {}
    started = time.time()
    for i, key in enumerate(keys, 1):
        try:
            manifest[key] = process_image(key, todo[key].png, tint, sat_scale)
        except (OSError, ValueError) as ex:
            print(f"  bỏ {key}: {ex}", file=sys.stderr)
        if i % 50 == 0:
            print(f"  {i}/{len(keys)} ({time.time() - started:.0f}s)")
    manifest_path.write_text(json.dumps({"version": 1, "images": manifest}, indent=1), encoding="utf-8")
    remove_stale(manifest)
    print(f"Xong {len(manifest)} ảnh trong {time.time() - started:.0f}s → {OUT_DIR}")
    return 0


def remove_stale(manifest: dict[str, dict]) -> None:
    """Xoá file của ảnh không còn trong manifest để thư mục đầu ra khớp manifest."""
    for path in OUT_DIR.glob("*.dds"):
        key = path.name.removesuffix("_albedo.dds").removesuffix("_nrm.dds")
        if key not in manifest:
            path.unlink()


if __name__ == "__main__":
    sys.exit(main())
