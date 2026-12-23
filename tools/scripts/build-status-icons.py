"""Vẽ bộ icon trạng thái (buff / khống chế) phong cách kiếm hiệp -> data/raw/icons/status/<motif>.png.

Cùng kiểu với icon chiêu của map: biểu tượng phát sáng trên nền một tông màu, viền bạc bo góc.
Tên file là tên BuffMotif viết thường (thêm "stealth"); BuffIcons.Generic tra theo tên này.
Chạy: python tools/scripts/build-status-icons.py   (cần Pillow, numpy)
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

S = 512          # khung vẽ; mọi toạ độ bên dưới theo thang 0..100
OUT_SIZE = 128
OUT = Path(__file__).resolve().parents[2] / "data" / "raw" / "icons" / "status"


class Shape:
    """Mặt nạ một lớp hình; toạ độ 0..100, gốc trên trái."""

    def __init__(self):
        self.im = Image.new("L", (S, S), 0)
        self.d = ImageDraw.Draw(self.im)

    def poly(self, pts, v=255):
        self.d.polygon([(x * S / 100, y * S / 100) for x, y in pts], fill=v)
        return self

    def disc(self, x, y, r, v=255, ry=None):
        ry = ry or r
        k = S / 100
        self.d.ellipse([(x - r) * k, (y - ry) * k, (x + r) * k, (y + ry) * k], fill=v)
        return self

    def ring(self, x, y, r, w, ry=None):
        ry = ry or r
        ring = Shape().disc(x, y, r, ry=ry).disc(x, y, r - w, 0, ry - w)
        self.im = ImageChops.lighter(self.im, ring.im)
        self.d = ImageDraw.Draw(self.im)
        return self

    def brush(self, pts, w0, w1=None, v=255, belly=False):
        """Nét bút lông: bề rộng đổi từ w0 đến w1; belly = phình giữa, nhọn hai đầu."""
        w1 = w0 if w1 is None else w1
        pts = spline(pts)
        n = len(pts) - 1
        for i, (x, y) in enumerate(pts):
            t = i / n
            w = w0 + (w1 - w0) * t
            if belly:
                w *= math.sin(math.pi * min(1, max(0, t))) ** 0.7
            self.disc(x, y, max(w / 2, 0.15), v)
        return self

    def cut(self, other):
        self.im = ImageChops.subtract(self.im, other.im)
        self.d = ImageDraw.Draw(self.im)
        return self

    def rotated(self, deg, cx=50, cy=50):
        out = Shape()
        out.im = self.im.rotate(-deg, Image.BICUBIC, center=(cx * S / 100, cy * S / 100))
        out.d = ImageDraw.Draw(out.im)
        return out

    def plus(self, other):
        self.im = ImageChops.lighter(self.im, other.im)
        self.d = ImageDraw.Draw(self.im)
        return self


def spline(pts, step=140):
    """Catmull-Rom qua các điểm."""
    p = [np.array(q, float) for q in pts]
    p = [2 * p[0] - p[1], *p, 2 * p[-1] - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for t in np.linspace(0, 1, step, endpoint=False):
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t**2 + (3 * b - a - 3 * c + d) * t**3))
    out.append(p[-2])
    return out


def spiral(cx, cy, r0, r1, turns, start=0.0, n=40):
    return [(cx + (r0 + (r1 - r0) * i / n) * math.cos(start + turns * 2 * math.pi * i / n),
             cy + (r0 + (r1 - r0) * i / n) * math.sin(start + turns * 2 * math.pi * i / n)) for i in range(n + 1)]


def star(cx, cy, r, n=4, inner=0.28, rot=0.0):
    return [(cx + (r if i % 2 == 0 else r * inner) * math.sin(rot + math.pi * i / n),
             cy - (r if i % 2 == 0 else r * inner) * math.cos(rot + math.pi * i / n)) for i in range(2 * n)]


def flame(cx, base, w, h, lean=0.0):
    """Ngọn lửa: thân bầu, năm lưỡi cong nhọn cao thấp khác nhau."""
    s = Shape().disc(cx, base - w * 0.32, w * 0.4, ry=w * 0.32)
    for dx, k, bend, fat in ((0.02, 1.0, 0.12, 0.5), (-0.24, 0.74, -0.13, 0.36), (0.27, 0.8, 0.12, 0.36), (-0.4, 0.5, -0.1, 0.24), (0.43, 0.46, 0.1, 0.24)):
        x = cx + dx * w
        s.brush([(cx + dx * w * 0.6, base - w * 0.3), (x + bend * w, base - h * k * 0.5), (x - bend * w * 0.5, base - h * k * 0.78), (x + bend * w * 0.6 + lean, base - h * k)], w * fat, 0.3)
    return s


def sword(length=74, broken=False):
    """Trường kiếm dựng đứng, mũi lên trên. Trả (lưỡi, chuôi)."""
    top = 50 - length / 2
    guard = 50 + length * 0.24
    blade = Shape().poly([(50, top), (54.5, top + 9), (54, guard), (46, guard), (45.5, top + 9)])
    if broken:
        blade.cut(Shape().poly([(38, 43), (47, 38), (50, 45), (62, 36), (62, 46), (52, 54), (47, 47), (38, 52)]))
    hilt = Shape().poly([(37, guard - 1), (63, guard - 1), (59, guard + 5), (41, guard + 5)])
    hilt.poly([(47.5, guard + 4), (52.5, guard + 4), (52.5, guard + 17), (47.5, guard + 17)]).disc(50, guard + 19, 4)
    return blade, hilt


def chain(p0, p1, links=7):
    s = Shape()
    ang = math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
    for i in range(links):
        t = (i + 0.5) / links
        x, y = p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t
        flat = Shape()
        if i % 2 == 0:
            flat.ring(50, 50, 11.5, 4, 7.4)
        else:
            flat.brush([(41, 50), (59, 50)], 6)
        r = flat.rotated(ang)
        s.im = ImageChops.lighter(s.im, ImageChops.offset(r.im, int((x - 50) * S / 100), int((y - 50) * S / 100)))
    s.d = ImageDraw.Draw(s.im)
    return s


# ---- Từng biểu tượng: trả danh sách lớp (mặt nạ, màu đậm, màu sáng) ----
GOLD, PALE = (214, 138, 30), (255, 244, 186)
STEEL, WHITE = (120, 160, 205), (250, 253, 255)


def power():
    b, h = sword(80)
    return [(flame(50, 92, 74, 80), (200, 30, 0), (255, 150, 30)), (flame(50, 88, 50, 54), (245, 120, 10), (255, 215, 80)), (b, STEEL, WHITE), (h, (150, 80, 10), PALE)]


def bell():
    s = Shape().poly([(35, 34), (65, 34), (70, 62), (77, 76), (23, 76), (30, 62)]).disc(50, 34, 15, ry=13)
    return s


def guard():
    s = bell()
    bands = Shape()
    for y, w in ((44, 17.5), (60, 21), (69, 25)):
        bands.poly([(50 - w, y), (50 + w, y), (50 + w, y + 2.4), (50 - w, y + 2.4)])
    bands.ring(50, 53, 5.5, 2.2)
    s.cut(bands)
    return [(Shape().ring(50, 52, 42, 2.4), (170, 95, 10), (255, 225, 120)), (Shape().ring(50, 17, 6.5, 3), GOLD, PALE), (s, GOLD, PALE)]


def swift():
    s = Shape()
    s.brush([(10, 40), (36, 34), (62, 38), (76, 30), (70, 18), (58, 22), (62, 30)], 3, 6)
    s.brush([(6, 56), (40, 50), (72, 56), (90, 48), (86, 36), (77, 40)], 3, 6.5)
    s.brush([(14, 70), (40, 65), (60, 70), (70, 80), (60, 88), (52, 81)], 3, 6)
    return [(s, (40, 160, 190), (235, 255, 255))]


def gourd():
    return Shape().disc(50, 65, 22, ry=20).disc(50, 38, 13.5, ry=13).poly([(43, 46), (57, 46), (60, 54), (40, 54)]).poly([(46.5, 19), (53.5, 19), (54, 29), (46, 29)])


def vital():
    band = Shape().brush([(36, 48), (50, 52), (64, 48)], 4.5).brush([(62, 49), (74, 56), (72, 70)], 3.2, 1.2).disc(50, 18, 5, ry=3.6)
    spark = Shape().poly(star(19, 34, 9)).poly(star(82, 28, 7)).poly(star(17, 74, 6))
    return [(gourd(), (30, 140, 50), (215, 255, 160)), (band, (190, 40, 25), (255, 170, 90)), (spark, (160, 235, 120), (255, 255, 240))]


def taiji(r=31):
    c = 50
    yang = Shape().disc(c, c, r)
    half = Shape().poly([(c, 0), (100, 0), (100, 100), (c, 100)])
    yang.cut(half)
    yang.disc(c, c - r / 2, r / 2)
    yang.disc(c, c + r / 2, r / 2, 0)
    yang.disc(c, c - r / 2, r / 7, 0).disc(c, c + r / 2, r / 7)
    return yang.rotated(-28)


def spirit():
    swirl = Shape()
    for a in (0, 2.09, 4.19):
        swirl.brush([(50 + rr * math.cos(a + k), 50 + rr * math.sin(a + k)) for rr, k in ((36, 0), (39, .6), (42, 1.2), (47, 1.8))], 5.5, 0.6)
    return [(Shape().disc(50, 50, 32), (8, 24, 80), (20, 60, 150)), (taiji(), (90, 170, 255), WHITE), (Shape().ring(50, 50, 34, 2.4), (70, 150, 250), WHITE), (swirl, (60, 140, 250), (220, 245, 255))]


def precision():
    layers = []
    for deg in (-45, 45):
        b, h = sword(88)
        layers += [(b.rotated(deg), STEEL, WHITE), (h.rotated(deg), (160, 95, 15), PALE)]
    return layers + [(Shape().poly(star(50, 50, 24, 4, 0.16)), (255, 190, 60), (255, 255, 240))]


def lotus(cy=66, k=1.0):
    back, front = Shape(), Shape()
    for a in (-74, -40, 40, 74):
        back.plus(Shape().brush([(50, cy + 4), (50, cy - 20 * k), (50, cy - 42 * k)], 21 * k, belly=True).rotated(a, 50, cy))
    for a in (-22, 22):
        front.plus(Shape().brush([(50, cy + 4), (50, cy - 22 * k), (50, cy - 46 * k)], 20 * k, belly=True).rotated(a, 50, cy))
    core = Shape().brush([(50, cy + 5), (50, cy - 22 * k), (50, cy - 50 * k)], 21 * k, belly=True)
    return back, front, core


def immune():
    b, f, c = lotus(70)
    return [(Shape().ring(50, 44, 37, 2.6), (220, 160, 50), PALE), (b, (200, 120, 30), (255, 225, 140)), (f, (225, 160, 60), (255, 245, 190)), (c, (245, 200, 110), (255, 255, 245)),
            (Shape().brush([(18, 80), (50, 86), (82, 80)], 5, belly=True), GOLD, PALE)]


def fortune():
    s = Shape().disc(50, 50, 36).cut(Shape().ring(50, 50, 31, 2.4)).cut(Shape().poly([(40, 40), (60, 40), (60, 60), (40, 60)]))
    marks = Shape()
    for a in (0, 90, 180, 270):
        m = Shape().brush([(44, 25), (56, 25)], 2.8).brush([(50, 21), (50, 35)], 2.8).brush([(44, 33), (56, 33)], 2.4)
        marks.plus(m.rotated(a))
    s.cut(marks)
    return [(s, (200, 120, 15), (255, 240, 150)), (Shape().poly(star(80, 22, 13)).poly(star(20, 80, 9)), (255, 210, 90), (255, 255, 245))]


def drop(x, y, r):
    return Shape().disc(x, y, r).poly([(x - r * 0.92, y - r * 0.4), (x, y - r * 2.4), (x + r * 0.92, y - r * 0.4)])


def toxin():
    b, h = sword(84)
    smoke = Shape().brush(spiral(50, 50, 40, 30, 0.45, 2.6), 9, belly=True).brush(spiral(50, 50, 40, 30, 0.45, 5.7), 9, belly=True)
    drips = drop(76, 48, 5).plus(drop(63, 66, 4)).plus(drop(85, 68, 3.4))
    return [(smoke, (90, 40, 150), (190, 120, 240)), (b.rotated(45), (40, 150, 40), (225, 255, 150)), (h.rotated(45), (90, 50, 130), (225, 180, 255)), (drips, (50, 170, 30), (220, 255, 120))]


def cloud(cx=50, cy=54, k=1.0):
    def q(pts): return [(cx + x * k, cy + y * k) for x, y in pts]
    s = Shape()
    s.brush(q([(-40, 18), (-10, 21), (30, 18), (42, 10), (36, 0), (27, 4), (30, 10)]), 5 * k, 5 * k)
    s.brush(q([(30, -3), (28, -20), (10, -26), (-3, -16), (1, -5), (11, -6), (10, -14)]), 6 * k, 4.4 * k)
    s.brush(q([(-6, -12), (-22, -14), (-31, -3), (-24, 7), (-14, 3), (-18, -4)]), 6 * k, 4.2 * k)
    s.brush(q([(-30, 4), (-41, 8), (-42, 16), (-36, 18)]), 5 * k)
    return s


def blessing():
    return [(cloud(50, 54), (210, 140, 40), (255, 252, 220)), (Shape().poly(star(20, 22, 9)).poly(star(80, 86, 6)), (255, 215, 120), WHITE)]


def stun():
    s = Shape().brush(spiral(50, 54, 2, 26, 2.3), 4, 8)
    stars = Shape()
    for x, y, r in ((20, 26, 13), (52, 16, 11), (82, 30, 13)):
        stars.poly(star(x, y, r, 5, 0.45))
    return [(s, (150, 90, 215), (250, 230, 255)), (stars, (240, 150, 20), (255, 250, 170))]


def root():
    return [(chain((8, 14), (92, 86)), (110, 90, 70), (245, 230, 200)), (chain((92, 14), (8, 86)), (130, 105, 75), (255, 242, 215)),
            (Shape().disc(50, 50, 13), (120, 70, 20), (255, 215, 130)), (Shape().disc(50, 47, 3.6).poly([(48.4, 48), (51.6, 48), (53, 57), (47, 57)]), (40, 20, 5), (60, 30, 8))]


def slow():
    s = Shape()
    for a in range(0, 360, 60):
        arm = Shape().poly([(50, 8), (53.4, 15), (52.2, 50), (47.8, 50), (46.6, 15)])
        for y, w in ((20, 10), (31, 8)):
            arm.brush([(50, y + w * 0.75), (50 - w, y)], 3.6, 1.4).brush([(50, y + w * 0.75), (50 + w, y)], 3.6, 1.4)
        s.plus(arm.rotated(a))
    return [(s, (70, 160, 240), WHITE), (Shape().poly(star(50, 50, 13, 6, 0.6)), (150, 215, 255), WHITE)]


def seal():
    """Đạo bùa phong huyệt: giấy vàng, chữ triện đỏ."""
    paper = Shape().poly([(33, 10), (67, 10), (67, 90), (59, 86), (50, 91), (41, 86), (33, 90)])
    ink = Shape().brush([(39, 17), (61, 17)], 3).disc(50, 25, 4).brush([(50, 28), (50, 36)], 2.6)
    ink.brush([(41, 37), (59, 37), (59, 46), (41, 46), (41, 55), (59, 55)], 2.8).brush([(50, 55), (50, 80)], 2.8)
    ink.brush([(42, 64), (50, 60), (58, 64)], 2.6).brush([(40, 76), (45, 69), (50, 76), (55, 69), (60, 76)], 2.6)
    bind = Shape().brush([(4, 34), (30, 44), (70, 60), (96, 72)], 3.6).brush([(96, 30), (70, 42), (30, 60), (4, 74)], 3.6)
    return [(bind, (120, 40, 200), (240, 200, 255)), (paper.rotated(-7), (225, 165, 50), (255, 246, 190)), (ink.rotated(-7), (165, 10, 10), (215, 30, 20))]


def confuse():
    eye = Shape()
    lid = Shape().brush([(6, 52), (28, 32), (50, 25), (72, 32), (94, 52)], 7, belly=True).brush([(6, 52), (28, 70), (50, 76), (72, 70), (94, 52)], 5.5, belly=True)
    eye.brush(spiral(50, 51, 1.5, 19, 2.4), 3, 5.4)
    wisps = Shape().brush([(24, 20), (32, 10), (44, 12)], 4, belly=True).brush([(58, 13), (68, 8), (78, 18)], 4, belly=True).brush([(34, 88), (50, 94), (66, 88)], 4, belly=True)
    return [(lid, (215, 50, 130), (255, 220, 240)), (eye, (225, 70, 150), (255, 235, 250)), (wisps, (170, 40, 130), (255, 170, 225))]


def wounded():
    cuts = Shape()
    for dx in (-21, 0, 21):
        cuts.brush([(63 + dx, 10), (54 + dx, 42), (36 + dx, 76)], 9.5, belly=True)
    blood = drop(34, 86, 5.5).plus(drop(58, 88, 4.6)).plus(drop(80, 78, 4))
    return [(cuts, (190, 10, 10), (255, 205, 170)), (blood, (170, 0, 5), (255, 80, 60))]


def knock():
    """Chưởng ấn."""
    palm = Shape().disc(50, 65, 19, ry=20)
    for x0, y0, x1, y1, w in ((37, 56, 31, 27, 8.6), (46, 52, 44, 17, 9), (55, 52, 57, 18, 9), (63, 56, 69, 28, 8.2)):
        palm.brush([(x0, y0), (x1, y1)], w, w * 0.86)
    palm.brush([(36, 72), (24, 63), (17, 51)], 11, 8)
    lines = Shape().brush([(36, 60), (48, 66), (65, 58)], 1.8).brush([(38, 66), (48, 74), (52, 83)], 1.8)
    palm.cut(lines)
    return [(Shape().ring(50, 52, 45, 2.6).ring(50, 52, 38, 1.4), (220, 90, 10), (255, 210, 120)), (palm, (225, 100, 15), (255, 246, 190))]


def poison():
    """Độc xà."""
    body = Shape().brush([(20, 86), (50, 90), (78, 78), (66, 62), (36, 58), (26, 42), (44, 28), (60, 26)], 4, 14)
    body.disc(65, 26, 11, ry=8.5).poly([(66, 18), (82, 27), (66, 34.5)])
    eye = Shape().disc(67, 23.5, 2.6)
    tongue = Shape().brush([(80, 28), (88, 31), (94, 28)], 2.2, 1).brush([(88, 31), (93, 36)], 2, 1)
    scales = Shape()
    for x, y in ((56, 86), (70, 77), (60, 63), (46, 60), (32, 50), (33, 38), (45, 29)):
        scales.poly(star(x, y, 3.8, 4, 0.55))
    bub = Shape().ring(18, 24, 7, 2).ring(84, 54, 5.5, 1.8).ring(14, 62, 4.5, 1.6)
    return [(bub, (70, 170, 30), (215, 255, 130)), (body, (30, 130, 25), (205, 255, 95)), (scales, (15, 75, 20), (40, 110, 25)), (eye, (200, 20, 0), (255, 90, 30)), (tongue, (210, 20, 20), (255, 110, 90))]


def burn():
    return [(flame(50, 90, 62, 82), (195, 25, 0), (255, 140, 25)), (flame(50, 87, 40, 56, 2), (240, 120, 10), (255, 225, 90)), (flame(50, 84, 20, 32), (255, 225, 110), (255, 255, 235))]


def sunder():
    crack = Shape().brush([(46, 12), (54, 30), (44, 44), (57, 58), (48, 82)], 6, 3.5).brush([(44, 44), (32, 50), (26, 60)], 3.6, 1).brush([(57, 58), (68, 54), (76, 60)], 3.4, 1)
    s = guard()[2][0].cut(crack)
    shards = Shape().poly([(10, 26), (20, 20), (18, 34)]).poly([(82, 16), (91, 26), (80, 30)]).poly([(84, 46), (92, 50), (85, 56)]).poly([(8, 52), (16, 48), (15, 59)])
    return [(crack, (150, 0, 0), (255, 90, 30)), (s, (150, 60, 35), (255, 205, 150)), (shards, (175, 60, 25), (255, 190, 120))]


def weaken():
    b, h = sword(84, broken=True)
    down = Shape().brush([(18, 26), (18, 70)], 1, 6).poly([(9, 66), (27, 66), (18, 80)]).brush([(84, 20), (84, 58)], 1, 6).poly([(75, 54), (93, 54), (84, 68)])
    return [(down, (110, 70, 160), (215, 190, 245)), (b.rotated(24), (95, 100, 130), (235, 235, 250)), (h.rotated(24), (90, 65, 60), (225, 195, 165))]


def curse():
    """Oan hồn: ngọn ma trơi có mặt."""
    face = Shape().poly([(33, 58), (46, 65), (43, 69), (35, 66)]).poly([(67, 58), (54, 65), (57, 69), (65, 66)])
    return [(flame(50, 92, 72, 84), (75, 15, 150), (185, 110, 255)), (flame(50, 89, 48, 56), (150, 70, 230), (240, 205, 255)), (face, (15, 0, 35), (40, 0, 70))]


def stealth():
    moon = Shape().disc(52, 42, 29).cut(Shape().disc(64, 34, 25))
    return [(moon, (110, 150, 210), WHITE), (cloud(52, 70, 0.62), (45, 80, 140), (190, 220, 250)), (Shape().poly(star(72, 26, 7)).poly(star(84, 46, 4.5)), (170, 205, 255), WHITE)]


# motif -> (hàm vẽ, nền giữa, nền rìa)
ICONS = {
    "power": (power, (150, 45, 10), (35, 4, 0)), "guard": (guard, (125, 75, 10), (30, 14, 0)), "swift": (swift, (15, 95, 115), (0, 16, 30)),
    "vital": (vital, (35, 105, 30), (2, 25, 6)), "spirit": (spirit, (20, 70, 165), (0, 8, 42)), "precision": (precision, (135, 85, 25), (28, 12, 4)),
    "immune": (immune, (150, 100, 25), (45, 20, 0)), "fortune": (fortune, (140, 60, 15), (45, 8, 0)), "toxin": (toxin, (55, 50, 95), (8, 4, 24)),
    "blessing": (blessing, (150, 70, 25), (48, 8, 6)), "stun": (stun, (75, 40, 130), (12, 4, 34)), "root": (root, (90, 65, 35), (18, 11, 4)),
    "slow": (slow, (25, 85, 160), (0, 12, 44)), "seal": (seal, (85, 30, 135), (16, 2, 34)), "confuse": (confuse, (120, 25, 95), (30, 0, 30)),
    "wounded": (wounded, (105, 12, 12), (24, 0, 0)), "knock": (knock, (135, 50, 8), (34, 6, 0)), "poison": (poison, (25, 85, 35), (0, 20, 10)),
    "burn": (burn, (130, 30, 5), (30, 2, 0)), "sunder": (sunder, (95, 25, 15), (24, 3, 0)), "weaken": (weaken, (60, 50, 90), (12, 8, 24)),
    "curse": (curse, (60, 22, 100), (10, 0, 24)), "stealth": (stealth, (28, 48, 95), (2, 6, 22)),
}


def arr(im): return np.asarray(im, np.float32) / 255


def render(name):
    fn, mid, edge = ICONS[name]
    layers = fn()
    yy, xx = np.mgrid[0:S, 0:S] / S - 0.5
    r = np.sqrt(xx**2 + yy**2)
    t = np.clip(1 - r / 0.66, 0, 1)[..., None] ** 1.2
    # Tia khí toả từ tâm, đều tay để icon nhỏ vẫn sạch
    rays = (0.5 + 0.5 * np.cos(np.arctan2(yy, xx) * 11 + r * 9)) ** 3
    img = (np.array(edge) * (1 - t) + np.array(mid) * t) / 255
    img = img * (1 + 0.55 * (rays * np.clip(r * 2.2, 0, 1))[..., None])

    full = layers[0][0].im
    for m, _, _ in layers[1:]:
        full = ImageChops.lighter(full, m.im)
    glow_c = np.array(max((l[2] for l in layers), key=lambda c: max(c) - min(c))) / 255
    for rad, k in ((46, 0.95), (14, 0.95)):
        img = img + arr(full.filter(ImageFilter.GaussianBlur(rad)))[..., None] * glow_c * k * 0.8

    for m, base, hi in layers:
        a = arr(m.im.filter(ImageFilter.GaussianBlur(1)))[..., None]
        rim = arr(m.im.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(3)))[..., None]
        img = img * (1 - 0.72 * rim * (1 - a))                      # viền tối tách hình khỏi nền
        soft = arr(m.im.filter(ImageFilter.GaussianBlur(13)))
        gy, gx = np.gradient(soft)
        light = np.clip((-gx - gy) * -1, -0.05, 0.05) / 0.05         # sáng từ góc trên trái
        shade = np.clip(0.5 - yy * 0.75 + light * 0.5, 0, 1)[..., None]
        col = (np.array(base) * (1 - shade) + np.array(hi) * shade) / 255
        img = img * (1 - a) + col * a
    img = np.clip(img, 0, 1)
    out = Image.fromarray((img * 255).astype(np.uint8))
    out = ImageEnhance.Color(ImageEnhance.Contrast(out).enhance(1.25)).enhance(1.2)
    return frame(ImageEnhance.Brightness(out).enhance(1.12))


def frame(im):
    """Viền bạc bo góc như icon chiêu của map."""
    d = ImageDraw.Draw(im)
    rad = 44
    for inset, w, c in ((0, 10, (22, 24, 30)), (8, 12, (150, 156, 170)), (11, 5, (226, 230, 238)), (19, 6, (14, 14, 20))):
        d.rounded_rectangle([inset, inset, S - 1 - inset, S - 1 - inset], rad - inset, outline=c, width=w)
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], rad, fill=255)
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(im, (0, 0), mask)
    return out.resize((OUT_SIZE, OUT_SIZE), Image.LANCZOS)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for key in ICONS:
        render(key).save(OUT / f"{key}.png")
    print(f"{len(ICONS)} icon -> {OUT}")
