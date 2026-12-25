"""Chuẩn bị nhạc nền và tiếng bấm nút.

    python Tools/prepare_ui_audio.py <Audio của Interface Sounds> <nhạc menu .wav> <nhạc trận .wav>

Nhạc trận không lặp sẵn nên đoạn cuối được trộn chồng vào đoạn đầu. Cần numpy, scipy và soundfile.
"""
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

RATE = 44100
AUDIO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Audio")
CROSSFADE_SECONDS = 3.0

# Tên: (file gốc, đỉnh)
SOUNDS = {
    "UI_Click": ("click_003", 0.5),
    "UI_Back": ("back_002", 0.5),
    "UI_Error": ("error_004", 0.5),
    "UI_Count": ("select_002", 0.6),
    "UI_Start": ("confirmation_002", 0.7),
    "UI_Finish": ("confirmation_004", 0.7),
}


def load(path, mono):
    data, rate = sf.read(path, always_2d=True)
    if mono:
        data = data.mean(axis=1, keepdims=True)
    return data if rate == RATE else resample_poly(data, RATE, rate, axis=0)


def level(data, rms_db):
    data = data * 10 ** (rms_db / 20) / np.sqrt((data ** 2).mean())
    return np.tanh(data / 0.95) * 0.95


def trim(data):
    loud = np.nonzero(np.abs(data).max(axis=1) > 0.005)[0]
    return data[loud[0]:loud[-1] + 1]


def loop(data):
    count = int(CROSSFADE_SECONDS * RATE)
    t = np.linspace(0, np.pi / 2, count)[:, None]
    head = data[:count] * np.sin(t) + data[-count:] * np.cos(t)
    return np.concatenate([head, data[count:-count]])


def write_ogg(path, data):
    # Ghi từng khối: bộ mã hóa Vorbis của libsndfile bị tràn ngăn xếp với mảng quá dài.
    with sf.SoundFile(path, "w", RATE, data.shape[1], format="OGG", subtype="VORBIS") as f:
        for start in range(0, len(data), RATE):
            f.write(data[start:start + RATE])


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    for folder in ("UI", "Music"):
        os.makedirs(os.path.join(AUDIO, folder), exist_ok=True)
    for name, (source, peak) in SOUNDS.items():
        data = trim(load(os.path.join(sys.argv[1], source + ".ogg"), mono=True))
        sf.write(os.path.join(AUDIO, "UI", name + ".wav"), data / np.abs(data).max() * peak, RATE, subtype="PCM_16")
        print(f"[UI] {name}: {len(data) / RATE:.2f} s")
    for name, data, rms in (
            ("MUS_Menu", load(sys.argv[2], mono=False), -20),
            ("MUS_Battle", loop(trim(load(sys.argv[3], mono=False))), -19)):
        data = level(data, rms)
        write_ogg(os.path.join(AUDIO, "Music", name + ".ogg"), data)
        seam = np.abs(data[0] - data[-1]).max()
        print(f"[MUS] {name}: {len(data) / RATE:.1f} s, đỉnh {np.abs(data).max():.2f}, bước nhảy ở chỗ nối {seam:.3f}")


if __name__ == "__main__":
    main()
