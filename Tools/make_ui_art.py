"""Vẽ khung, nút, nền menu và ảnh đại diện cho giao diện.

    python Tools/make_ui_art.py

Khung và nút màu trắng để tô màu trong Unity. Cần numpy và Pillow.
"""
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Art", "UI")
S = 4  # vẽ to gấp 4 rồi thu nhỏ cho mịn cạnh

CYAN, BLUE, PURPLE, ORANGE = (0, 229, 255), (51, 128, 255), (176, 38, 255), (255, 138, 0)
GREEN, PINK, YELLOW, WHITE = (60, 240, 150), (255, 70, 150), (255, 215, 60), (225, 245, 255)


def chamfer(size, cut, inset=0.0):
    """Khung vát góc trên trái và dưới phải."""
    a, b = inset * S, (size - inset) * S - 1
    c = (cut + inset * 0.42) * S - inset * S
    return [(a + c, a), (b, a), (b, b - c), (b - c, b), (a, b), (a, a + c)]


def mask(size, points):
    im = Image.new("L", (size * S, size * S), 0)
    ImageDraw.Draw(im).polygon(points, fill=255)
    return im


def white(alpha, size):
    alpha = alpha.resize((size, size), Image.LANCZOS)
    im = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    im.putalpha(alpha)
    return im


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))
    print("[UI]", name, im.size)


def shapes():
    size, cut = 96, 26
    save(white(mask(size, chamfer(size, cut)), size), "UI_Panel")
    ring = ImageChops.subtract(mask(size, chamfer(size, cut)), mask(size, chamfer(size, cut, 3)))
    save(white(ring, size), "UI_Outline")

    # Nút: sáng dần lên trên, có vạch sáng mảnh ở mép trên.
    button = white(mask(size, chamfer(size, 22)), size)
    shade = np.linspace(255, 205, size)
    shade[:3] = 255
    rgb = np.repeat(np.repeat(shade[:, None, None], size, 1), 3, 2).astype(np.uint8)
    im = Image.fromarray(rgb, "RGB").convert("RGBA")
    im.putalpha(button.getchannel("A"))
    save(im, "UI_Button")

    size = 256
    disc = Image.new("L", (size * S, size * S), 0)
    d = ImageDraw.Draw(disc)
    d.ellipse([4 * S, 4 * S, (size - 4) * S, (size - 4) * S], outline=255, width=7 * S)
    d.ellipse([20 * S, 20 * S, (size - 20) * S, (size - 20) * S], fill=215)
    save(white(disc, size), "UI_Round")

    y, x = np.mgrid[-1:1:256j, -1:1:256j]
    glow = np.clip(1 - np.hypot(x, y), 0, 1) ** 2 * 255
    save(white(Image.fromarray(glow.astype(np.uint8), "L"), 256), "UI_Glow")

    # Viền đậm ở mép, trong dần vào giữa, dùng khi người chơi trúng đạn.
    edge = np.clip((np.maximum(np.abs(x), np.abs(y)) * 0.6 + np.hypot(x, y) * 0.4 - 0.55) / 0.6, 0, 1) ** 1.5 * 255
    save(white(Image.fromarray(edge.astype(np.uint8), "L"), 256), "UI_Vignette")


def hit_arc():
    """Vạch cong chỉ hướng bị bắn, có mũi nhọn hướng ra ngoài. Tâm vòng tròn cách mép trên ảnh 250 px."""
    w, h, reach = 240, 72, 250
    y, x = np.mgrid[0:h * S, 0:w * S] / S
    dx, dy = x - w / 2, reach - y
    radius, angle = np.hypot(dx, dy), np.degrees(np.arctan2(dx, dy))
    t = np.clip(1 - np.abs(angle) / 26, 0, 1)
    band = np.clip((5 + 15 * t ** 0.6) * 0.5 - np.abs(radius - 212) + 0.5, 0, 1) * np.clip(t * 5, 0, 1)
    tip = np.clip((244 - radius) * 0.75 - np.abs(dx) + 0.5, 0, 1) * (radius > 224)
    alpha = Image.fromarray((np.maximum(band, tip) * 255).astype(np.uint8), "L").resize((w, h), Image.LANCZOS)
    im = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    im.putalpha(alpha)
    save(im, "UI_HitArc")


