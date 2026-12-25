#!/usr/bin/env python3
"""
Kiểm tra căn chỉnh trang 16 KB cho file APK hoặc AAB.

Chuẩn tham chiếu: https://developer.android.com/guide/practices/page-sizes

Với mỗi file .so trong lib/arm64-v8a và lib/x86_64:
  1. Phân tích ELF program headers:
     - PT_LOAD: p_align phải >= 16 384 (0x4000)
     - PT_GNU_RELRO: hoặc kết thúc (vaddr + memsz) tại bội số của 16 384,
       hoặc là phần cuối của PT_LOAD chứa nó (không có dữ liệu ghi được nằm sau
       trong cùng trang) – cùng quy tắc với cảnh báo của Android Studio
  2. Với .so không nén trong APK: offset dữ liệu trong ZIP phải là bội số 16 384

Dùng: check-16kb.py <file.apk|file.aab>
Mã thoát: 0 = tất cả đạt; 1 = có lỗi, hoặc không tìm thấy .so nào để kiểm tra
"""

import os
import struct
import sys
import zipfile

# ---------------------------------------------------------------------------
# Hằng số
# ---------------------------------------------------------------------------

PAGE_SIZE = 16384       # 16 KB

# ELF program header segment types
PT_LOAD       = 1
PT_GNU_RELRO  = 0x6474E552

# ELF class
ELFCLASS32 = 1
ELFCLASS64 = 2

# ELF data encoding
ELFDATA2LSB = 1  # little-endian
ELFDATA2MSB = 2  # big-endian


# ---------------------------------------------------------------------------
# Phân tích ELF
# ---------------------------------------------------------------------------

class ElfError(ValueError):
    pass


def _parse_elf_header(data: bytes):
    """
    Trả về tuple (endian_char, ei_class, e_phoff, e_phentsize, e_phnum).
    Ném ElfError nếu file không phải ELF hợp lệ hoặc không hỗ trợ.
    """
    if len(data) < 16:
        raise ElfError("File quá ngắn, không đủ để đọc ELF ident")

    if data[:4] != b"\x7fELF":
        raise ElfError("Magic number không phải ELF (\\x7fELF)")

    ei_class = data[4]
    ei_data  = data[5]

    if ei_class not in (ELFCLASS32, ELFCLASS64):
        raise ElfError(f"EI_CLASS không hợp lệ: {ei_class}")

    if ei_data == ELFDATA2LSB:
        endian = "<"
    elif ei_data == ELFDATA2MSB:
        endian = ">"
    else:
        raise ElfError(f"EI_DATA không hợp lệ: {ei_data}")

    if ei_class == ELFCLASS64:
        # ELF64 header: 64 byte
        # e_phoff    tại byte 32-39 (uint64)
        # e_phentsize tại byte 54-55 (uint16)
        # e_phnum    tại byte 56-57 (uint16)
        min_len = 58
        if len(data) < min_len:
            raise ElfError(f"File quá ngắn cho ELF64 header (cần {min_len} byte)")
        (e_phoff,)    = struct.unpack_from(endian + "Q", data, 32)
        (e_phentsize,) = struct.unpack_from(endian + "H", data, 54)
        (e_phnum,)    = struct.unpack_from(endian + "H", data, 56)
    else:
        # ELF32 header: 52 byte
        # e_phoff    tại byte 28-31 (uint32)
        # e_phentsize tại byte 42-43 (uint16)
        # e_phnum    tại byte 44-45 (uint16)
        min_len = 46
        if len(data) < min_len:
            raise ElfError(f"File quá ngắn cho ELF32 header (cần {min_len} byte)")
        (e_phoff,)    = struct.unpack_from(endian + "I", data, 28)
        (e_phentsize,) = struct.unpack_from(endian + "H", data, 42)
        (e_phnum,)    = struct.unpack_from(endian + "H", data, 44)

    return endian, ei_class, e_phoff, e_phentsize, e_phnum


