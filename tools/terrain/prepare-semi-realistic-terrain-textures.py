"""Chuẩn bị texture terrain semi-realistic cho shader `terrain_semi.gdshader`.

Đầu vào : terrain/semi-realistic/*.webp (ảnh AI, lặp liền, có dấu sao watermark ở góc phải dưới).
         Ảnh đặt tên theo mã tile WC3 (vd `cBc2.webp`, `Zsan-v16.webp`) hoặc theo tên file gốc (tiền tố uuid).
Đầu ra  : data/raw/textures/semi/
    <name>_albedo.png  RGB = màu đã cân sáng, A = độ cao (dùng để trộn theo độ cao giữa các vật liệu)
    <name>_nrm.png     RGB = normal (quy ước bên dưới), A = roughness
    layers.json        thứ tự layer trong Texture2DArray; game đọc file này, ánh xạ tile → layer theo tên

Quy ước normal: R theo chiều +u (cột ảnh tăng), G theo chiều +v (hàng ảnh tăng, tức đi xuống),
B hướng ra khỏi bề mặt. Shader tự dựng hệ trục theo toạ độ thế giới, không dùng NORMAL_MAP của Godot.

Chạy: python -I tools/terrain/prepare-semi-realistic-terrain-textures.py
"""
from __future__ import annotations

import json
import sys
from dataclasses import dataclass
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
SRC_DIR = ROOT / "terrain" / "semi-realistic"
OUT_DIR = ROOT / "data" / "raw" / "textures" / "semi"
OUT_SIZE = 1024
TARGET_LUMA = 105.0
LUMA_PULL = 0.25         # 0 = giữ nguyên độ sáng gốc, 1 = ép mọi ảnh về TARGET_LUMA. Thấp để giữ tương phản giữa các loại sàn

# Dấu sao watermark: tâm và bán kính tính theo tỉ lệ cạnh ảnh (đo trên ảnh 1024px: tâm ~ (905, 905), rộng ~50px).
WM_CENTER = (0.884, 0.884)
WM_RADIUS = 0.045


@dataclass(frozen=True)
class MaterialSpec:
    name: str            # tên layer; game ánh xạ tile WC3 → layer theo tên này (SemiRealisticTerrainMaterials.cs)
    source: str          # tên file nguồn không đuôi (vd "Zsan-v16") hoặc tiền tố uuid của ảnh gốc
    normal_strength: float
    base_roughness: float
    # Hệ số nhân màu RGB sau khi cân sáng, để khớp tông với bản WC3 (đo trên ảnh chụp trong game).
    tint: tuple[float, float, float] = (1.0, 1.0, 1.0)


# Thứ tự danh sách = chỉ số layer trong Texture2DArray, được ghi ra layers.json.
MATERIALS: list[MaterialSpec] = [
    # Mặt đất tự nhiên
    MaterialSpec("grass_green",       "25737837", 2.0, 0.92, (0.62, 0.9, 0.58)),  # Lgrd, Lgrs
    MaterialSpec("grass_dark",        "Adrg",     2.0, 0.94, (0.7, 0.9, 0.65)),
    MaterialSpec("grass_light",       "Zdrg",     2.0, 0.92, (0.7, 0.92, 0.65)),
    MaterialSpec("dirt_dry_grass",    "7a564506", 3.0, 0.93),  # cVc2, Fdrg
    MaterialSpec("dirt_brown",        "e718be28", 3.0, 0.90),  # Ldro
    MaterialSpec("dirt_path",         "8947b25a", 2.5, 0.88),  # Ldrt
    MaterialSpec("rocky_ground",      "cAc1",     4.0, 0.86, (0.9, 0.89, 0.83)),
    MaterialSpec("snow",              "12efc8c5", 2.0, 0.60, (0.9, 1.04, 1.05)),  # cIc1, Idki
    MaterialSpec("rock_cliff",        "7930a162", 6.0, 0.80),  # vách
    # Nền nhân tạo
    MaterialSpec("cobble_dark",       "Qstp",     5.0, 0.80),
    MaterialSpec("brick_small",       "cBc2",     5.0, 0.80, (0.84, 0.885, 0.89)),  # kéo về ô liu sẫm như WC3
    MaterialSpec("slate_blue",        "cIc2",     5.0, 0.72, (0.65, 0.78, 0.8)),
    MaterialSpec("brick_gray_large",  "Zsan-v0",  5.0, 0.80, (0.9, 0.9, 0.86)),
    MaterialSpec("cobble_color",      "Zsan-v3",  5.0, 0.78),
    MaterialSpec("terracotta",        "Zsan-v4",  4.0, 0.82, (0.84, 0.8, 0.72)),
    MaterialSpec("mosaic_green",      "Zsan-v5",  4.0, 0.78),
    MaterialSpec("marble_white",      "Zsan-v6",  2.0, 0.55),
    MaterialSpec("brick_red_mortar",  "Zsan-v10", 5.0, 0.82, (0.86, 0.89, 0.89)),
    MaterialSpec("wood_red",          "Zsan-v11", 3.0, 0.62, (0.97, 0.94, 0.8)),
    MaterialSpec("wood_gray",         "Zsan-v12", 3.0, 0.75),
    MaterialSpec("slab_beige",        "Zsan-v16", 4.0, 0.74),
    MaterialSpec("slab_bluegray",     "Zsan-v17", 4.0, 0.74, (0.88, 0.85, 0.79)),
]


