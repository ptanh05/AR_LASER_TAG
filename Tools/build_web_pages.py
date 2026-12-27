"""Tạo các trang web công khai của game từ những file Markdown trong Documentation/.

Trang tạo ra không cần mạng, không có mã theo dõi, chép lên dịch vụ web tĩnh nào cũng chạy.
Script chỉ tạo file trên máy, không đăng đi đâu.

    python Tools/build_web_pages.py                              # bản nháp, còn chỗ trống được tô vàng
    python Tools/build_web_pages.py --name "..." --email "..."   # bản để đăng

Chỉ hiểu phần Markdown mà các trang này dùng: tiêu đề, đoạn văn, danh sách, chữ đậm, liên kết, ảnh.
Khung trích dẫn (>) là ghi chú nội bộ nên bị bỏ. Phần sau dòng --- là tiếng Anh.
"""

import argparse
import html
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "Documentation"
NAME, EMAIL = "[TÊN NHÀ PHÁT TRIỂN]", "[EMAIL LIÊN HỆ]"

PAGES = {
    "index.html": DOCS / "Web/index.md",
    "marker.html": DOCS / "Web/marker.md",
    "xoa-du-lieu.html": DOCS / "Web/xoa-du-lieu.md",
    "quyen-rieng-tu.html": DOCS / "PRIVACY_POLICY.md",
}
FILES = {
    "arena-markers-a4.pdf": DOCS / "Print/arena-markers-a4.pdf",
    "marker-a.png": ROOT / "Assets/_Project/Art/Markers/ArenaMarker_A.png",
    "icon.png": ROOT / "Store/icon_512.png",
    "feature.png": ROOT / "Store/feature_1024x500.png",
}
SCREEN_MARKER = DOCS / "Print/marker-a-man-hinh.html"
SCREEN_MARKER_IMAGE = "../../Assets/_Project/Art/Markers/ArenaMarker_A.png"

TEMPLATE = """<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{title}</title>
<link rel="icon" href="icon.png">
<style>
:root {{ color-scheme: light dark; --bg: #fff; --ink: #1b2233; --soft: #566079; --line: #d9deea; --link: #0b62c4; }}
@media (prefers-color-scheme: dark) {{ :root {{ --bg: #10141f; --ink: #e8ecf6; --soft: #a5afc6; --line: #2b3348; --link: #7cc0ff; }} }}
body {{ margin: 0; background: var(--bg); color: var(--ink); font: 17px/1.65 system-ui, "Segoe UI", Roboto, sans-serif; }}
header, main, footer {{ max-width: 44rem; margin: 0 auto; padding: 1rem 1.25rem; overflow-wrap: break-word; }}
header {{ display: flex; flex-wrap: wrap; gap: .25rem 1.25rem; border-bottom: 1px solid var(--line); }}
header a, footer a {{ padding: .35rem 0; }}
footer {{ border-top: 1px solid var(--line); color: var(--soft); font-size: .9rem; }}
h1 {{ font-size: 1.8rem; line-height: 1.25; }}
h2 {{ font-size: 1.25rem; margin-top: 2rem; }}
a {{ color: var(--link); }}
img {{ max-width: 100%; height: auto; border-radius: 8px; }}
section {{ margin-top: 3rem; border-top: 1px solid var(--line); }}
mark {{ background: #ffe066; color: #1b2233; }}
.nhap {{ background: #ffe066; color: #1b2233; padding: .6rem 1.25rem; text-align: center; }}
</style>
</head>
<body>
{draft}<header><a href="index.html">AR Laser Tag</a><a href="marker.html">Marker</a><a href="xoa-du-lieu.html">Xóa dữ liệu</a><a href="quyen-rieng-tu.html">Quyền riêng tư</a></header>
<main>
{body}
</main>
<footer>AR Laser Tag, {name}</footer>
</body>
</html>
"""


