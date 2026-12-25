"""Dựng sáu súng, bia, drone và boss của AR Laser Tag.

Chạy từ thư mục gốc project:
  blender --background --factory-startup --python Tools/blender/build_models.py -- [--preview thư_mục] [tên ...]
"""
import argparse
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import neon_kit  # noqa: E402
from neon_kit import (COPPER, DARK, LIGHT, MID, RUBBER, WHITE, Part, assemble, export_fbx, glow, ngon,  # noqa: E402
                      preview_material, reset_scene, rotation)

PROJECT = os.path.dirname(os.path.dirname(HERE))
MODELS = os.path.join(PROJECT, "Assets", "_Project", "Models")
SOURCE = os.path.join(PROJECT, "ArtSource", "Blender")

CYAN = "#00E5FF"
BLUE = "#3380FF"
PURPLE = "#B026FF"
ORANGE = "#FF8A00"
PALE = "#B0F6FF"
SIDES = (-1, 1)


# ── Chi tiết dùng chung ─────────────────────────────────────────────────

def add_grip(body, accent, z=0.0, scale=1.0, width=0.027):
    """Tay cầm nghiêng; điểm nắm là gốc tọa độ."""
    s = scale
    body.prism([(z - 0.047 * s, 0.024), (z + 0.002 * s, 0.024), (z - 0.006 * s, -0.012 * s), (z - 0.02 * s, -0.082 * s),
                (z - 0.066 * s, -0.082 * s), (z - 0.058 * s, -0.03 * s)], width, RUBBER, 0.004)
    body.prism([(z - 0.022 * s, -0.08 * s), (z - 0.064 * s, -0.08 * s), (z - 0.067 * s, -0.09 * s),
                (z - 0.022 * s, -0.09 * s)], width + 0.003, MID, 0.0015)
    for side in SIDES:
        x = side * width / 2
        for i in range(5):
            y = -0.008 - i * 0.0135 * s
            body.box((x, y, z - 0.029 * s - i * 0.0032 * s), (0.003, 0.006 * s, 0.03 * s), DARK, 0.0008, rot=(-14, 0, 0))
        body.box((x, -0.001, z - 0.013 * s), (0.0036, 0.004, 0.016), accent, 0.0006)


def add_trigger(body, z=0.012, y=0.022, size=0.045):
    body.prism([(z - 0.004, y), (z + 0.006, y), (z + 0.004, y - 0.012), (z + 0.007, y - 0.024), (z + 0.002, y - 0.024),
                (z - 0.003, y - 0.01)], 0.008, LIGHT, 0.0012)
    low = y - 0.032
    body.bar((0, low, z - 0.012), (0, low, z + size - 0.014), 0.012, 0.0035, DARK)
    body.bar((0, low, z + size - 0.015), (0, y + 0.002, z + size - 0.004), 0.012, 0.0035, DARK)


def add_rail(part, z0, z1, y, width=0.016, step=0.011):
    part.box((0, y, (z0 + z1) / 2), (width * 0.7, 0.004, z1 - z0), DARK, 0.0008)
    z = z0 + step * 0.4
    while z < z1 - step * 0.2:
        part.box((0, y + 0.0035, z), (width, 0.004, step * 0.55), MID, 0.0008)
        z += step


def add_vents(part, x, y, z0, count, step, look, height=0.014, tilt=-28):
    for side in SIDES:
        for i in range(count):
            part.box((side * x, y, z0 + i * step), (0.003, height, step * 0.42), look, 0.0006, rot=(tilt, 0, 0))


def add_strip(part, x, y, z0, z1, look, height=0.0035, depth=0.0022):
    for side in SIDES:
        part.box((side * x, y, (z0 + z1) / 2), (depth, height, z1 - z0), look, 0.0006)


def add_screws(part, x, points, r=0.0026):
    for side in SIDES:
        for y, z in points:
            part.screw((side * x, y, z), r)


# ── Súng ────────────────────────────────────────────────────────────────

def pistol_parts(color=CYAN, mirror_name=""):
    light = glow(color)
    body, slide, cell = Part("Body" + mirror_name), Part("Slide" + mirror_name, (0, 0.066, 0)), \
        Part("Magazine" + mirror_name, (0, 0.008, 0.083))
    body.prism([(-0.058, 0.03), (-0.045, 0.02), (0.118, 0.02), (0.142, 0.032), (0.142, 0.047), (-0.06, 0.047)],
               0.027, DARK, 0.0025)
    body.prism([(0.05, 0.022), (0.115, 0.022), (0.136, 0.033), (0.06, 0.034)], 0.031, MID, 0.0015)
    add_grip(body, light)
    add_trigger(body)
    # Nòng nằm dưới slide, có vòng sáng ở miệng.
    body.tube((0, 0.061, 0.10), (0, 0.061, 0.176), 0.0105, 0.0055, LIGHT, 18)
    body.tube((0, 0.061, 0.158), (0, 0.061, 0.166), 0.0122, 0.0095, light, 18)
    body.cyl((0, 0.061, 0.11), (0, 0.061, 0.168), 0.0056, glow(color, 0.6), 10)
    add_strip(body, 0.0138, 0.040, -0.035, 0.045, light, 0.003)
    add_screws(body, 0.0138, [(0.033, -0.045), (0.033, 0.05)])
    for side in SIDES:
        body.prism([(0.06, 0.004), (0.112, 0.004), (0.118, 0.022), (0.056, 0.022)], 0.004, MID, 0.001, side * 0.012)

    slide.prism([(-0.062, 0.049), (0.128, 0.049), (0.15, 0.058), (0.15, 0.07), (0.132, 0.082), (-0.046, 0.082),
                 (-0.064, 0.072)], 0.031, MID, 0.003)
    slide.prism([(-0.03, 0.079), (0.118, 0.079), (0.108, 0.087), (-0.022, 0.087)], 0.017, DARK, 0.0015)
    add_vents(slide, 0.0155, 0.065, -0.05, 5, 0.0075, DARK, 0.024, -20)
    add_strip(slide, 0.0156, 0.071, 0.0, 0.118, light, 0.0036)
    add_strip(slide, 0.0152, 0.057, 0.03, 0.125, DARK, 0.008)
    slide.box((0, 0.09, 0.108), (0.004, 0.008, 0.01), LIGHT, 0.001)
    slide.box((0, 0.0935, 0.1045), (0.0025, 0.0025, 0.0036), light, 0.0004)
    for side in SIDES:
        slide.box((side * 0.0055, 0.09, -0.042), (0.004, 0.008, 0.01), LIGHT, 0.001)

    # Pin năng lượng trước cò.
    cell.box((0, 0.008, 0.086), (0.019, 0.026, 0.044), DARK, 0.003)
    cell.box((0, 0.008, 0.086), (0.0215, 0.012, 0.03), light, 0.0015)
    for z in (0.074, 0.086, 0.098):
        cell.box((0, 0.008, z), (0.0225, 0.0145, 0.0022), DARK, 0.0005)
    cell.box((0, -0.007, 0.086), (0.021, 0.005, 0.047), MID, 0.0015)
    return [body, slide, cell], (0, 0.061, 0.178)