def parse_program_headers(data: bytes):
    """
    Phân tích tất cả program headers của ELF.
    Trả về list dict:
      { p_type, p_flags, p_offset, p_vaddr, p_paddr, p_filesz, p_memsz, p_align }
    """
    endian, ei_class, e_phoff, e_phentsize, e_phnum = _parse_elf_header(data)

    if e_phnum == 0 or e_phoff == 0:
        return []

    headers = []
    for i in range(e_phnum):
        offset = e_phoff + i * e_phentsize
        if ei_class == ELFCLASS64:
            # Elf64_Phdr: 56 byte
            # p_type(4) p_flags(4) p_offset(8) p_vaddr(8)
            # p_paddr(8) p_filesz(8) p_memsz(8) p_align(8)
            if offset + 56 > len(data):
                raise ElfError(f"Program header {i} vượt quá kích thước file")
            vals = struct.unpack_from(endian + "IIQQQQQQ", data, offset)
            p_type, p_flags, p_offset, p_vaddr, p_paddr, p_filesz, p_memsz, p_align = vals
        else:
            # Elf32_Phdr: 32 byte
            # p_type(4) p_offset(4) p_vaddr(4) p_paddr(4)
            # p_filesz(4) p_memsz(4) p_flags(4) p_align(4)
            if offset + 32 > len(data):
                raise ElfError(f"Program header {i} vượt quá kích thước file")
            vals = struct.unpack_from(endian + "IIIIIIII", data, offset)
            p_type, p_offset, p_vaddr, p_paddr, p_filesz, p_memsz, p_flags, p_align = vals

        headers.append({
            "p_type":   p_type,
            "p_flags":  p_flags,
            "p_offset": p_offset,
            "p_vaddr":  p_vaddr,
            "p_filesz": p_filesz,
            "p_memsz":  p_memsz,
            "p_align":  p_align,
        })
    return headers


def check_so_elf(name: str, data: bytes) -> list:
    """
    Kiểm tra ELF headers của .so theo chuẩn căn chỉnh trang 16 KB.
    Trả về list chuỗi lỗi; rỗng nghĩa là đạt.
    """
    errors = []
    try:
        phdrs = parse_program_headers(data)
    except ElfError as exc:
        return [f"Lỗi phân tích ELF: {exc}"]

    # Kiểm tra PT_LOAD: p_align >= PAGE_SIZE
    load_segs = [h for h in phdrs if h["p_type"] == PT_LOAD]
    if not load_segs:
        errors.append("Không tìm thấy segment PT_LOAD trong ELF")
    for seg in load_segs:
        if seg["p_align"] < PAGE_SIZE:
            errors.append(
                f"PT_LOAD p_align = {seg['p_align']} (0x{seg['p_align']:x}) "
                f"< {PAGE_SIZE} (0x{PAGE_SIZE:x} = 16 KB)"
            )

    # Kiểm tra PT_GNU_RELRO: chỉ là lỗi khi điểm kết thúc lệch trang 16 KB VÀ
    # còn dữ liệu của cùng PT_LOAD nằm sau nó (phần đó sẽ bị khoá ghi nhầm).
    relro_segs = [h for h in phdrs if h["p_type"] == PT_GNU_RELRO]
    for seg in relro_segs:
        end = seg["p_vaddr"] + seg["p_memsz"]
        is_suffix = any(
            load["p_vaddr"] <= seg["p_vaddr"] and end >= load["p_vaddr"] + load["p_memsz"]
            for load in load_segs
        )
        if end % PAGE_SIZE != 0 and not is_suffix:
            errors.append(
                f"PT_GNU_RELRO kết thúc tại 0x{end:x}, "
                f"không căn chỉnh theo trang 16 KB "
                f"(cần là bội số của 0x{PAGE_SIZE:x})"
            )

    return errors


# ---------------------------------------------------------------------------
# Lấy offset dữ liệu trong ZIP
# ---------------------------------------------------------------------------

def get_zip_data_offset(zf: zipfile.ZipFile, info: zipfile.ZipInfo) -> int:
    """
    Tính offset thực của dữ liệu file trong ZIP bằng cách đọc local file header.

    Cấu trúc local file header (30 byte cố định):
      0-3  : chữ ký PK\\x03\\x04
      4-5  : version needed
      6-7  : general purpose bit flag
      8-9  : compression method
      10-11: last mod time
      12-13: last mod date
      14-17: CRC-32
      18-21: compressed size
      22-25: uncompressed size
      26-27: filename length
      28-29: extra field length
      30+  : filename, extra field, data
    """
    fp = zf.fp
    fp.seek(info.header_offset + 26)
    raw = fp.read(4)
    if len(raw) < 4:
        raise ValueError("Không đọc được filename/extra length từ local file header")
    fname_len, extra_len = struct.unpack("<HH", raw)
    return info.header_offset + 30 + fname_len + extra_len


