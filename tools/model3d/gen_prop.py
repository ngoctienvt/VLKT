"""VLKT: tao model 3D vat the tinh (prop/cong trinh) theo quy trinh Tong Mon, chay local.
python gen_prop.py KEY "mo ta tieng Anh" [--seeds 11 23] [--pick SEED] [--faces 200000]
B1: anh concept chinh dien (Qwen-Image 2512 qua ComfyUI). B2: Pixal3D 4 goc (vat doi xung 4 mat: dung 1 anh cho ca 4 goc).
Ket qua: VLKT/art-source/model3d/KEY/ (s<seed>.png, textured.glb, status.txt)."""
import argparse, subprocess, sys, traceback
from pathlib import Path
A2D = Path(r"C:\Users\Admin\workspace\animation2d"); sys.path.insert(0, str(A2D))
from anim2d.comfy import ComfyClient
from anim2d.workflows import image_graph
OUT = Path(__file__).resolve().parents[2] / "art-source" / "model3d"
LOOK = ("semi-realistic stylized 3D game building asset for a top-down wuxia ARPG, ancient Chinese temple architecture, "
        "weathered grey stone and dark aged wood, mossy dark grey-green glazed roof tiles with upturned eaves, warm muted palette, rich hand-painted detail")
VIEW = ("single building centered, the whole building visible from base to spire tip with margin, straight front elevation view at eye level, "
        "orthographic, perfectly symmetric, plain light grey background, flat even soft lighting, no cast shadow, no ground, no people, no text")
NEG = ("perspective distortion, three-quarter view, top view, tilted, cropped, multiple buildings, trees, scenery, sky, ground, people, text, logo, "
       "watermark, glow, fire, smoke, lanterns light bloom, blurry, cartoon, chibi, neon colors")

ap = argparse.ArgumentParser(); ap.add_argument("key"); ap.add_argument("desc"); ap.add_argument("--seeds", type=int, nargs="*", default=[11, 23])
ap.add_argument("--pick", type=int); ap.add_argument("--faces", type=int, default=200000); a = ap.parse_args()
d = OUT / a.key; d.mkdir(parents=True, exist_ok=True); st = d / "status.txt"
def log(*x):
    s = " ".join(str(i) for i in x); print(s, flush=True)
    with st.open("a", encoding="utf-8") as f: f.write(s + "\n")
try:
    api = ComfyClient("http://127.0.0.1:8188")
    for sd in a.seeds:
        dst = d / f"s{sd}.png"
        if dst.exists(): continue
        spec = {"id": f"vlkt_{a.key}_{sd}", "image": {"prompt": f"{a.desc}, {LOOK}, {VIEW}", "negative": NEG, "width": 1024, "height": 1328, "steps": 30}}
        r = api.execute(image_graph("qwen", spec, sd), d / "raw" / str(sd))
        src = next(d / "raw" / str(sd) / Path(x["local"]).name for x in r["outputs"] if x["kind"] == "images")
        dst.write_bytes(src.read_bytes()); log("IMG", sd)
    pick = a.pick or a.seeds[0]; img = str(d / f"s{pick}.png")
    try: api.request("POST", "/free", json={"unload_models": True, "free_memory": True})
    except Exception: pass
    log("PIXAL3D start, anh", pick)
    p = subprocess.run([sys.executable, "-X", "utf8", "-u", str(A2D / "tools" / "studio" / "pixal3d_gen.py"), str(d), "--views", img, img, img, img,
                        "--seed", "101", "--faces", str(a.faces), "--tex", "2048"], capture_output=True, text=True, encoding="utf-8", errors="replace")
    log(p.stdout[-1500:]); log(p.stderr[-1500:])
    log("DONE" if (d / "textured.glb").exists() else "FAIL")
except Exception:
    log(traceback.format_exc()); log("FAIL")