def laser_pistol():
    parts, muzzle = pistol_parts()
    return parts, {"Socket_Muzzle": muzzle, "Socket_Grip": (0, 0, 0), "Socket_Magazine": (0, 0.008, 0.083)}


def dual_lasers():
    parts, sockets = [], {"Socket_Grip": (0, 0, 0)}
    for suffix, color, side in (("_R", BLUE, 1), ("_L", PURPLE, -1)):
        built, muzzle = pistol_parts(color, suffix)
        move = Matrix.Translation((0.13 * side, 0, 0)) @ rotation(z=-7 * side)
        for part in built:
            # Cánh tản nhiệt phía ngoài giúp cặp súng khác hẳn súng lục đơn.
            if part.name.startswith("Slide"):
                for i in range(3):
                    part.box((side * 0.019, 0.066, 0.045 + i * 0.026), (0.01, 0.018 - i * 0.002, 0.018), WHITE, 0.002,
                             rot=(0, 18 * side, 0))
            part.bm.transform(move)
            part.pivot = move @ part.pivot
            parts.append(part)
        sockets["Socket_Muzzle" + suffix] = move @ Vector(muzzle)
    sockets["Socket_Magazine"] = (0, 0.008, 0.083)
    return parts, sockets


def laser_rifle():
    light = glow(BLUE)
    body, magazine, bolt = Part("Body"), Part("Magazine", (0, 0.0, 0.085)), Part("Bolt", (0, 0.083, 0.02))
    add_grip(body, light)
    add_trigger(body)
    # Thân dưới, thân trên và báng.
    body.prism([(-0.075, 0.026), (0.052, 0.022), (0.06, 0.012), (0.118, 0.012), (0.128, 0.03), (0.15, 0.05), (-0.09, 0.05)],
               0.034, DARK, 0.003)
    body.prism([(-0.095, 0.049), (0.19, 0.049), (0.205, 0.06), (0.2, 0.092), (0.16, 0.103), (-0.06, 0.103), (-0.1, 0.085)],
               0.04, MID, 0.004)
    body.prism([(-0.23, 0.062), (-0.09, 0.056), (-0.09, 0.088), (-0.225, 0.094)], 0.024, DARK, 0.003)
    body.prism([(-0.25, -0.01), (-0.225, -0.012), (-0.205, 0.05), (-0.12, 0.052), (-0.1, 0.06), (-0.12, 0.072), (-0.225, 0.098),
                (-0.25, 0.096)], 0.03, MID, 0.004)
    body.prism([(-0.262, -0.014), (-0.247, -0.014), (-0.247, 0.1), (-0.262, 0.1)], 0.034, RUBBER, 0.003)
    # Ốp nòng có rãnh sáng dài hai bên.
    body.prism([(0.185, 0.05), (0.36, 0.055), (0.385, 0.066), (0.385, 0.084), (0.355, 0.096), (0.185, 0.099)], 0.036, WHITE, 0.004)
    body.prism([(0.2, 0.041), (0.33, 0.046), (0.345, 0.056), (0.2, 0.054)], 0.026, DARK, 0.002)
    add_strip(body, 0.0183, 0.077, 0.2, 0.36, light, 0.0065)
    add_strip(body, 0.0183, 0.0855, 0.2, 0.345, DARK, 0.0025)
    add_strip(body, 0.0183, 0.0685, 0.2, 0.355, DARK, 0.0025)
    add_vents(body, 0.0182, 0.06, 0.215, 7, 0.018, DARK, 0.007, -30)
    # Nòng, bộ tản lửa.
    body.tube((0, 0.074, 0.37), (0, 0.074, 0.47), 0.0098, 0.005, LIGHT, 18)
    body.cyl((0, 0.074, 0.38), (0, 0.074, 0.462), 0.0051, glow(BLUE, 0.6), 10)
    body.tube((0, 0.074, 0.432), (0, 0.074, 0.482), 0.0145, 0.0085, DARK, 18, 0.002)
    for i in range(3):
        body.tube((0, 0.074, 0.441 + i * 0.013), (0, 0.074, 0.446 + i * 0.013), 0.0152, 0.013, light, 18, 0.0006)
    # Kính ngắm gọn trên ray.
    add_rail(body, -0.05, 0.18, 0.105)
    body.prism([(0.0, 0.112), (0.075, 0.112), (0.075, 0.12), (0.066, 0.146), (0.02, 0.146), (0.0, 0.128)], 0.03, DARK, 0.003)
    body.box((0, 0.131, 0.0735), (0.021, 0.02, 0.004), light, 0.001, rot=(18, 0, 0))
    body.box((0, 0.1475, 0.043), (0.018, 0.003, 0.03), MID, 0.001)
    # Đầu ốp và vít.
    add_strip(body, 0.0203, 0.062, -0.075, 0.04, light, 0.0035)
    add_vents(body, 0.0202, 0.085, 0.11, 4, 0.013, DARK, 0.018, -20)
    add_screws(body, 0.0204, [(0.093, -0.05), (0.093, 0.165), (0.057, 0.18)], 0.003)
    add_strip(body, 0.0152, 0.056, -0.242, -0.217, light, 0.045)

    magazine.prism([(0.066, 0.02), (0.112, 0.02), (0.125, -0.07), (0.08, -0.078)], 0.022, DARK, 0.003)
    for side in SIDES:
        magazine.prism([(0.08, 0.004), (0.101, 0.004), (0.111, -0.055), (0.09, -0.059)], 0.002, light, 0.0006, side * 0.0112)
        for i in range(3):
            magazine.box((side * 0.0118, -0.013 - i * 0.015, 0.093 + i * 0.003), (0.0022, 0.0025, 0.027), DARK, 0.0005)
    magazine.prism([(0.074, -0.07), (0.13, -0.062), (0.132, -0.072), (0.075, -0.082)], 0.027, MID, 0.0015)

    bolt.box((0.021, 0.083, 0.02), (0.006, 0.013, 0.065), LIGHT, 0.0015)
    bolt.cyl((0.02, 0.083, -0.002), (0.038, 0.083, -0.002), 0.0045, LIGHT, 10)
    bolt.box((0.0235, 0.083, 0.03), (0.003, 0.004, 0.035), light, 0.0006)
    return [body, magazine, bolt], {"Socket_Muzzle": (0, 0.074, 0.484), "Socket_Grip": (0, 0, 0),
                                    "Socket_Magazine": (0, 0.0, 0.085)}