# ---------------------------------------------------------------------------
# Kiểm tra APK/AAB
# ---------------------------------------------------------------------------

def check_archive(path: str):
    """
    Mở APK/AAB, kiểm tra mọi .so trong lib/arm64-v8a và lib/x86_64.
    Trả về (all_pass: bool, rows: list[(so_name, result_str, details)]).
    Không giải nén ra đĩa.
    """
    all_pass = True
    rows = []

    with zipfile.ZipFile(path, "r") as zf:
        for info in zf.infolist():
            name = info.filename

            # APK: lib/<abi>/x.so — AAB: <module>/lib/<abi>/x.so
            if not name.endswith(".so"):
                continue
            parts = name.split("/")
            if len(parts) < 3 or parts[-3] != "lib":
                continue
            if parts[-2] not in ("arm64-v8a", "x86_64"):
                continue

            so_errors = []

            # Đọc nội dung để kiểm tra ELF (không giải nén ra đĩa)
            with zf.open(info) as fh:
                so_data = fh.read()

            so_errors.extend(check_so_elf(name, so_data))

            # Kiểm tra offset ZIP chỉ với file không nén (STORED)
            if info.compress_type == zipfile.ZIP_STORED:
                try:
                    data_offset = get_zip_data_offset(zf, info)
                    if data_offset % PAGE_SIZE != 0:
                        so_errors.append(
                            f"Offset dữ liệu trong ZIP = {data_offset} "
                            f"(0x{data_offset:x}), không căn chỉnh 16 KB "
                            f"(cần là bội số của 0x{PAGE_SIZE:x})"
                        )
                except Exception as exc:
                    so_errors.append(f"Không đọc được local file header ZIP: {exc}")

            if so_errors:
                all_pass = False
                rows.append((name, "THẤT BẠI", so_errors))
            else:
                rows.append((name, "ĐẠT", []))

    return all_pass, rows


# ---------------------------------------------------------------------------
# In kết quả
# ---------------------------------------------------------------------------

def _shorten(path: str, max_len: int = 42) -> str:
    """Rút ngắn tên file nếu quá dài để in bảng."""
    base = path.split("/")[-1]
    if len(base) <= max_len:
        return base
    return "…" + base[-(max_len - 1):]


def print_results(archive_path: str, all_pass: bool, rows: list) -> None:
    col_w = 44
    print()
    print(f"Kiểm tra căn chỉnh trang 16 KB — {os.path.basename(archive_path)}")
    print("=" * 70)

    if not rows:
        print("  (Không tìm thấy .so nào trong lib/arm64-v8a hoặc lib/x86_64)")
        print("=" * 70)
        return

    print(f"  {'File .so':<{col_w}} Kết quả")
    print(f"  {'-' * col_w} --------")

    for name, result, errors in rows:
        short = _shorten(name, col_w)
        print(f"  {short:<{col_w}} {result}")
        for err in errors:
            # Thụt lề chi tiết lỗi
            for line in err.splitlines():
                print(f"    → {line}")

    print("=" * 70)
    if all_pass:
        print("KẾT QUẢ CUỐI: Tất cả đạt chuẩn căn chỉnh trang 16 KB.")
    else:
        print("KẾT QUẢ CUỐI: CÓ LỖI — Một hoặc nhiều .so chưa đạt chuẩn.")
    print()


# ---------------------------------------------------------------------------
# Điểm vào
# ---------------------------------------------------------------------------

def main():
    # Khi chuyển kết quả qua lệnh khác hoặc ra file, Windows dùng bảng mã không có chữ tiếng Việt.
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")

    if len(sys.argv) != 2:
        print(f"Dùng: {os.path.basename(sys.argv[0])} <file.apk|file.aab>", file=sys.stderr)
        sys.exit(1)

    path = sys.argv[1]

    if not os.path.isfile(path):
        print(f"Lỗi: Không tìm thấy file '{path}'", file=sys.stderr)
        sys.exit(1)

    try:
        all_pass, rows = check_archive(path)
    except zipfile.BadZipFile:
        print(f"Lỗi: '{path}' không phải file ZIP/APK/AAB hợp lệ.", file=sys.stderr)
        sys.exit(1)
    except Exception as exc:
        print(f"Lỗi không mong đợi: {exc}", file=sys.stderr)
        sys.exit(1)

    print_results(path, all_pass, rows)
    sys.exit(0 if all_pass and rows else 1)


if __name__ == "__main__":
    main()