def background():
    w, h = 1600, 1000
    y, x = np.mgrid[0:h, 0:w].astype(np.float64)
    horizon = h * 0.60
    img = np.zeros((h, w, 3))
    top, low = np.array([5, 7, 20.0]), np.array([20, 14, 52.0])
    t = np.clip(y / horizon, 0, 1)[..., None]
    img += top * (1 - t) + low * t

    def light(cx, cy, rx, ry, color, power):
        d = np.hypot((x - cx) / rx, (y - cy) / ry)
        return np.exp(-d * d)[..., None] * np.array(color, float) * power

    img += light(w * 0.68, horizon, 620, 150, PURPLE, 0.55)
    img += light(w * 0.68, horizon, 300, 46, CYAN, 0.65)
    img += light(w * 0.15, h * 0.05, 520, 320, BLUE, 0.12)

    # Sàn lưới phối cảnh.
    floor = y > horizon
    depth = np.where(floor, 90.0 / np.maximum(y - horizon, 0.5), 1e9)
    gx, gz = (x - w * 0.68) * depth / 90.0, depth * 9
    px, pz = depth / 90.0, 90.0 * 9 / np.maximum(y - horizon, 0.5) ** 2

    def lines(g, pixel, step):
        d = np.abs((g / step + 0.5) % 1 - 0.5) * step
        width = np.maximum(pixel * 0.9, 0.004)
        return np.clip(1.4 - d / width, 0, 1) * np.clip(step / (pixel * 5), 0, 1)

    grid = np.maximum(lines(gx, px, 1.6), lines(gz, pz, 1.2)) * floor
    fade = np.clip((y - horizon) / (h * 0.10), 0, 1) * np.clip(1.25 - (y - horizon) / (h * 0.42), 0, 1)
    img = np.where(floor[..., None], img * 0.55, img)
    img += (grid * fade)[..., None] * np.array([20, 120, 190.0]) * 0.75
    img += np.exp(-((y - horizon) / 2.2) ** 2)[..., None] * np.exp(-((x - w * 0.68) / 560) ** 2)[..., None] \
        * np.array(CYAN, float) * 0.8

    # Tia laser mờ và tháp xa.
    layer = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(layer)
    rng = np.random.default_rng(7)
    for _ in range(26):
        cx = rng.uniform(0, w)
        bw, bh = rng.uniform(14, 46), rng.uniform(16, 120) * (0.45 + abs(cx - w * 0.68) / w)
        d.rectangle([cx, horizon - bh, cx + bw, horizon], fill=(10, 12, 34))
        d.line([cx, horizon - bh, cx + bw, horizon - bh], fill=(40, 90, 150), width=2)
    towers = np.asarray(layer, float)
    img = np.where(towers.sum(2, keepdims=True) > 0, img * 0.35 + towers * 0.75, img)

    beams = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(beams)
    for a, b, c in (((1600, 90), (900, 600), CYAN), ((1600, 330), (1010, 600), PURPLE), ((1180, 0), (1090, 600), BLUE)):
        d.line([a, b], fill=c, width=3)
    soft = np.asarray(beams.filter(ImageFilter.GaussianBlur(9)), float) * 1.5 \
        + np.asarray(beams.filter(ImageFilter.GaussianBlur(1.2)), float) * 0.5
    img += soft * 0.55

    img += rng.normal(0, 1.3, (h, w, 1))  # nhiễu nhẹ để dải màu tối không bị phân tầng
    save(Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB"), "UI_Background")


HEADS = {
    "round": [(64, 118), (74, 70), (128, 46), (182, 70), (192, 118), (186, 176), (158, 210), (98, 210), (70, 176)],
    "angular": [(58, 96), (92, 44), (164, 44), (198, 96), (190, 180), (150, 216), (106, 216), (66, 180)],
    "wide": [(48, 108), (70, 62), (128, 50), (186, 62), (208, 108), (198, 170), (164, 206), (92, 206), (58, 170)],
    "tall": [(76, 82), (100, 36), (156, 36), (180, 82), (184, 180), (156, 220), (100, 220), (72, 180)],
}
VISORS = {
    "band": [[(70, 112), (186, 112), (178, 142), (78, 142)]],
    "eyes": [[(80, 108), (120, 122), (118, 142), (86, 138)], [(176, 108), (136, 122), (138, 142), (170, 138)]],
    "vee": [[(70, 98), (128, 128), (186, 98), (178, 134), (128, 164), (78, 134)]],
    "mono": [[(112, 98), (144, 98), (158, 124), (144, 150), (112, 150), (98, 124)]],
}
AVATARS = [
    ("round", "band", CYAN), ("angular", "eyes", ORANGE), ("wide", "vee", PURPLE), ("tall", "mono", GREEN),
    ("angular", "band", PINK), ("round", "eyes", BLUE), ("tall", "vee", YELLOW), ("wide", "mono", WHITE),
]


def avatar(index, head, visor, color):
    n = 256 * S

    def up(points):
        return [(px * S, py * S) for px, py in points]

    def tint(k, base=(16, 20, 44)):
        return tuple(int(b * (1 - k) + c * k) for b, c in zip(base, color))

    y, x = np.mgrid[0:n, 0:n] / n
    g = np.clip(1 - np.hypot(x - 0.5, y - 0.42) * 1.5, 0, 1)[..., None]
    im = Image.fromarray((np.array(tint(0.10)) * (1 - g) + np.array(tint(0.45)) * g).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(im)
    d.polygon(up([(30, 256), (58, 222), (104, 208), (152, 208), (198, 222), (226, 256)]), fill=tint(0.22))
    d.line(up([(58, 222), (104, 208), (152, 208), (198, 222)]), fill=tint(0.75), width=3 * S)
    if head in ("tall", "wide"):
        for side in (-1, 1):
            d.line(up([(128 + side * 62, 96), (128 + side * 84, 34)]), fill=tint(0.6), width=5 * S)
            cx, cy = 128 + side * 84, 34
            d.ellipse(up([(cx - 7, cy - 7), (cx + 7, cy + 7)]), fill=color)
    if head == "angular":
        d.polygon(up([(116, 48), (128, 14), (140, 48), (134, 96), (122, 96)]), fill=tint(0.7))
    d.polygon(up(HEADS[head]), fill=tint(0.30, (40, 46, 78)))
    d.polygon(up([p if p[0] >= 128 else (128, p[1]) for p in HEADS[head]]), fill=tint(0.20, (26, 30, 58)))
    d.line(up(HEADS[head] + HEADS[head][:1]), fill=tint(0.8), width=3 * S, joint="curve")
    for y0 in (180, 190, 200):
        d.line(up([(112, y0), (144, y0)]), fill=tint(0.55), width=3 * S)

    glow = Image.new("RGB", im.size)
    gd = ImageDraw.Draw(glow)
    for shape in VISORS[visor]:
        d.polygon(up(shape), fill=tuple(min(255, c + 90) for c in color))
        gd.polygon(up(shape), fill=color)
    im = ImageChops.add(im, glow.filter(ImageFilter.GaussianBlur(12 * S)))
    save(im.resize((256, 256), Image.LANCZOS), f"Avatars/Avatar_{index}")


def lock():
    """Ổ khóa cùng cỡ và cùng lề với bộ biểu tượng Kenney."""
    im = Image.new("L", (100 * S, 100 * S), 0)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([34 * S, 18 * S, 66 * S, 74 * S], 16 * S, outline=255, width=8 * S)
    d.rectangle([24 * S, 46 * S, 76 * S, 84 * S], fill=255)
    d.ellipse([44 * S, 54 * S, 56 * S, 66 * S], fill=0)
    d.rectangle([47 * S, 62 * S, 53 * S, 76 * S], fill=0)
    save(white(im, 100), "Icons/locked")


def main():
    os.makedirs(os.path.join(OUT, "Avatars"), exist_ok=True)
    shapes()
    hit_arc()
    background()
    lock()
    for i, spec in enumerate(AVATARS):
        avatar(i, *spec)


if __name__ == "__main__":
    main()