def plasma_gun():
    light = glow(PURPLE)
    hot = glow("#E9B8FF")
    axis_y = 0.07
    body, core, magazine = Part("Body"), Part("Core", (0, axis_y, 0.175)), Part("Magazine", (0, 0.0, -0.075))
    add_grip(body, light)
    add_trigger(body)
    body.prism([(-0.11, 0.03), (0.06, 0.022), (0.1, 0.03), (0.1, 0.095), (0.07, 0.112), (-0.07, 0.112), (-0.13, 0.088),
                (-0.13, 0.05)], 0.046, DARK, 0.006)
    body.prism([(-0.095, 0.05), (0.075, 0.045), (0.085, 0.06), (0.08, 0.092), (-0.075, 0.097), (-0.105, 0.08)], 0.053, MID, 0.004)
    body.prism([(-0.06, 0.108), (0.055, 0.108), (0.04, 0.124), (-0.045, 0.124)], 0.022, MID, 0.003)
    add_strip(body, 0.0268, 0.072, -0.075, 0.03, light, 0.005)
    add_vents(body, 0.0268, 0.072, 0.045, 3, 0.012, DARK, 0.026, -20)
    add_screws(body, 0.027, [(0.09, -0.06), (0.053, -0.08), (0.053, 0.06)], 0.003)
    # Khung buồng plasma: hai vành và bốn thanh, để hở thấy lõi quay.
    body.tube((0, axis_y, 0.096), (0, axis_y, 0.118), 0.043, 0.016, MID, 24, 0.004)
    body.tube((0, axis_y, 0.114), (0, axis_y, 0.12), 0.036, 0.02, light, 24, 0.001)
    body.tube((0, axis_y, 0.23), (0, axis_y, 0.254), 0.043, 0.015, MID, 24, 0.004)
    body.tube((0, axis_y, 0.228), (0, axis_y, 0.234), 0.036, 0.02, light, 24, 0.001)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        x, y = math.cos(a) * 0.038, math.sin(a) * 0.038
        body.box((x, axis_y + y, 0.174), (0.0085, 0.0085, 0.125), WHITE, 0.0022, rot=(0, 0, 45 + 90 * k))
    # Miệng súng loe với ba càng dẫn plasma.
    body.lathe((0, axis_y, 0.25), (0, 0, 1), [(0, 0.014), (0, 0.032), (0.03, 0.026), (0.055, 0.024), (0.06, 0.021),
                                              (0.06, 0.014)], DARK, 24, closed=True)
    body.tube((0, axis_y, 0.292), (0, axis_y, 0.3), 0.0265, 0.022, light, 24, 0.001)
    body.cyl((0, axis_y, 0.25), (0, axis_y, 0.302), 0.0142, glow(PURPLE, 0.7), 16)
    for k in range(3):
        a = math.radians(90 + 120 * k)
        x, y = math.cos(a), math.sin(a)
        body.box((x * 0.029, axis_y + y * 0.029, 0.315), (0.009, 0.011, 0.07), LIGHT, 0.003, rot=(0, 0, 120 * k))
        body.box((x * 0.0235, axis_y + y * 0.0235, 0.335), (0.004, 0.003, 0.026), light, 0.0008, rot=(0, 0, 120 * k))
    # Ống dẫn dưới bụng.
    body.cyl((0, 0.026, 0.06), (0, 0.026, 0.235), 0.007, COPPER, 12)
    for z in (0.11, 0.15, 0.19, 0.23):
        body.tube((0, 0.026, z), (0, 0.026, z + 0.008), 0.0098, 0.006, DARK, 12)

    core.ball((0, axis_y, 0.175), 0.017, hot, 18, 10, 1.7, axis=(0, 0, 1))
    for k in range(3):
        core.torus((0, axis_y, 0.145 + 0.03 * k), (0.35 * math.cos(k * 2.1), 0.35 * math.sin(k * 2.1), 1), 0.0245, 0.0022,
                   light, 22, 6)
    core.cyl((0, axis_y, 0.118), (0, axis_y, 0.232), 0.004, hot, 8)

    # Bình plasma phía sau tay cầm.
    magazine.cyl((0, 0.0, -0.088), (0, 0.034, -0.088), 0.017, DARK, 16, chamfer=0.003)
    magazine.cyl((0, -0.036, -0.088), (0, 0.004, -0.088), 0.0145, light, 16, chamfer=0.003)
    for y in (-0.026, -0.014, -0.002):
        magazine.tube((0, y, -0.088), (0, y + 0.0035, -0.088), 0.0165, 0.013, DARK, 16)
    magazine.cyl((0, -0.048, -0.088), (0, -0.033, -0.088), 0.0175, MID, 16, chamfer=0.003)
    return [body, core, magazine], {"Socket_Muzzle": (0, axis_y, 0.352), "Socket_Grip": (0, 0, 0),
                                    "Socket_Magazine": (0, 0.0, -0.075)}


