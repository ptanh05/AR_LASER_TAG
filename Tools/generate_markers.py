"""Tạo hai marker căn chỉnh sân (A và B) và file PDF A4 để in.

Hình do script này tự vẽ, không dùng ảnh của bên thứ ba. Cùng một phiên bản script,
NumPy và Pillow luôn cho ra đúng các byte như nhau.

    python Tools/generate_markers.py          # tạo hoặc ghi đè ba file
    python Tools/generate_markers.py --check  # chỉ so với file đang có, khác thì trả mã lỗi 1
"""

import argparse
import io
import math
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
MARKER_DIR = ROOT / "Assets/_Project/Art/Markers"
PDF_PATH = ROOT / "Documentation/Print/arena-markers-a4.pdf"
FONT_PATH = ROOT / "Assets/TextMesh Pro/Fonts/LiberationSans.ttf"

# 10 px/mm thì trang A4 là số pixel chẵn và vạch 100 mm dài đúng 1000 px.
PX_PER_MM = 10
DPI = 25.4 * PX_PER_MM
MARKER_MM = (180, 250)
PAGE_MM = (210, 297)
ASSET_SIZE = (900, 1250)
MARKER_TOP_MM = 24

INK = (12, 18, 38)
PAPER = (255, 255, 255)
PALETTES = {
    "A": [(0, 150, 200), (20, 70, 190), (120, 210, 235), (70, 80, 110), (190, 205, 220)],
    "B": [(235, 110, 20), (130, 50, 190), (250, 190, 120), (95, 75, 105), (215, 200, 225)],
}


def mm(value):
    return int(round(value * PX_PER_MM))


def font(size_mm):
    return ImageFont.truetype(str(FONT_PATH), mm(size_mm))


def split_rects(rng, x0, y0, x1, y1, min_side):
    """Chia vùng thành các ô chữ nhật không đều để góc cạnh rải khắp hình mà không lặp lại."""
    stack, cells = [(x0, y0, x1, y1)], []
    while stack:
        ax, ay, bx, by = stack.pop()
        w, h = bx - ax, by - ay
        can_x, can_y = w >= 2 * min_side, h >= 2 * min_side
        if not can_x and not can_y or (max(w, h) < 3.2 * min_side and rng.random() < 0.3):
            cells.append((ax, ay, bx, by))
            continue
        cut = rng.uniform(0.34, 0.66)
        if can_x and (w >= h or not can_y):
            c = int(ax + max(min_side, min(w - min_side, w * cut)))
            stack += [(ax, ay, c, by), (c, ay, bx, by)]
        else:
            c = int(ay + max(min_side, min(h - min_side, h * cut)))
            stack += [(ax, ay, bx, c), (ax, c, bx, by)]
    return cells


def cell_chip(draw, rng, box, colors):
    """Con chip có chân cắm hai bên."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    pad = min(w, h) * 0.22
    draw.rectangle((x0 + pad, y0 + pad, x1 - pad, y1 - pad), fill=INK)
    count = int(rng.integers(3, 6))
    pin = (h - 2 * pad) / (2 * count)
    for i in range(count):
        y = y0 + pad + (2 * i + 0.5) * pin
        if rng.random() < 0.85:
            draw.rectangle((x0 + pad * 0.25, y, x0 + pad, y + pin), fill=INK)
        if rng.random() < 0.85:
            draw.rectangle((x1 - pad, y, x1 - pad * 0.25, y + pin), fill=INK)
    s = min(w, h) * 0.14
    cx = rng.uniform(x0 + pad * 1.4, x1 - pad * 1.4 - s)
    cy = rng.uniform(y0 + pad * 1.4, y1 - pad * 1.4 - s)
    draw.rectangle((cx, cy, cx + s, cy + s), fill=colors[int(rng.integers(len(colors)))])


def cell_shard(draw, rng, box, colors):
    """Tấm góc cạnh vát lệch, có mảnh sáng nằm trên."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0

    def point(u, v):
        return x0 + w * u, y0 + h * v

    a, b, c, d = rng.uniform(0.05, 0.42, 4)
    draw.polygon([point(a, 0.06), point(0.94, b), point(1 - c, 0.94), point(0.06, 1 - d)], fill=INK)
    cu, cv = rng.uniform(0.38, 0.62, 2)
    ang = rng.uniform(0, 2 * math.pi)
    tri = [point(cu + 0.24 * math.cos(ang + k * 2.2), cv + 0.24 * math.sin(ang + k * 2.2)) for k in range(3)]
    draw.polygon(tri, fill=PAPER if rng.random() < 0.6 else colors[2])