def inline(text):
    text = html.escape(text, quote=False)
    text = re.sub(r"!\[([^\]]*)\]\(([^)\s]+)\)", r'<img src="\2" alt="\1">', text)
    text = re.sub(r"\[([^\]]+)\]\(([^)\s]+)\)", r'<a href="\2">\1</a>', text)
    return re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", text)


def to_html(markdown):
    out, english = [], False
    for block in re.split(r"\n\s*\n", markdown.strip()):
        lines = block.strip().split("\n")
        first = lines[0]
        if first.startswith(">"):
            continue
        if first == "---":
            out.append('<section lang="en">')
            english = True
        elif heading := re.match(r"(#{1,3}) (.+)", first):
            if len(lines) > 1:
                raise ValueError(f"Thiếu dòng trống sau tiêu đề: {first}")
            level = len(heading[1])
            out.append(f"<h{level}>{inline(heading[2])}</h{level}>")
        elif first.startswith("- ") or re.match(r"\d+\. ", first):
            tag, mark = ("ul", r"- ") if first.startswith("- ") else ("ol", r"\d+\. ")
            if not all(re.match(mark, line) for line in lines):
                raise ValueError(f"Danh sách lẫn dòng khác kiểu: {first}")
            items = "".join(f"<li>{inline(re.sub('^' + mark, '', line))}</li>\n" for line in lines)
            out.append(f"<{tag}>\n{items}</{tag}>")
        else:
            out.append(f"<p>{inline(' '.join(lines))}</p>")
    if english:
        out.append("</section>")
    return "\n".join(out)


def fill(page, name, email):
    link = f'<a href="mailto:{html.escape(email)}">{html.escape(email)}</a>' if email else f"<mark>{EMAIL}</mark>"
    return page.replace(NAME, html.escape(name) if name else f"<mark>{NAME}</mark>").replace(EMAIL, link)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Tạo các trang web công khai của game.")
    parser.add_argument("--name", help="tên nhà phát triển, giống tên trên Google Play")
    parser.add_argument("--email", help="email liên hệ, ai cũng xem được")
    parser.add_argument("--out", type=Path, help="mặc định: Builds/Web, bản nháp: Builds/Web-nhap")
    args = parser.parse_args()
    if bool(args.name) != bool(args.email):
        parser.error("cần cả --name và --email")
    if args.email and not re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s]+", args.email):
        parser.error("email không hợp lệ")

    draft = not args.name
    out = args.out or ROOT / ("Builds/Web-nhap" if draft else "Builds/Web")
    out.mkdir(parents=True, exist_ok=True)

    pages = {}
    for target, source in PAGES.items():
        body = to_html(source.read_text(encoding="utf-8"))
        title = html.unescape(re.sub(r"<[^>]+>", "", re.search(r"<h1>(.+?)</h1>", body)[1]))
        banner = '<div class="nhap">BẢN NHÁP: chưa điền tên nhà phát triển và email, chưa đăng được.</div>\n' if draft else ""
        page = TEMPLATE.format(title=html.escape(title), draft=banner, body=body, name=NAME)
        pages[target] = fill(page, args.name, args.email)

    screen = SCREEN_MARKER.read_text(encoding="utf-8")
    if screen.count(SCREEN_MARKER_IMAGE) != 1:
        raise ValueError(f"{SCREEN_MARKER.name}: không tìm thấy đường dẫn ảnh marker")
    pages["marker-man-hinh.html"] = screen.replace(SCREEN_MARKER_IMAGE, "marker-a.png")

    made = set(pages) | set(FILES)
    for target, page in pages.items():
        for link in re.findall(r'(?:href|src)="([^"]+)"', page):
            if not re.match(r"https://|mailto:", link) and link not in made:
                raise ValueError(f"{target}: liên kết hỏng tới {link}")

    for target, page in pages.items():
        (out / target).write_text(page, encoding="utf-8", newline="\n")
    for target, source in FILES.items():
        shutil.copyfile(source, out / target)

    print(f"{'Bản nháp' if draft else 'Bản để đăng'}: {len(made)} file trong {out}")


if __name__ == "__main__":
    main()