def energy_cannon():
    light = glow(ORANGE)
    hot = glow("#FFD08A")
    y0 = 0.085
    body, magazine = Part("Body"), Part("Magazine", (0, y0 - 0.02, -0.12))
    add_grip(body, light, scale=1.08, width=0.032)
    add_trigger(body)
    body.prism([(-0.16, 0.04), (-0.05, 0.022), (0.075, 0.022), (0.12, 0.034), (0.14, 0.06), (0.14, 0.12), (0.11, 0.142),
                (-0.1, 0.142), (-0.16, 0.12)], 0.072, DARK, 0.008)
    body.prism([(-0.12, 0.06), (0.1, 0.052), (0.115, 0.07), (0.112, 0.108), (0.09, 0.124), (-0.09, 0.124), (-0.13, 0.108)],
               0.084, MID, 0.006)
    body.prism([(-0.09, 0.138), (0.085, 0.138), (0.06, 0.165), (-0.06, 0.165)], 0.04, WHITE, 0.005)
    body.box((0, 0.1655, 0.0), (0.018, 0.004, 0.09), light, 0.001)
    add_strip(body, 0.0424, 0.09, -0.1, 0.0, light, 0.008)
    add_strip(body, 0.0424, 0.075, -0.1, 0.0, DARK, 0.004)
    add_vents(body, 0.0424, 0.088, 0.03, 5, 0.015, DARK, 0.036, -20)
    add_screws(body, 0.0426, [(0.114, -0.09), (0.114, 0.085), (0.065, -0.11)], 0.0042)
    # Nòng lớn và ba vòng cuộn mở ra khi bắn.
    body.tube((0, y0, 0.12), (0, y0, 0.165), 0.056, 0.03, MID, 28, 0.006)
    body.tube((0, y0, 0.16), (0, y0, 0.46), 0.031, 0.021, DARK, 24, 0.002)
    body.cyl((0, y0, 0.2), (0, y0, 0.452), 0.0215, glow(ORANGE, 0.55), 16)
    body.lathe((0, y0, 0.43), (0, 0, 1), [(0, 0.022), (0, 0.036), (0.012, 0.05), (0.05, 0.054), (0.058, 0.05), (0.058, 0.04),
                                          (0.03, 0.024)], MID, 28, closed=True)
    body.torus((0, y0, 0.4855), (0, 0, 1), 0.043, 0.0032, light, 28, 6)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        body.box((math.cos(a) * 0.044, y0 + math.sin(a) * 0.044, 0.295), (0.01, 0.01, 0.29), LIGHT, 0.0025,
                 rot=(0, 0, 45 + 90 * k))
    # Tay nắm trước.
    body.prism([(0.2, 0.034), (0.25, 0.034), (0.246, -0.022), (0.206, -0.022)], 0.028, RUBBER, 0.005)
    body.prism([(0.19, 0.03), (0.26, 0.03), (0.258, 0.044), (0.192, 0.044)], 0.034, MID, 0.003)

    rings = []
    for i, z in enumerate((0.215, 0.29, 0.365)):
        ring = Part(f"Ring{i + 1}", (0, y0, z))
        outer = 0.062 - i * 0.004
        ring.tube((0, y0, z - 0.013), (0, y0, z + 0.013), outer, 0.035, MID, 24, 0.004)
        ring.tube((0, y0, z - 0.0045), (0, y0, z + 0.0045), outer + 0.0018, outer - 0.004, light, 24, 0.001)
        for k in range(6):
            a = math.tau * k / 6 + 0.26
            ring.box((math.cos(a) * (outer + 0.001), y0 + math.sin(a) * (outer + 0.001), z), (0.008, 0.012, 0.022), COPPER,
                     0.002, rot=(0, 0, math.degrees(a)))
        rings.append(ring)

    magazine.cyl((0, y0 - 0.005, -0.21), (0, y0 - 0.005, -0.14), 0.042, DARK, 24, chamfer=0.006)
    magazine.tube((0, y0 - 0.005, -0.196), (0, y0 - 0.005, -0.166), 0.0445, 0.03, light, 24, 0.002)
    for k in range(8):
        a = math.tau * k / 8
        magazine.box((math.cos(a) * 0.044, y0 - 0.005 + math.sin(a) * 0.044, -0.181), (0.006, 0.009, 0.036), DARK, 0.0015,
                     rot=(0, 0, math.degrees(a)))
    magazine.cyl((0, y0 - 0.005, -0.222), (0, y0 - 0.005, -0.206), 0.03, MID, 20, chamfer=0.004)
    magazine.ball((0, y0 - 0.005, -0.222), 0.014, hot, 14, 6)
    return [body, magazine, *rings], {"Socket_Muzzle": (0, y0, 0.492), "Socket_Grip": (0, 0, 0),
                                      "Socket_Magazine": (0, y0 - 0.02, -0.12)}


