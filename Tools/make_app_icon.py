"""Vẽ biểu tượng ứng dụng và ảnh giới thiệu cho Google Play.

    python Tools/make_app_icon.py

Cần numpy và Pillow. Ảnh biểu tượng vào Assets/_Project/Art/AppIcon, ảnh cho cửa hàng vào Store/.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
ART = os.path.join(ROOT, "Assets", "_Project", "Art")
ICONS, STORE = os.path.join(ART, "AppIcon"), os.path.join(ROOT, "Store")
CYAN, PURPLE, ORANGE = (0, 229, 255), (176, 38, 255), (255, 138, 0)
N = 1728  # 4 lần cỡ 432 của lớp adaptive


def glow_field(w, h, spots, base=(6, 8, 24)):
    y, x = np.mgrid[0:h, 0:w].astype(np.float64)
    img = np.ones((h, w, 3)) * np.array(base, float)
    for cx, cy, r, color, power in spots:
        d = np.hypot(x - cx * w, y - cy * h) / (r * max(w, h))
        img += np.exp(-d * d)[..., None] * np.array(color, float) * power
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB")


def background(n):
    return glow_field(n, n, [(0.2, 0.85, 0.5, PURPLE, 0.55), (0.85, 0.15, 0.45, (0, 90, 200), 0.6), (0.5, 0.5, 0.25, CYAN, 0.12)])


def shapes():
    """Hình vẽ trong vùng an toàn: vòng tròn đường kính 66/108 ở giữa. Trả về (màu, mặt nạ) theo thứ tự vẽ."""
    c, r = N / 2, N * 0.262

    def layer(draw):
        im = Image.new("L", (N, N), 0)
        draw(ImageDraw.Draw(im))
        return im

    def ring(d):
        box = [c - r, c - r, c + r, c + r]
        for start in (12, 102, 192, 282):
            d.arc(box, start, start + 66, fill=255, width=int(N * 0.036))

    def ticks(d):
        w, a, b = N * 0.017, r * 0.62, r * 1.10
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            p, q = (c + dx * a, c + dy * a), (c + dx * b, c + dy * b)
            d.rectangle([min(p[0], q[0]) - w * abs(dy), min(p[1], q[1]) - w * abs(dx),
                         max(p[0], q[0]) + w * abs(dy), max(p[1], q[1]) + w * abs(dx)], fill=255)

    def burst(d):
        points = []
        for i in range(16):
            k = r * (0.50 if i % 4 == 0 else 0.34 if i % 2 == 0 else 0.17)
            a = np.pi / 8 * i + np.pi / 4
            points.append((c + k * np.cos(a), c + k * np.sin(a)))
        d.polygon(points, fill=255)

    def core(d):
        d.ellipse([c - r * 0.13, c - r * 0.13, c + r * 0.13, c + r * 0.13], fill=255)

    return [(CYAN, layer(ring)), (CYAN, layer(ticks)), (ORANGE, layer(burst)), ((255, 250, 235), layer(core))]


def foreground():
    out = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for color, m in shapes():
        halo = m.filter(ImageFilter.GaussianBlur(N * 0.018)).point(lambda v: int(v * 0.6))
        for alpha in (halo, m):
            layer = Image.new("RGBA", (N, N), color + (0,))
            layer.putalpha(alpha)
            out = Image.alpha_composite(out, layer)
    return out


def visible(front):
    """Phần giữa mà điện thoại thường hiện ra (72/108), dùng cho biểu tượng không tách lớp."""
    full = Image.alpha_composite(background(N).convert("RGBA"), front)
    edge = N // 6
    return full.crop((edge, edge, N - edge, N - edge))


def masked(im, size, radius):
    m = Image.new("L", im.size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, im.width - 1, im.height - 1], int(im.width * radius), fill=255)
    im = im.copy()
    im.putalpha(m)
    return im.resize((size, size), Image.LANCZOS)


def save(im, folder, name):
    os.makedirs(folder, exist_ok=True)
    im.save(os.path.join(folder, name + ".png"), optimize=True)
    print("[ICON]", name, im.size, im.mode)


def feature(front):
    w, h = 1024, 500
    im = glow_field(w, h, [(0.12, 0.95, 0.35, PURPLE, 0.6), (0.9, 0.1, 0.35, (0, 90, 200), 0.6), (0.77, 0.5, 0.2, CYAN, 0.2)])
    grid = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(grid)
    horizon = 330
    for k in range(-16, 17):
        d.line([(w / 2 + k * 22, horizon), (w / 2 + k * 190, h)], fill=70, width=2)
    for k in range(1, 9):
        y = horizon + (h - horizon) * (k / 8) ** 2
        d.line([(0, y), (w, y)], fill=int(20 + 60 * k / 8), width=2)
    im.paste(Image.new("RGB", (w, h), CYAN), mask=grid)

    emblem = front.crop(front.getbbox()).resize((330, 330), Image.LANCZOS)
    im.paste(emblem, (650, 70), emblem)

    fonts = os.path.join(ART, "Fonts")
    title = ImageFont.truetype(os.path.join(fonts, "ChakraPetch-Bold.ttf"), 116)
    line = ImageFont.truetype(os.path.join(fonts, "BeVietnamPro-Medium.ttf"), 32)
    text = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(text)
    d.text((64, 82), "AR LASER", font=title, fill=255)
    d.text((64, 196), "TAG", font=title, fill=255)
    halo = text.filter(ImageFilter.GaussianBlur(12))
    im.paste(Image.new("RGB", (w, h), CYAN), mask=halo)
    im.paste(Image.new("RGB", (w, h), (255, 255, 255)), mask=text)
    ImageDraw.Draw(im).text((68, 338), "Biến căn phòng thành đấu trường", font=line, fill=(255, 190, 110))
    return im


def main():
    front = foreground()
    small = (432, 432)
    save(background(N).resize(small, Image.LANCZOS), ICONS, "Icon_Background")
    save(front.resize(small, Image.LANCZOS), ICONS, "Icon_Foreground")
    square = visible(front)
    save(masked(square, 192, 0.18), ICONS, "Icon_Default")
    save(square.resize((512, 512), Image.LANCZOS), STORE, "icon_512")
    save(feature(front), STORE, "feature_1024x500")


if __name__ == "__main__":
    main()