def find_source(source: str) -> Path:
    exact = sorted(SRC_DIR.glob(f"{source}.*"))
    hits = exact or sorted(SRC_DIR.glob(f"{source}*"))
    if not hits:
        raise FileNotFoundError(f"Không tìm thấy ảnh nguồn '{source}' trong {SRC_DIR}")
    return hits[0]


def watermark_mask(h: int, w: int) -> np.ndarray:
    """Mặt nạ tròn mềm (0..1) phủ dấu sao watermark."""
    cy, cx = WM_CENTER[1] * h, WM_CENTER[0] * w
    r = WM_RADIUS * min(h, w)
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt((yy - cy) ** 2 + (xx - cx) ** 2)
    return np.clip((r * 1.35 - d) / (r * 0.35), 0.0, 1.0)


def remove_watermark_tileable(rgb: np.ndarray) -> np.ndarray:
    """Vá vùng watermark bằng một mảng lấy từ chỗ khác của chính ảnh (ảnh lặp liền nên dịch vòng không lộ mép)."""
    h, w, _ = rgb.shape
    soft = watermark_mask(h, w)
    mask = soft[..., None]
    donor = np.roll(rgb, shift=(-h // 3, -w // 3), axis=(0, 1))
    # Khớp màu trung bình ở vành ngay ngoài vùng vá để mảng vá không lệch tông.
    covered = soft > 0
    ring = ndimage.binary_dilation(covered, iterations=int(0.03 * w)) & ~covered
    shift = rgb[ring].mean(axis=0) - donor[ring].mean(axis=0)
    return rgb * (1 - mask) + np.clip(donor + shift, 0, 255) * mask


def balance_luma(rgb: np.ndarray) -> np.ndarray:
    luma = (rgb @ np.array([0.299, 0.587, 0.114])).mean()
    gain = (TARGET_LUMA / max(luma, 1.0)) ** LUMA_PULL
    return np.clip(rgb * gain, 0, 255)


def height_from_albedo(rgb: np.ndarray) -> np.ndarray:
    """Độ cao xấp xỉ: độ sáng làm mượt, chuẩn hoá về 0..1 (chỗ sáng = cao: đỉnh đá, ngọn cỏ)."""
    luma = rgb @ np.array([0.299, 0.587, 0.114]) / 255.0
    h = ndimage.gaussian_filter(luma, sigma=1.5, mode="wrap")
    lo, hi = np.percentile(h, [2, 98])
    return np.clip((h - lo) / max(hi - lo, 1e-4), 0.0, 1.0)


def normal_from_height(height: np.ndarray, strength: float) -> np.ndarray:
    du = ndimage.sobel(height, axis=1, mode="wrap") / 8.0
    dv = ndimage.sobel(height, axis=0, mode="wrap") / 8.0
    n = np.stack([-du * strength, -dv * strength, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return (n * 0.5 + 0.5) * 255.0


def roughness_from_height(height: np.ndarray, base: float) -> np.ndarray:
    # Chỗ lõm (khe, đất ẩm) nhám hơn một chút, chỗ nhô mịn hơn: biến thiên nhỏ quanh giá trị gốc.
    return np.clip(base + (0.5 - height) * 0.12, 0.0, 1.0) * 255.0


def save_rgba(path: Path, rgb: np.ndarray, alpha: np.ndarray) -> None:
    arr = np.dstack([rgb, alpha]).round().clip(0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(path, optimize=True)


def process_material(spec: MaterialSpec) -> None:
    src = find_source(spec.source)
    img = Image.open(src).convert("RGB")
    if img.size != (OUT_SIZE, OUT_SIZE):
        img = img.resize((OUT_SIZE, OUT_SIZE), Image.LANCZOS)
    rgb = np.asarray(img).astype(np.float64)
    rgb = remove_watermark_tileable(rgb)
    rgb = np.clip(balance_luma(rgb) * np.asarray(spec.tint), 0.0, 255.0)
    height = height_from_albedo(rgb)
    save_rgba(OUT_DIR / f"{spec.name}_albedo.png", rgb, height * 255.0)
    save_rgba(OUT_DIR / f"{spec.name}_nrm.png",
              normal_from_height(height, spec.normal_strength),
              roughness_from_height(height, spec.base_roughness))
    print(f"  {spec.name:15s} <- {src.name}")


BORDER_NAME = "border_zsan"
BORDER_SOURCE = "Zsan-border"
BORDER_SIZE = (1024, 256)   # dải ngang: hoa văn lặp theo chiều ngang, chiều dọc là bề rộng viền
# Bản tạm khi chưa có ảnh: cắt dải hồi văn trong nửa chuyển tiếp của tile WC3 Zsan (đúng 2 chu kỳ hoa văn 37 px).
WC3_BORDER_CROP = (4, 187, 78, 209)


def border_watermark_mask(h: int, w: int) -> np.ndarray:
    """Watermark của ảnh không vuông: cách góc phải dưới theo tỉ lệ cạnh ngắn."""
    s = min(h, w)
    cy, cx = h - (1 - WM_CENTER[1]) * s, w - (1 - WM_CENTER[0]) * s
    r = WM_RADIUS * s
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt((yy - cy) ** 2 + (xx - cx) ** 2)
    return np.clip((r * 1.35 - d) / (r * 0.35), 0.0, 1.0)


def process_border() -> None:
    """Dải viền hoa văn vẽ dọc mép vùng sàn Zsan (WC3 vẽ viền này ở hình chuyển tiếp của tile)."""
    hits = sorted(SRC_DIR.glob(f"{BORDER_SOURCE}.*"))
    if hits:
        img = Image.open(hits[0]).convert("RGB").resize(BORDER_SIZE, Image.LANCZOS)
        rgb = np.asarray(img).astype(np.float64)
        mask = border_watermark_mask(*rgb.shape[:2])[..., None]
        donor = np.roll(rgb, shift=-rgb.shape[1] // 3, axis=1)  # dải chỉ lặp theo chiều ngang
        rgb = rgb * (1 - mask) + donor * mask
        source = hits[0].name
    else:
        wc3 = ROOT / "data" / "raw" / "textures" / "tile_Zsan.png"
        img = Image.open(wc3).convert("RGB").crop(WC3_BORDER_CROP).resize(BORDER_SIZE, Image.BICUBIC)
        rgb = np.asarray(img).astype(np.float64)
        source = f"{wc3.name} (bản tạm từ WC3)"
    height = height_from_albedo(rgb)
    save_rgba(OUT_DIR / f"{BORDER_NAME}_albedo.png", rgb, height * 255.0)
    save_rgba(OUT_DIR / f"{BORDER_NAME}_nrm.png", normal_from_height(height, 4.0), roughness_from_height(height, 0.8))
    print(f"  {BORDER_NAME:15s} <- {source}")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")  # console Windows mặc định cp1252, không in được tiếng Việt
    sys.stderr.reconfigure(encoding="utf-8")
    if not SRC_DIR.is_dir():
        print(f"Thiếu thư mục nguồn: {SRC_DIR}", file=sys.stderr)
        return 1
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    print(f"Xuất vào {OUT_DIR}")
    for spec in MATERIALS:
        process_material(spec)
    process_border()
    remove_stale_layers()
    manifest = {"layers": [spec.name for spec in MATERIALS]}
    (OUT_DIR / "layers.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(f"  layers.json: {len(MATERIALS)} layer")
    return 0


def remove_stale_layers() -> None:
    """Xoá texture của layer không còn trong MATERIALS để thư mục đầu ra khớp đúng layers.json."""
    keep = {spec.name for spec in MATERIALS} | {BORDER_NAME}
    for path in OUT_DIR.glob("*_albedo.png"):
        name = path.name.removesuffix("_albedo.png")
        if name not in keep:
            path.unlink()
            (OUT_DIR / f"{name}_nrm.png").unlink(missing_ok=True)
            print(f"  xoá layer cũ: {name}")


if __name__ == "__main__":
    sys.exit(main())