def laser_sniper():
    light = glow(PALE)
    lens = glow("#3FD8FF", 0.8)
    y0 = 0.07
    body, magazine, rail = Part("Body"), Part("Magazine", (0, 0.01, 0.09)), Part("Bolt", (0, y0, 0.3))
    add_grip(body, light)
    add_trigger(body)
    body.prism([(-0.1, 0.03), (0.06, 0.022), (0.13, 0.026), (0.17, 0.046), (0.17, 0.085), (0.13, 0.096), (-0.08, 0.096),
                (-0.11, 0.08)], 0.032, DARK, 0.004)
    body.prism([(-0.08, 0.046), (0.15, 0.046), (0.16, 0.058), (0.15, 0.084), (-0.07, 0.086), (-0.09, 0.07)], 0.038, WHITE, 0.003)
    add_strip(body, 0.0193, 0.066, -0.06, 0.11, light, 0.0035)
    add_vents(body, 0.0193, 0.066, 0.122, 3, 0.01, DARK, 0.02, -20)
    # Báng khoét rỗng.
    body.prism([(-0.27, 0.07), (-0.1, 0.064), (-0.1, 0.086), (-0.27, 0.096)], 0.024, DARK, 0.003)
    body.prism([(-0.255, -0.012), (-0.23, -0.014), (-0.12, 0.034), (-0.1, 0.034), (-0.1, 0.05), (-0.125, 0.05), (-0.235, 0.008)],
               0.02, MID, 0.003)
    body.prism([(-0.275, -0.02), (-0.25, -0.02), (-0.245, 0.1), (-0.275, 0.1)], 0.03, MID, 0.004)
    body.prism([(-0.285, -0.022), (-0.272, -0.022), (-0.272, 0.102), (-0.285, 0.102)], 0.033, RUBBER, 0.003)
    body.prism([(-0.22, 0.094), (-0.12, 0.09), (-0.125, 0.104), (-0.215, 0.108)], 0.026, RUBBER, 0.004)
    # Nòng rất dài: hai ray song song kẹp một tia sáng.
    body.prism([(0.16, 0.044), (0.33, 0.05), (0.345, 0.056), (0.16, 0.056)], 0.024, MID, 0.002)
    for side, thick in ((1, 0.009), (-1, 0.009)):
        body.prism([(0.16, y0 + side * 0.0125 - thick / 2), (0.63, y0 + side * 0.0115 - thick / 2),
                    (0.66, y0 + side * 0.0095 - thick / 2), (0.66, y0 + side * 0.0095 + thick / 2),
                    (0.63, y0 + side * 0.0115 + thick / 2), (0.16, y0 + side * 0.0125 + thick / 2)], 0.017, DARK, 0.002)
    body.cyl((0, y0, 0.165), (0, y0, 0.655), 0.0042, light, 10)
    for i in range(5):
        z = 0.38 + i * 0.058
        body.box((0, y0, z), (0.021, 0.036, 0.012), LIGHT, 0.003)
    body.tube((0, y0, 0.645), (0, y0, 0.7), 0.0165, 0.0075, MID, 18, 0.003)
    body.tube((0, y0, 0.663), (0, y0, 0.669), 0.0174, 0.014, light, 18, 0.0008)
    body.tube((0, y0, 0.68), (0, y0, 0.686), 0.0174, 0.014, light, 18, 0.0008)
    body.cyl((0, y0, 0.65), (0, y0, 0.694), 0.0076, glow(PALE, 0.6), 12)
    # Ống ngắm.
    sy = 0.135
    add_rail(body, -0.05, 0.15, 0.098)
    for z in (0.0, 0.1):
        body.prism([(z - 0.009, 0.103), (z + 0.009, 0.103), (z + 0.007, 0.124), (z - 0.007, 0.124)], 0.017, MID, 0.0015)
        body.tube((0, sy, z - 0.008), (0, sy, z + 0.008), 0.0185, 0.013, MID, 18, 0.002)
    body.lathe((0, sy, -0.075), (0, 0, 1), [(0.004, 0.0), (0.004, 0.016), (0.0, 0.0165), (0.003, 0.02), (0.035, 0.02),
                                             (0.05, 0.0145), (0.15, 0.0145), (0.175, 0.024), (0.235, 0.0245), (0.238, 0.021),
                                             (0.23, 0.0205), (0.23, 0.0)], DARK, 22)
    body.cyl((0, sy, 0.15), (0, sy, 0.1565), 0.0203, lens, 22)
    body.cyl((0, sy, -0.0735), (0, sy, -0.0705), 0.0155, lens, 18)
    body.tube((0, sy, 0.118), (0, sy, 0.123), 0.0252, 0.02, light, 22, 0.0008)
    body.cyl((0, sy, 0.05), (0, sy + 0.026, 0.05), 0.009, MID, 14)
    body.cyl((0, sy, 0.05), (0.026, sy, 0.05), 0.009, MID, 14)
    # Chân chống gập.
    for side in SIDES:
        body.box((side * 0.013, 0.046, 0.4), (0.006, 0.006, 0.15), LIGHT, 0.0015, rot=(2, 0, 0))
    body.box((0, 0.049, 0.33), (0.034, 0.012, 0.02), DARK, 0.002)
    add_screws(body, 0.0193, [(0.078, -0.055), (0.053, 0.145)], 0.0028)

    magazine.prism([(0.066, 0.026), (0.12, 0.028), (0.122, -0.022), (0.072, -0.026)], 0.022, DARK, 0.003)
    for side in SIDES:
        magazine.box((side * 0.0113, 0.0, 0.0955), (0.002, 0.026, 0.03), light, 0.0008)
        magazine.box((side * 0.0118, 0.0, 0.0955), (0.002, 0.03, 0.004), DARK, 0.0006)
    magazine.prism([(0.066, -0.02), (0.128, -0.016), (0.128, -0.026), (0.067, -0.031)], 0.026, MID, 0.0015)

    rail.box((0, y0, 0.27), (0.026, 0.05, 0.075), MID, 0.005)
    rail.box((0, y0 + 0.0255, 0.27), (0.012, 0.004, 0.05), light, 0.001)
    for side in SIDES:
        for i in range(3):
            rail.box((side * 0.0132, y0, 0.25 + i * 0.02), (0.003, 0.032, 0.009), light if i == 1 else DARK, 0.001)
    return [body, magazine, rail], {"Socket_Muzzle": (0, y0, 0.703), "Socket_Grip": (0, 0, 0),
                                    "Socket_Magazine": (0, 0.01, 0.09)}


# ── Mục tiêu ────────────────────────────────────────────────────────────

def practice_board():
    """Mặt bia bán kính 0,30 m, khớp với vùng trúng đạn đang dùng. Mặt trước hướng +z."""
    board = Part("Board")
    board.tube((0, 0, -0.018), (0, 0, 0.012), 0.3, 0.262, MID, 48, 0.007)
    board.cyl((0, 0, -0.012), (0, 0, 0.004), 0.264, DARK, 48)
    for front, back, inner, outer, color in ((0.013, 0.0, 0.225, 0.255, CYAN), (0.013, 0.0, 0.125, 0.168, PURPLE)):
        board.tube((0, 0, back), (0, 0, front), outer, inner, glow(color), 48, 0.003)
    board.cyl((0, 0, 0), (0, 0, 0.016), 0.07, glow(ORANGE), 32, chamfer=0.004)
    board.tube((0, 0, 0), (0, 0, 0.019), 0.085, 0.071, LIGHT, 32, 0.003)
    # Chia mặt bia thành tám phần bằng nan mỏng và bốn kẹp ngoài vành.
    for k in range(8):
        a = math.tau * (k + 0.5) / 8
        board.box((math.cos(a) * 0.195, math.sin(a) * 0.195, 0.0035), (0.05, 0.006, 0.006), MID, 0.0015, rot=(0, 0, math.degrees(a)))
    for k in range(4):
        a = math.radians(45 + 90 * k)
        x, y = math.cos(a), math.sin(a)
        board.box((x * 0.28, y * 0.28, -0.002), (0.045, 0.075, 0.036), DARK, 0.006, rot=(0, 0, math.degrees(a)))
        board.box((x * 0.283, y * 0.283, 0.0165), (0.02, 0.045, 0.004), glow(CYAN), 0.001, rot=(0, 0, math.degrees(a)))
    # Lưng bia cũng sáng để nhìn từ phía sau vẫn thấy.
    board.tube((0, 0, -0.02), (0, 0, -0.01), 0.2, 0.17, glow(CYAN), 40, 0.002)
    board.cyl((0, 0, -0.03), (0, 0, -0.01), 0.075, MID, 28, chamfer=0.006)
    return [board], {}


