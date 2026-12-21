"""
Cắt icon cho bảng Thời Gian Hoạt Động (ui/exact/pb_*, boss_*) và Kỹ Năng Sống (ui/exact/kns_*)
từ ảnh khung gốc của map: ui/frames/FrameUI_ThoiGianHoatDong3.png (480x441, ô 32px viền đen)
và ui/frames/FrameUI_KNSBackground.png (ô 50px). Toạ độ đo từ viền đen của từng ô.
Chạy: python tools/extract/crop-exact-ui-icons.py [data/raw]   (cần Pillow)
"""
import os, sys
from PIL import Image

raw = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '..', '..', 'data', 'raw')
out = os.path.join(raw, 'ui', 'exact')
os.makedirs(out, exist_ok=True)

tg = Image.open(os.path.join(raw, 'ui', 'frames', 'FrameUI_ThoiGianHoatDong3.png')).convert('RGBA')
cols = {
    71: ['pb_tang_kiem', 'pb_thai_hu', 'pb_sat_thu', 'pb_luong_son', 'pb_long_mon', 'pb_tai_nguyen'],
    158: ['boss_tan_lang_2', 'boss_tan_lang_1', 'boss_quy_mon', 'boss_cao_thu_phai', None, None],
    244: ['boss_nguyet_luong', 'boss_doc_vi_hat', 'boss_ca_sau', 'boss_ho_vuong', 'boss_ho_ly', 'boss_doc_giac'],
    331: ['boss_nhu_hoa', 'boss_lam_ngoc', 'boss_hoa_ky_lan', 'boss_dia_sat_thi', 'boss_phi_thuong', 'boss_hoang_long'],
}
for x, names in cols.items():
    for y, n in zip([105, 160, 215, 270, 325, 380], names):
        if n:
            tg.crop((x + 2, y + 2, x + 30, y + 30)).save(os.path.join(out, n + '.png'))

kns = Image.open(os.path.join(raw, 'ui', 'frames', 'FrameUI_KNSBackground.png')).convert('RGBA')
rows = [('kns_khai_khoang', 'kns_ren_vukhi'), ('kns_chat_go', 'kns_che_non'), ('kns_to_lua', 'kns_may_ao'),
        ('kns_san_ban', 'kns_may_quan'), ('kns_hai_thuoc', 'kns_luyen_dan')]
for y, (a, b) in zip([68, 123, 178, 233, 288], rows):
    kns.crop((64, y, 106, y + 42)).save(os.path.join(out, a + '.png'))
    kns.crop((154, y, 196, y + 42)).save(os.path.join(out, b + '.png'))
print('ui/exact icons:', len(os.listdir(out)))