def cell_trace(draw, rng, box, colors):
    """Đường mạch gấp khúc kết thúc ở chân hàn vuông."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    t = max(mm(1.2), int(min(w, h) * 0.09))
    draw.rectangle((x0, y0, x1, y1), fill=colors[4])
    for _ in range(int(rng.integers(2, 4))):
        u0, v0, u1, v1 = rng.uniform(0.12, 0.88, 4)
        p0, p1 = (x0 + w * u0, y0 + h * v0), (x0 + w * u1, y0 + h * v1)
        mid = (p1[0], p0[1]) if rng.random() < 0.5 else (p0[0], p1[1])
        draw.line([p0, mid, p1], fill=INK, width=t)
        for px, py in (p0, p1):
            draw.rectangle((px - t * 1.3, py - t * 1.3, px + t * 1.3, py + t * 1.3), fill=INK)
            draw.rectangle((px - t * 0.5, py - t * 0.5, px + t * 0.5, py + t * 0.5), fill=PAPER)


def cell_hatch(draw, rng, box, colors):
    """Vạch cảnh báo chéo, bề rộng mỗi vạch khác nhau."""
    x0, y0, x1, y1 = (int(v) for v in box)
    w, h = x1 - x0, y1 - y0
    tile = Image.new("RGB", (w, h), PAPER)
    pen = ImageDraw.Draw(tile)
    slant = rng.uniform(0.35, 1.1) * h * (1 if rng.random() < 0.5 else -1)
    x = -abs(slant)
    while x < w + abs(slant):
        band = rng.uniform(mm(2.2), mm(5.5))
        color = INK if rng.random() < 0.7 else colors[int(rng.integers(2))]
        pen.polygon([(x, 0), (x + band, 0), (x + band + slant, h), (x + slant, h)], fill=color)
        x += band + rng.uniform(mm(2.2), mm(5.5))
    return tile, (x0, y0)


def cell_bits(draw, rng, box, colors):
    """Lưới bit ngẫu nhiên."""
    x0, y0, x1, y1 = box
    n = int(rng.integers(3, 6))
    m = max(2, int(round(n * (y1 - y0) / (x1 - x0))))
    for i in range(n):
        for j in range(m):
            if rng.random() < 0.5:
                color = INK if rng.random() < 0.75 else colors[int(rng.integers(len(colors)))]
                draw.rectangle((x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * j / m,
                                x0 + (x1 - x0) * (i + 1) / n - 1, y0 + (y1 - y0) * (j + 1) / m - 1), fill=color)


def draw_marker(name):
    # A ghép từ ô vuông góc, B có thêm các dải xiên lớn: khác nhau cả cấu trúc chứ không chỉ khác màu.
    rng = np.random.default_rng({"A": 20261225, "B": 77041311}[name])
    colors = PALETTES[name]
    w, h = mm(MARKER_MM[0]), mm(MARKER_MM[1])
    img = Image.new("RGB", (w, h), PAPER)
    draw = ImageDraw.Draw(img)

    makers = {
        "A": [cell_chip, cell_trace, cell_bits, cell_shard],
        "B": [cell_shard, cell_hatch, cell_shard, cell_bits],
    }[name]
    for box in split_rects(rng, 0, 0, w, h, mm(17 if name == "A" else 20)):
        if rng.random() < 0.45:
            draw.rectangle(box, fill=colors[int(rng.choice([2, 4]))])
        tile = makers[int(rng.integers(len(makers)))](draw, rng, box, colors)
        if tile:
            img.paste(*tile)

    if name == "B":
        for _ in range(4):
            cx, cy = rng.uniform(0.1, 0.9) * w, rng.uniform(0.05, 0.95) * h
            ang, length, half = rng.uniform(0.5, 1.1), rng.uniform(0.3, 0.5) * w, rng.uniform(mm(2.5), mm(4.5))
            ux, uy = math.cos(ang), math.sin(ang)
            quad = [(cx - ux * length - uy * half, cy - uy * length + ux * half),
                    (cx + ux * length - uy * half, cy + uy * length + ux * half),
                    (cx + ux * length + uy * half, cy + uy * length - ux * half),
                    (cx - ux * length + uy * half, cy - uy * length - ux * half)]
            draw.polygon(quad, fill=PAPER)
            draw.line(quad + quad[:1], fill=INK, width=mm(1.2))

    # Chữ cái lớn đặt lệch tâm để người đặt marker phân biệt được và hình không đối xứng.
    letter = font(62)
    anchor = {"A": (0.36, 0.40), "B": (0.62, 0.57)}[name]
    draw.text((w * anchor[0], h * anchor[1]), name, font=letter, anchor="mm",
              fill=INK, stroke_width=mm(4), stroke_fill=PAPER)
    draw.rectangle((0, 0, w - 1, h - 1), outline=INK, width=mm(1.5))
    return img


def draw_page(name, marker):
    page = Image.new("RGB", (mm(PAGE_MM[0]), mm(PAGE_MM[1])), PAPER)
    draw = ImageDraw.Draw(page)
    black = (0, 0, 0)
    x0 = (page.width - marker.width) // 2
    y0 = mm(MARKER_TOP_MM)
    x1, y1 = x0 + marker.width, y0 + marker.height
    cx, cy = page.width // 2, (y0 + y1) // 2
    page.paste(marker, (x0, y0))

    title = {"A": "Marker A — gốc sân", "B": "Marker B — điểm kiểm tra"}[name]
    draw.text((x0, mm(13)), title, font=font(5), fill=black, anchor="lm")
    draw.text((x1, mm(13)), "PHÍA TRƯỚC", font=font(4), fill=black, anchor="rm")
    draw.polygon([(cx, mm(7)), (cx - mm(5), mm(14)), (cx + mm(5), mm(14))], fill=black)
    draw.rectangle((cx - mm(1.2), mm(14), cx + mm(1.2), mm(18)), fill=black)

    # Vạch canh thước ở giữa bốn cạnh, cách hình 1 mm để không lẫn vào phần được nhận diện.
    gap, tick, half = mm(1), mm(4), 2
    draw.rectangle((cx - half, y0 - gap - tick, cx + half, y0 - gap), fill=black)
    draw.rectangle((cx - half, y1 + gap, cx + half, y1 + gap + tick), fill=black)
    draw.rectangle((x0 - gap - tick, cy - half, x0 - gap, cy + half), fill=black)
    draw.rectangle((x1 + gap, cy - half, x1 + gap + tick, cy + half), fill=black)

    # Vạch 100 mm: tính từ mép ngoài của vạch đứng bên này đến mép ngoài vạch bên kia.
    ly = mm(284)
    lx0, lx1 = x0, x0 + mm(100) - 1
    draw.rectangle((lx0, ly - 2, lx1, ly + 2), fill=black)
    draw.rectangle((lx0, ly - mm(2), lx0 + 4, ly + mm(2)), fill=black)
    draw.rectangle((lx1 - 4, ly - mm(2), lx1, ly + mm(2)), fill=black)
    draw.text((lx0 + mm(3), ly - mm(1)), "Vạch này phải dài đúng 100 mm", font=font(3.2), fill=black, anchor="lb")
    draw.text((x1, ly - mm(3)), "In ở tỉ lệ 100%,", font=font(3.2), fill=black, anchor="rm")
    draw.text((x1, ly + mm(1.5)), "không chọn Vừa trang", font=font(3.2), fill=black, anchor="rm")
    return page


def png_bytes(img):
    out = io.BytesIO()
    img.save(out, "PNG", optimize=True)
    return out.getvalue()


def pdf_bytes(pages):
    out = io.BytesIO()
    # Ngày tạo cố định: nếu để Pillow tự ghi giờ hiện tại thì mỗi lần chạy ra một file khác.
    epoch = time.struct_time((2026, 12, 25, 0, 0, 0, 4, 359, 0))
    pages[0].save(out, "PDF", resolution=DPI, save_all=True, append_images=pages[1:], quality=92,
                  title="AR Laser Tag - marker căn chỉnh sân", creationDate=epoch, modDate=epoch)
    return out.getvalue()


def build():
    markers = {name: draw_marker(name) for name in ("A", "B")}
    files = {MARKER_DIR / f"ArenaMarker_{name}.png": png_bytes(img.resize(ASSET_SIZE, Image.LANCZOS))
             for name, img in markers.items()}
    files[PDF_PATH] = pdf_bytes([draw_page(name, img) for name, img in markers.items()])
    return files


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Tạo marker căn chỉnh sân và file PDF để in.")
    parser.add_argument("--check", action="store_true", help="chỉ kiểm tra file đang có, không ghi")
    args = parser.parse_args()

    ok = True
    for path, data in build().items():
        name = path.relative_to(ROOT).as_posix()
        if args.check:
            same = path.is_file() and path.read_bytes() == data
            ok &= same
            print(f"{'KHỚP ' if same else 'KHÁC '} {name}")
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
            print(f"Đã ghi {name} ({len(data):,} byte)")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