def drone():
    """Drone sải khoảng 0,52 m, mắt nhìn về +z."""
    light, eye = glow(CYAN), glow(ORANGE)
    body = Part("Body")
    body.ball((0, 0, 0), 0.105, MID, 28, 14, 0.8)
    body.lathe((0, 0, 0), (0, 1, 0), [(-0.012, 0.08), (-0.012, 0.106), (-0.006, 0.113), (0.006, 0.113), (0.012, 0.106),
                                      (0.012, 0.08)], DARK, 28, closed=True)
    body.torus((0, 0, 0), (0, 1, 0), 0.1125, 0.0028, light, 32, 6)
    body.plate(ngon(6, 0.07), 0.02, WHITE, 0.005, Matrix.Translation((0, 0.08, -0.005)) @ rotation(x=90))
    body.box((0, 0.094, -0.005), (0.012, 0.006, 0.07), light, 0.0015)
    # Mắt.
    body.tube((0, -0.008, 0.075), (0, -0.008, 0.142), 0.046, 0.034, DARK, 24, 0.005)
    body.cyl((0, -0.008, 0.08), (0, -0.008, 0.126), 0.035, RUBBER, 24)
    body.ball((0, -0.008, 0.122), 0.022, eye, 18, 8, 0.6, axis=(0, 0, 1))
    body.torus((0, -0.008, 0.1265), (0, 0, 1), 0.0285, 0.0018, eye, 24, 6)
    # Hai nòng nhỏ dưới bụng.
    for side in SIDES:
        body.box((side * 0.034, -0.082, 0.03), (0.022, 0.024, 0.06), DARK, 0.004)
        body.tube((side * 0.034, -0.084, 0.055), (side * 0.034, -0.084, 0.115), 0.008, 0.004, LIGHT, 12)
        body.tube((side * 0.034, -0.084, 0.104), (side * 0.034, -0.084, 0.109), 0.0092, 0.007, eye, 12, 0.0006)
    # Ăng-ten đuôi.
    for side in SIDES:
        body.prism([(-0.09, 0.03), (-0.06, 0.05), (-0.13, 0.13), (-0.145, 0.125)], 0.007, DARK, 0.002, side * 0.03)
        body.ball((side * 0.03, 0.128, -0.139), 0.006, eye, 8, 6)
    parts, sockets = [body], {"Socket_Muzzle": (0, -0.084, 0.118), "Socket_Eye": (0, -0.008, 0.14)}
    for side, name in ((1, "R"), (-1, "L")):
        cx = side * 0.195
        body.box((side * 0.125, 0.0, -0.005), (0.06, 0.018, 0.034), DARK, 0.004)
        body.tube((cx, -0.02, -0.005), (cx, 0.02, -0.005), 0.076, 0.066, MID, 32, 0.004)
        body.torus((cx, 0.021, -0.005), (0, 1, 0), 0.071, 0.0026, light, 32, 6)
        body.torus((cx, -0.021, -0.005), (0, 1, 0), 0.071, 0.0026, light, 32, 6)
        for k in range(3):
            a = math.tau * k / 3
            body.box((cx + math.cos(a) * 0.036, -0.012, -0.005 - math.sin(a) * 0.036), (0.064, 0.006, 0.007), DARK, 0.0015,
                     rot=(0, math.degrees(a), 0))
        rotor = Part(f"Rotor_{name}", (cx, 0.004, -0.005))
        rotor.cyl((cx, -0.01, -0.005), (cx, 0.014, -0.005), 0.012, LIGHT, 14)
        for k in range(5):
            a = math.tau * k / 5
            rotor.box((cx + math.cos(a) * 0.036, 0.004, -0.005 - math.sin(a) * 0.036), (0.052, 0.0025, 0.015), LIGHT, 0.0008,
                      rot=(24, math.degrees(a), 0))
        parts.append(rotor)
    return parts, sockets


