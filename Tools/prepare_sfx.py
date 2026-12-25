"""Tạo hiệu ứng âm thanh từ bộ Sci-Fi Sounds của Kenney (CC0).

    python Tools/prepare_sfx.py <thư mục Audio của bộ âm thanh>

Mỗi âm được cắt lặng ở đầu để không trễ, đổi cao độ, trộn lớp, lọc âm trầm mà loa điện thoại
không phát được rồi đưa về cùng độ to. Cần numpy, scipy và soundfile.
"""
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import butter, resample, sosfilt

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project", "Audio", "Weapons")

# Tên: (độ dài tối đa, độ to RMS dB, [(file, cao độ, âm lượng, trễ giây)])
SOUNDS = {
    "SFX_Fire_LaserPistol": (0.30, -15, [("laserSmall_001", 0.9, 1.0, 0), ("laserRetro_001", 1.1, 0.35, 0)]),
    "SFX_Fire_LaserRifle": (0.20, -16, [("laserSmall_003", 1.25, 1.0, 0), ("laserRetro_003", 0.8, 0.22, 0)]),
    "SFX_Fire_PlasmaGun": (0.50, -15, [("laserLarge_002", 1.15, 1.0, 0), ("laserSmall_002", 0.6, 0.8, 0)]),
    "SFX_Fire_EnergyCannon": (0.95, -13, [("laserLarge_001", 0.75, 1.0, 0), ("explosionCrunch_000", 0.85, 0.7, 0.01)]),
    "SFX_Fire_LaserSniper": (0.75, -14, [("laserLarge_004", 1.2, 0.9, 0), ("laserSmall_001", 0.55, 1.0, 0),
                                         ("laserRetro_000", 0.6, 0.25, 0)]),
    "SFX_Fire_DualLasers": (0.17, -16, [("laserSmall_002", 1.4, 1.0, 0), ("laserRetro_001", 1.5, 0.25, 0)]),
    "SFX_Blast_Plasma": (0.8, -15, [("explosionCrunch_002", 1.25, 1.0, 0), ("forceField_002", 1.5, 0.3, 0)]),
    "SFX_Blast_Cannon": (1.6, -13, [("explosionCrunch_002", 0.8, 1.0, 0), ("explosionCrunch_003", 1.0, 0.8, 0)]),
    "SFX_Impact": (0.2, -20, [("impactMetal_002", 1.5, 1.0, 0), ("laserSmall_003", 1.8, 0.4, 0)]),
    "SFX_TargetHit": (0.12, -18, [("impactMetal_004", 2.2, 1.0, 0), ("laserRetro_002", 1.6, 0.25, 0)]),
    "SFX_TargetBreak": (0.7, -15, [("explosionCrunch_002", 1.6, 0.8, 0), ("impactMetal_003", 1.4, 1.0, 0)]),
    "SFX_ReloadStart": (0.32, -21, [("impactMetal_004", 1.3, 1.0, 0), ("doorOpen_001", 0.4, 0.3, 0.02)]),
    "SFX_ReloadEnd": (0.35, -19, [("impactMetal_000", 1.7, 1.0, 0.0), ("laserRetro_004", 0.7, 0.18, 0.05)]),
    "SFX_ShieldHit": (0.28, -18, [("laserRetro_000", 1.7, 0.8, 0), ("impactMetal_001", 2.4, 1.0, 0), ("forceField_001", 3.0, 0.2, 0)]),
    "SFX_BossAlarm": (1.5, -15, [("laserRetro_004", 0.45, 1.0, 0), ("laserRetro_004", 0.45, 1.0, 0.45),
                                 ("laserRetro_004", 0.45, 1.0, 0.9), ("spaceEngineLow_001", 1.6, 0.5, 0)]),
    "SFX_BossShield": (0.7, -17, [("laserRetro_003", 0.5, 0.8, 0), ("doorClose_001", 1.0, 0.8, 0), ("forceField_003", 2.5, 0.25, 0)]),
    "SFX_BossShot": (0.6, -16, [("laserLarge_003", 0.8, 1.0, 0), ("slime_000", 1.0, 0.3, 0)]),
    "SFX_BossBreak": (2.2, -12, [("explosionCrunch_004", 0.7, 1.0, 0), ("explosionCrunch_001", 0.9, 0.9, 0.18),
                                 ("impactMetal_003", 0.8, 0.6, 0.3)]),
    "SFX_PlayerHit": (0.45, -14, [("laserRetro_002", 0.55, 0.9, 0), ("explosionCrunch_002", 1.8, 0.8, 0)]),
    "SFX_Switch": (0.28, -22, [("doorOpen_002", 0.42, 0.45, 0), ("impactMetal_002", 1.9, 1.0, 0.09)]),
}


def load(folder, name, pitch):
    data, rate = sf.read(os.path.join(folder, name + ".ogg"), always_2d=True)
    data = data.mean(axis=1)
    data = data[np.argmax(np.abs(data) > np.abs(data).max() * 0.02):]
    return resample(data, int(len(data) * RATE / rate / pitch))


def build(folder, length, loudness, layers):
    out = np.zeros(int(length * RATE))
    for name, pitch, gain, delay in layers:
        layer = load(folder, name, pitch)
        start = int(delay * RATE)
        count = min(len(layer), len(out) - start)
        out[start:start + count] += layer[:count] / np.abs(layer).max() * gain
    out = sosfilt(butter(2, 160, "highpass", fs=RATE, output="sos"), out)
    # Loa điện thoại yếu dưới 500 Hz nên nâng phần nghe được.
    out += 0.8 * sosfilt(butter(1, [700, 5000], "bandpass", fs=RATE, output="sos"), out)
    fade = int(min(length * 0.35, 0.25) * RATE)
    out[-fade:] *= np.linspace(1, 0, fade) ** 2
    attack = int(0.001 * RATE)
    out[:attack] *= np.linspace(0, 1, attack)

    # Độ to đo trên 0,15 giây to nhất; nén mềm để đỉnh không vượt ngưỡng.
    window = min(int(0.15 * RATE), len(out))
    power = np.convolve(out ** 2, np.ones(window) / window, "valid").max()
    out *= 10 ** (loudness / 20) / np.sqrt(power)
    return np.tanh(out / 0.95) * 0.95


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    os.makedirs(OUT, exist_ok=True)
    for name, (length, loudness, layers) in SOUNDS.items():
        data = build(sys.argv[1], length, loudness, layers)
        sf.write(os.path.join(OUT, name + ".wav"), data, RATE, subtype="PCM_16")
        spectrum = np.abs(np.fft.rfft(data)) ** 2
        freq = np.fft.rfftfreq(len(data), 1 / RATE)
        heard = spectrum[(freq > 500) & (freq < 8000)].sum() / spectrum.sum()
        print(f"[SFX] {name}: {length:.2f} s, đỉnh {np.abs(data).max():.2f}, "
              f"phần loa điện thoại phát được {heard:.0%}, đỉnh tới sau {np.abs(data).argmax() / RATE * 1000:.0f} ms")


if __name__ == "__main__":
    main()
