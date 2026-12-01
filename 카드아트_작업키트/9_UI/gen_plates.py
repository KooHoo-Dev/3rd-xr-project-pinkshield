"""카드 등급별 이름표 그림 5장 (글자 없음, 9-slice용).
캔버스 512×256(2의 거듭제곱): 판은 아래 128px(y 128~256), 위 128px는 장식(레전더리 왕관 · 반짝임) 자리.
9-slice 테두리: 왼쪽 · 오른쪽 80px (CardNamePlate.Border와 맞출 것). 2배로 그린 뒤 줄여 가장자리를 부드럽게.
사용: python -I gen_plates.py <out_dir>"""
import sys, os, colorsys
import numpy as np
from PIL import Image, ImageDraw

out = sys.argv[1]
K = 2
CW, CH = 512 * K, 256 * K
TOP = 128 * K
PH = CH - TOP          # 판 높이
R = PH // 2
INSET = 6 * K          # 그림자 · 테 여유


def grad(w, h, top, bottom):
    t = np.linspace(0, 1, h)[:, None, None]
    c = np.array(top)[None, None] * (1 - t) + np.array(bottom)[None, None] * t
    return Image.fromarray(np.repeat(c, w, 1).astype(np.uint8), "RGB")


def rainbow(w, h, sat, val):
    hue = (np.linspace(0, 1, w)[None, :] * 0.85 + np.linspace(0, 0.2, h)[:, None]) % 1
    lut = np.array([colorsys.hsv_to_rgb(x, sat, val) for x in np.linspace(0, 1, 256)]) * 255
    return Image.fromarray(lut[(hue * 255).astype(int)].astype(np.uint8), "RGB")


def shape_mask(box, r, width=None):
    m = Image.new("L", (CW, CH), 0)
    d = ImageDraw.Draw(m)
    if width:
        d.rounded_rectangle(box, r, outline=255, width=width)
    else:
        d.rounded_rectangle(box, r, fill=255)
    return m


def put(img, fill, box, r, width=None):
    layer = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    f = fill if isinstance(fill, Image.Image) else Image.new("RGB", (CW, CH), fill)
    if f.size != (CW, CH):
        full = Image.new("RGB", (CW, CH))
        full.paste(f, (box[0], box[1]))
        f = full
    layer.paste(f, (0, 0), shape_mask(box, r, width))
    img.alpha_composite(layer)


def gloss(img, gbox, gr, rgba, clip_box, clip_r):
    """광택 줄: 판 모양 안으로 잘라서 얹음"""
    g = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    ImageDraw.Draw(g).rounded_rectangle(gbox, gr, fill=rgba)
    a = np.minimum(np.asarray(g)[..., 3], np.asarray(shape_mask(clip_box, clip_r)))
    g.putalpha(Image.fromarray(a.astype(np.uint8)))
    img.alpha_composite(g)


def star(d, cx, cy, r, col):
    pts = []
    for i in range(8):
        a = np.pi / 4 * i - np.pi / 2
        rr = r if i % 2 == 0 else r * 0.28
        pts.append((cx + rr * np.cos(a), cy + rr * np.sin(a)))
    d.polygon(pts, fill=col)


def dome(d, x, y, s, col, outline=None, ow=0):
    d.pieslice([x, y, x + s * 2, y + s * 2], 180, 360, fill=col, outline=outline, width=ow)
    d.rectangle([x, y + s, x + s * 2, y + s * 1.25], fill=col)


def plate(tier):
    img = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    box = [INSET, TOP + INSET, CW - INSET, CH - INSET]
    r = (box[3] - box[1]) // 2
    inner = [box[0] + 7 * K, box[1] + 7 * K, box[2] - 7 * K, box[3] - 7 * K]
    w, h = box[2] - box[0], box[3] - box[1]
    if tier == "N":
        put(img, (255, 251, 242), box, r)
        put(img, (190, 192, 204), box, r, 4 * K)
    elif tier == "R":
        put(img, (250, 252, 255), box, r)
        gloss(img, [box[0] + 24 * K, box[1] + 9 * K, box[2] - 24 * K, box[1] + 19 * K], 5 * K, (195, 222, 255, 255), box, r)
        put(img, (110, 160, 230), box, r, 5 * K)
    elif tier == "SR":
        put(img, rainbow(w, h, 0.17, 1.0), box, r)
        put(img, (255, 255, 255), inner, r - 7 * K, 2 * K)
        put(img, (155, 115, 220), box, r, 5 * K)
        star(ImageDraw.Draw(img), CW - 30 * K, TOP + 12 * K, 10 * K, (255, 255, 255))
    elif tier == "U":
        put(img, grad(w, h, (255, 234, 165), (205, 145, 55)), box, r)
        # 위 광택 (반투명)
        gloss(img, [box[0] + 28 * K, box[1] + 10 * K, box[2] - 70 * K, box[1] + 21 * K], 6 * K, (255, 255, 255, 120), box, r)
        img2 = img
        put(img2, (255, 246, 214), inner, r - 7 * K, 2 * K)
        put(img2, (140, 90, 30), box, r, 3 * K)
        d = ImageDraw.Draw(img2)
        # 오른쪽 끝 슬라임 돔 장식 (오른쪽 테두리 칸 안)
        cy = TOP + PH // 2
        dome(d, CW - 62 * K, cy - 14 * K, 14 * K, (255, 240, 200))
        dome(d, CW - 57 * K, cy - 9 * K, 9 * K, (210, 145, 55))
        star(d, CW - 14 * K, TOP + 6 * K, 12 * K, (255, 250, 220))
        star(d, 14 * K, CH - 10 * K, 8 * K, (255, 250, 220))
    else:  # L
        put(img, grad(w, h, (56, 42, 98), (20, 16, 40)), box, r)
        rb = rainbow(CW, CH, 0.6, 1.0)
        put(img, rb, [box[0] - 2 * K, box[1] - 2 * K, box[2] + 2 * K, box[3] + 2 * K], r + 2 * K, 7 * K)
        put(img, (255, 226, 150), inner, r - 7 * K, 2 * K)
        d = ImageDraw.Draw(img)
        # 왼쪽 위 돔 왕관 (왼쪽 테두리 칸 안, 위 32px 장식 자리)
        for i, s in enumerate((8, 11, 8)):
            s *= K
            dome(d, 26 * K + i * 17 * K - (s - 8 * K), box[1] + 2 * K - 1.25 * s, s, (255, 214, 110), outline=(120, 80, 20), ow=2)
        star(d, CW - 12 * K, TOP + 2 * K, 14 * K, (255, 255, 255))
        star(d, CW - 44 * K, CH - 6 * K, 8 * K, (255, 236, 180))
        star(d, 10 * K, CH - 12 * K, 9 * K, (200, 230, 255))
    return img.resize((CW // K, CH // K), Image.LANCZOS)


os.makedirs(out, exist_ok=True)
for t in ("N", "R", "SR", "U", "L"):
    plate(t).save(os.path.join(out, f"Plate_{t}.png"))
print("ok")