def boss():
    """Boss bay cao khoảng 1,1 m: lõi năng lượng, giáp, hai pháo và vòng quay."""
    light, eye, violet = glow(ORANGE), glow("#FF3B30"), glow(PURPLE)
    body = Part("Body")
    body.ball((0, 0, 0), 0.26, DARK, 32, 18)
    for side in SIDES:
        body.torus((side * 0.12, 0, 0), (1, 0, 0), 0.2305, 0.004, violet, 32, 6)
        body.torus((side * 0.2, 0, 0), (1, 0, 0), 0.166, 0.005, MID, 28, 6)
    # Mắt lớn.
    body.tube((0, 0.02, 0.17), (0, 0.02, 0.315), 0.135, 0.095, MID, 32, 0.012)
    body.tube((0, 0.02, 0.302), (0, 0.02, 0.32), 0.112, 0.098, light, 32, 0.003)
    body.cyl((0, 0.02, 0.19), (0, 0.02, 0.275), 0.097, RUBBER, 32)
    body.ball((0, 0.02, 0.268), 0.06, eye, 24, 10, 0.55, axis=(0, 0, 1))
    body.torus((0, 0.02, 0.2765), (0, 0, 1), 0.078, 0.004, eye, 32, 6)
    for k in range(6):
        a = math.tau * k / 6 + math.tau / 12
        body.box((math.cos(a) * 0.137, 0.02 + math.sin(a) * 0.137, 0.268), (0.022, 0.05, 0.08), DARK, 0.006,
                 rot=(0, 0, math.degrees(a)))
    # Giáp đầu, sừng và giáp cằm.
    body.prism([(-0.2, 0.17), (0.06, 0.235), (0.2, 0.175), (0.24, 0.19), (0.12, 0.285), (-0.05, 0.31), (-0.24, 0.23)], 0.2, WHITE, 0.014)
    body.prism([(-0.18, 0.29), (0.05, 0.3), (0.13, 0.275), (0.02, 0.35), (-0.24, 0.43)], 0.03, MID, 0.007)
    body.prism([(-0.1, 0.302), (0.03, 0.302), (0.0, 0.325), (-0.12, 0.345)], 0.038, light, 0.003)
    for side in SIDES:
        body.prism([(-0.16, 0.2), (0.0, 0.23), (0.02, 0.26), (-0.22, 0.4), (-0.28, 0.42), (-0.24, 0.32)], 0.03, MID, 0.007, side * 0.135)
        body.prism([(-0.17, 0.27), (-0.05, 0.262), (-0.2, 0.355)], 0.035, light, 0.003, side * 0.135)
        body.prism([(0.05, -0.17), (0.2, -0.13), (0.23, -0.16), (0.1, -0.29), (-0.06, -0.33), (-0.06, -0.22)], 0.04, WHITE, 0.01, side * 0.075)
        for i in range(3):
            body.box((side * 0.1, -0.205 - i * 0.03, 0.125 - i * 0.035), (0.012, 0.012, 0.055), light, 0.003, rot=(38, 0, 0))
    # Động cơ đẩy dưới.
    body.lathe((0, -0.2, -0.04), (0, -1, 0), [(0, 0.05), (0, 0.12), (0.07, 0.13), (0.14, 0.09), (0.15, 0.08), (0.1, 0.05)], MID, 28, closed=True)
    body.cyl((0, -0.33, -0.04), (0, -0.25, -0.04), 0.075, violet, 24)
    body.torus((0, -0.27, -0.04), (0, 1, 0), 0.131, 0.005, violet, 32, 6)
    # Lưng: hai bình năng lượng.
    for side in SIDES:
        body.cyl((side * 0.09, -0.12, -0.25), (side * 0.09, 0.16, -0.25), 0.05, MID, 20, chamfer=0.012)
        for y in (-0.06, 0.0, 0.06, 0.12):
            body.tube((side * 0.09, y, -0.25), (side * 0.09, y + 0.022, -0.25), 0.053, 0.045, violet, 20, 0.002)
    parts = [body]
    sockets = {"Socket_Eye": (0, 0.02, 0.32)}
    for side, name in ((1, "R"), (-1, "L")):
        cx = side * 0.42
        body.box((side * 0.29, 0.02, 0), (0.12, 0.07, 0.09), MID, 0.012)
        body.cyl((side * 0.24, 0.02, 0), (side * 0.35, 0.02, 0), 0.055, DARK, 20, chamfer=0.008)
        arm = Part(f"Cannon_{name}", (side * 0.36, 0.02, 0))
        arm.box((cx, 0.02, 0.0), (0.11, 0.15, 0.24), DARK, 0.018)
        arm.prism([(-0.17, 0.05), (0.08, 0.09), (0.15, 0.06), (0.1, 0.16), (-0.06, 0.2), (-0.22, 0.17)], 0.15, WHITE, 0.014, cx + side * 0.01)
        arm.prism([(-0.13, 0.11), (0.05, 0.12), (0.03, 0.155), (-0.1, 0.17)], 0.158, light, 0.004, cx + side * 0.01)
        arm.tube((cx, 0.0, 0.1), (cx, 0.0, 0.36), 0.045, 0.028, MID, 20, 0.006)
        arm.cyl((cx, 0.0, 0.12), (cx, 0.0, 0.345), 0.0285, glow(ORANGE, 0.6), 14)
        for i in range(3):
            arm.tube((cx, 0.0, 0.18 + i * 0.05), (cx, 0.0, 0.2 + i * 0.05), 0.054, 0.04, DARK, 20, 0.004)
        arm.tube((cx, 0.0, 0.335), (cx, 0.0, 0.352), 0.05, 0.04, light, 20, 0.003)
        for y in (-0.02, 0.03):
            arm.screw((cx + side * 0.055, y, -0.07), 0.012, axis=(1, 0, 0), depth=0.005)
        parts.append(arm)
        sockets[f"Socket_Muzzle_{name}"] = (cx, 0.0, 0.365)
    ring = Part("Ring", (0, -0.165, 0))
    for k in range(8):
        a = math.tau * k / 8
        pose = Matrix.Translation((math.cos(a) * 0.37, -0.165, math.sin(a) * 0.37)) @ rotation(y=90 - math.degrees(a))
        ring.plate([(-0.09, -0.018), (0.09, -0.018), (0.075, 0.022), (-0.075, 0.022)], 0.018, MID, 0.005, pose)
        ring.plate([(-0.055, -0.004), (0.055, -0.004), (0.05, 0.006), (-0.05, 0.006)], 0.022, violet, 0.002, pose)
    parts.append(ring)
    return parts, sockets


def floating_orb():
    """Mục tiêu nổi: lõi sáng trong hai vành quay, bán kính khoảng 0,17 m."""
    core = Part("Body")
    core.ball((0, 0, 0), 0.085, glow(CYAN), 28, 14)
    for k in range(6):
        a = math.tau * k / 6
        core.box((math.cos(a) * 0.09, 0, -math.sin(a) * 0.09), (0.022, 0.05, 0.03), DARK, 0.004, rot=(0, math.degrees(a), 0))
    for y in SIDES:
        core.cyl((0, y * 0.07, 0), (0, y * 0.1, 0), 0.045, MID, 24, chamfer=0.008)
        core.cyl((0, y * 0.095, 0), (0, y * 0.106, 0), 0.02, glow(PURPLE), 16, chamfer=0.003)
    outer = Part("Ring")
    outer.tube((0, -0.013, 0), (0, 0.013, 0), 0.17, 0.148, MID, 40, 0.005)
    outer.torus((0, 0.014, 0), (0, 1, 0), 0.159, 0.004, glow(PURPLE), 40, 6)
    outer.torus((0, -0.014, 0), (0, 1, 0), 0.159, 0.004, glow(PURPLE), 40, 6)
    for k in range(4):
        a = math.tau * k / 4
        outer.box((math.cos(a) * 0.16, 0, -math.sin(a) * 0.16), (0.034, 0.042, 0.05), WHITE, 0.006, rot=(0, math.degrees(a), 0))
    return [core, outer], {}


def hologram():
    """Nửa người máy cao khoảng 0,66 m, tâm ở ngực. Vẽ bằng shader hình chiếu nên không cần chi tiết màu."""
    look = glow(CYAN)
    body = Part("Body")
    body.ball((0, 0.215, 0), 0.09, look, 24, 14, 1.2)
    body.box((0, 0.215, 0.07), (0.12, 0.035, 0.05), look, 0.01)
    body.cyl((0, 0.08, 0), (0, 0.14, 0), 0.04, look, 20)
    chest = [(-0.13, 0.09), (0.13, 0.09), (0.19, 0.03), (0.1, -0.16), (-0.1, -0.16), (-0.19, 0.03)]
    body.plate(chest, 0.15, look, 0.02)
    body.cyl((0, 0, 0.07), (0, 0, 0.095), 0.045, look, 28, chamfer=0.006)
    body.box((0, -0.205, 0), (0.15, 0.06, 0.11), look, 0.015)
    body.cyl((0, -0.33, 0), (0, -0.25, 0), 0.02, look, 24, r1=0.07)
    for side in SIDES:
        body.ball((side * 0.225, 0.045, 0), 0.062, look, 20, 12)
        body.cyl((side * 0.24, 0.0, 0), (side * 0.255, -0.17, 0.01), 0.038, look, 18, r1=0.03, chamfer=0.006)
    return [body], {}


def boss_orb():
    """Cầu năng lượng của boss: lõi cam và gai tối để không lẫn với mục tiêu nổi."""
    body = Part("Body")
    body.ball((0, 0, 0), 0.085, glow(ORANGE), 24, 12)
    for axis in ((1, 0, 0), (0, 1, 0), (0, 0, 1)):
        body.torus((0, 0, 0), axis, 0.088, 0.007, DARK, 28, 6)
    for x in SIDES:
        for y in SIDES:
            for z in SIDES:
                near, far = 0.075 / math.sqrt(3), 0.15 / math.sqrt(3)
                body.cyl((x * near, y * near, z * near), (x * far, y * far, z * far), 0.022, glow("#FF3B30"), 8, r1=0.002)
    return [body], {}


CATALOG = {
    "SM_Weapon_LaserPistol": (laser_pistol, "Weapons", 6000, 0.03, 1.3),
    "SM_Weapon_LaserRifle": (laser_rifle, "Weapons", 6000, 0.03, 0.95),
    "SM_Weapon_PlasmaGun": (plasma_gun, "Weapons", 6000, 0.035, 0.82),
    "SM_Weapon_EnergyCannon": (energy_cannon, "Weapons", 6000, 0.045, 0.62),
    "SM_Weapon_LaserSniper": (laser_sniper, "Weapons", 6000, 0.03, 0.85),
    "SM_Weapon_DualLasers": (dual_lasers, "Weapons", 6000, 0.03, 0.8),
    "SM_Target_Board": (practice_board, "Targets", 4000, 0.05, 0.9),
    "SM_Target_Drone": (drone, "Targets", 6000, 0.06, 0.8),
    "SM_Target_Boss": (boss, "Targets", 12000, 0.14, 0.9),
    "SM_Target_Orb": (floating_orb, "Targets", 4000, 0.05, 0.9),
    "SM_Target_Hologram": (hologram, "Targets", 4000, 0.05, 0.9),
    "SM_Target_BossOrb": (boss_orb, "Targets", 3000, 0.05, 0.9),
}


# ── Ảnh xem thử ─────────────────────────────────────────────────────────

def render(root, path, direction, size=(900, 600), transparent=False):
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.film_transparent = transparent
    scene.view_settings.view_transform = "Standard"
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
        scene.world.use_nodes = True
        background = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
        background.inputs[0].default_value = (0.2, 0.24, 0.34, 1)
        background.inputs[1].default_value = 1.1
        for energy, rot in ((3.5, (50, 0, 40)), (2.0, (60, 0, -120)), (1.2, (120, 0, 10))):
            lamp = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
            lamp.data.energy = energy
            lamp.rotation_euler = [math.radians(v) for v in rot]
            scene.collection.objects.link(lamp)
    bpy.context.view_layer.update()
    corners = [obj.matrix_world @ Vector(c) for obj in root.children if obj.type == "MESH" for c in obj.bound_box]
    if scene.camera is None:
        scene.camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
        scene.collection.objects.link(scene.camera)
    camera = scene.camera
    camera.data.type = "ORTHO"
    x, y, z = direction
    back = Vector((-x, -z, y)).normalized()  # hướng từ vật tới máy ảnh, đổi từ hệ Unity
    camera.rotation_euler = back.to_track_quat("Z", "Y").to_euler()
    bpy.context.view_layer.update()
    inverse = camera.matrix_world.to_3x3().inverted()
    local = [inverse @ c for c in corners]
    low = [min(p[i] for p in local) for i in range(3)]
    high = [max(p[i] for p in local) for i in range(3)]
    middle = Vector([(a + b) / 2 for a, b in zip(low, high)])
    camera.location = camera.matrix_world.to_3x3() @ middle + back * 5
    camera.data.ortho_scale = 1.08 * max(high[0] - low[0], (high[1] - low[1]) * size[0] / size[1])
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", help="chỉ dựng và chụp ảnh vào thư mục này, không ghi vào project")
    parser.add_argument("names", nargs="*")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])

    failed = False
    for name, (build, folder, budget, reach, detail) in CATALOG.items():
        if args.names and not any(n.lower() in name.lower() for n in args.names):
            continue
        reset_scene()
        neon_kit.detail = detail
        parts, sockets = build()
        root, triangles = assemble(name, parts, sockets, preview_material(), reach)
        print(f"[MODEL] {name}: {triangles} tam giác, {len(parts)} mesh" + ("  VƯỢT NGÂN SÁCH" if triangles > budget else ""))
        failed |= triangles > budget
        if args.preview:
            front = folder == "Targets"
            render(root, os.path.join(args.preview, f"{name}_a.png"), (0.5, 0.35, 1.0) if front else (1.0, 0.35, 0.45))
            render(root, os.path.join(args.preview, f"{name}_b.png"), (0.8, 0.4, -0.8) if front else (-0.45, 0.6, -1.0))
            continue
        os.makedirs(os.path.join(MODELS, folder), exist_ok=True)
        os.makedirs(SOURCE, exist_ok=True)
        export_fbx(root, os.path.join(MODELS, folder, f"{name}.fbx"))
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE, f"{name}.blend"), compress=True)
        if folder == "Weapons":
            icons = os.path.join(PROJECT, "Assets", "_Project", "Art", "WeaponIcons")
            os.makedirs(icons, exist_ok=True)
            render(root, os.path.join(icons, f"{name.replace('SM_Weapon_', 'T_Icon_')}.png"), (1.0, 0.18, 0.25), (512, 512), True)
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
