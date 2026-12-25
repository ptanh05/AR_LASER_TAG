"""Bộ khối dựng model cho AR Laser Tag.

Mọi tọa độ viết theo hệ của Unity (x phải, y lên, z trước, mét) và chỉ đổi sang hệ Blender khi xuất.
Mỗi mặt mang màu trong Vertex Color, độ sáng và độ kim loại trong UV0, bóng tiếp xúc trong alpha,
nên mọi model dùng chung một vật liệu và không cần texture.
"""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

AO_RAYS = 40

# Hệ số số cạnh của khối tròn, để model nhiều khối tròn vẫn vừa ngân sách tam giác.
detail = 1.0


def style(hex_color, metal=0.5, emit=0.0):
    rgb = tuple(int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return rgb, emit, metal


DARK = style("#1B2131", 0.55)
MID = style("#3B4660", 0.7)
LIGHT = style("#97A6C2", 0.9)
WHITE = style("#D3DCEA", 0.25)
RUBBER = style("#0C0E15", 0.05)
COPPER = style("#C8803C", 0.95)


def glow(hex_color, emit=1.0):
    return style(hex_color, 0.0, emit)


class Part:
    """Một mesh; pivot là tâm quay hoặc trượt khi chuyển động."""

    def __init__(self, name, pivot=(0, 0, 0)):
        self.name = name
        self.pivot = Vector(pivot)
        self.bm = bmesh.new()
        self.color = self.bm.loops.layers.float_color.new("Col")
        self.uv = self.bm.loops.layers.uv.new("UVMap")

    def _add(self, source, look, bevel=0.0, matrix=None):
        bmesh.ops.recalc_face_normals(source, faces=source.faces)
        if bevel > 0:
            bmesh.ops.bevel(source, geom=list(source.edges), offset=bevel, offset_type="OFFSET",
                            segments=1, profile=0.5, affect="EDGES", clamp_overlap=True)
        if matrix is not None:
            source.transform(matrix)
            bmesh.ops.recalc_face_normals(source, faces=source.faces)
        mesh = bpy.data.meshes.new("tmp")
        source.to_mesh(mesh)
        source.free()
        first = len(self.bm.faces)
        self.bm.from_mesh(mesh)
        bpy.data.meshes.remove(mesh)
        self.bm.faces.ensure_lookup_table()
        rgb, emit, metal = look
        for face in self.bm.faces[first:]:
            for loop in face.loops:
                loop[self.color] = (*rgb, 1.0)
                loop[self.uv].uv = (emit, metal)

    def box(self, center, size, look, bevel=0.0015, rot=None):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bm.transform(Matrix.Diagonal((*size, 1)))
        matrix = Matrix.Translation(center)
        if rot is not None:
            matrix = matrix @ rotation(*rot)
        self._add(bm, look, min(bevel, min(size) * 0.3), matrix)

    def prism(self, profile, width, look, bevel=0.002, x=0.0):
        """Đùn đường viền nhìn ngang (z, y) theo chiều rộng x."""
        bm = bmesh.new()
        rings = [[bm.verts.new((x + s * width / 2, y, z)) for z, y in profile] for s in (-1, 1)]
        for ring in rings:
            bm.faces.new(ring)
        n = len(profile)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
        self._add(bm, look, bevel)

    def plate(self, outline, thickness, look, bevel=0.002, matrix=None):
        """Đùn đường viền nhìn từ trước (x, y) theo z, quanh gốc của matrix."""
        bm = bmesh.new()
        rings = [[bm.verts.new((x, y, s * thickness / 2)) for x, y in outline] for s in (-1, 1)]
        for ring in rings:
            bm.faces.new(ring)
        n = len(outline)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
        self._add(bm, look, bevel, matrix)

    def lathe(self, origin, axis, profile, look, seg=16, closed=False, twist=0.0):
        """Xoay đường viền (dọc trục, bán kính) quanh trục."""
        bm = bmesh.new()
        seg = max(6, round(seg * detail))
        axis = Vector(axis).normalized()
        side = axis.orthogonal().normalized() if abs(axis.y) > 0.9 else axis.cross(Vector((0, 1, 0))).normalized()
        up = side.cross(axis)
        origin = Vector(origin)
        rings = []
        for t, r in profile:
            if r < 1e-6:
                rings.append([bm.verts.new(origin + axis * t)])
                continue
            ring = []
            for i in range(seg):
                a = twist + math.tau * i / seg
                ring.append(bm.verts.new(origin + axis * t + (side * math.cos(a) + up * math.sin(a)) * r))
            rings.append(ring)
        count = len(rings)
        for k in range(count if closed else count - 1):
            a, b = rings[k], rings[(k + 1) % count]
            for i in range(seg):
                j = (i + 1) % seg
                quad = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]
                unique = list(dict.fromkeys(quad))
                if len(unique) > 2:
                    bm.faces.new(unique)
        self._add(bm, look)

    def cyl(self, p0, p1, r, look, seg=16, r1=None, chamfer=0.0012, twist=0.0):
        p0, p1 = Vector(p0), Vector(p1)
        length = (p1 - p0).length
        r1 = r if r1 is None else r1
        c = min(chamfer, r * 0.4, r1 * 0.4, length * 0.3)
        self.lathe(p0, p1 - p0, [(0, 0), (0, r - c), (c, r), (length - c, r1), (length, r1 - c), (length, 0)],
                   look, seg, twist=twist)

    def tube(self, p0, p1, outer, inner, look, seg=16, chamfer=0.0012, twist=0.0):
        p0, p1 = Vector(p0), Vector(p1)
        length = (p1 - p0).length
        c = min(chamfer, (outer - inner) * 0.4, length * 0.3)
        self.lathe(p0, p1 - p0, [(0, inner), (0, outer - c), (c, outer), (length - c, outer),
                                 (length, outer - c), (length, inner)], look, seg, closed=True, twist=twist)

    def torus(self, center, axis, radius, thick, look, seg=24, sides=8):
        profile = [(math.sin(math.tau * i / sides) * thick, radius + math.cos(math.tau * i / sides) * thick)
                   for i in range(sides)]
        self.lathe(center, axis, profile, look, seg, closed=True)

    def ball(self, center, r, look, seg=20, rings=10, squash=1.0, axis=(0, 1, 0), start=0.0, end=1.0):
        profile = []
        for i in range(rings + 1):
            a = math.pi * (start + (end - start) * i / rings)
            profile.append((-math.cos(a) * r * squash, max(math.sin(a) * r, 0)))
        self.lathe(center, axis, profile, look, seg)

    def bar(self, p0, p1, width, height, look, bevel=0.001):
        """Thanh thẳng trong mặt phẳng yz."""
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        self.box((p0 + p1) / 2, (width, height, d.length), look, bevel,
                 rot=(-math.degrees(math.atan2(d.y, d.z)), 0, 0))

    def screw(self, center, r=0.0028, look=LIGHT, axis=(1, 0, 0), depth=0.0012):
        a = Vector(axis).normalized()
        c = Vector(center)
        self.cyl(c - a * depth, c + a * depth, r, look, seg=8, chamfer=0.0005)


def rotation(x=0, y=0, z=0):
    """Góc độ, theo thứ tự x, y, z trong hệ Unity viết ở trên."""
    return (Matrix.Rotation(math.radians(y), 4, "Y") @ Matrix.Rotation(math.radians(x), 4, "X")
            @ Matrix.Rotation(math.radians(z), 4, "Z"))


def ngon(count, radius, start=0.0, sx=1.0, sy=1.0):
    return [(math.cos(math.radians(start) + math.tau * i / count) * radius * sx,
             math.sin(math.radians(start) + math.tau * i / count) * radius * sy) for i in range(count)]


# ── Xuất ────────────────────────────────────────────────────────────────

# Unity (x, y, z) ← FBX ← Blender: Blender (-x, -z, y).
TO_BLENDER = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def _hemisphere():
    golden = math.pi * (3 - math.sqrt(5))
    for i in range(AO_RAYS):
        z = math.sqrt(1 - (i + 0.5) / AO_RAYS)  # phân bố theo cosin
        r = math.sqrt(1 - z * z)
        yield Vector((math.cos(i * golden) * r, math.sin(i * golden) * r, z))


def bake_contact_shadow(parts, reach):
    rays = list(_hemisphere())
    verts, polys = [], []
    for part in parts:
        base = len(verts)
        part.bm.verts.index_update()
        verts += [v.co.copy() for v in part.bm.verts]
        polys += [[base + v.index for v in f.verts] for f in part.bm.faces]
    tree = BVHTree.FromPolygons(verts, polys)
    for part in parts:
        for face in part.bm.faces:
            basis = face.normal.to_track_quat("Z", "Y").to_matrix()
            center = face.calc_center_median()
            for loop in face.loops:
                origin = loop.vert.co.lerp(center, 0.04) + face.normal * reach * 0.01
                blocked = 0.0
                for ray in rays:
                    hit = tree.ray_cast(origin, basis @ ray, reach)
                    if hit[0] is not None:
                        blocked += 1 - hit[3] / reach
                r, g, b, _ = loop[part.color]
                loop[part.color] = (r, g, b, 1 - 0.85 * blocked / len(rays))


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"


def preview_material():
    material = bpy.data.materials.new("Neon")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    color = nodes.new("ShaderNodeVertexColor")
    color.layer_name = "Col"
    uv = nodes.new("ShaderNodeUVMap")
    split = nodes.new("ShaderNodeSeparateXYZ")
    gamma = nodes.new("ShaderNodeGamma")
    gamma.inputs[1].default_value = 2.2
    shade = nodes.new("ShaderNodeVectorMath")
    shade.operation = "SCALE"
    links.new(color.outputs["Color"], gamma.inputs[0])
    links.new(gamma.outputs[0], shade.inputs[0])
    links.new(color.outputs["Alpha"], shade.inputs["Scale"])
    links.new(uv.outputs[0], split.inputs[0])
    links.new(shade.outputs[0], bsdf.inputs["Base Color"])
    links.new(gamma.outputs[0], bsdf.inputs["Emission Color"])
    strength = nodes.new("ShaderNodeMath")
    strength.operation = "MULTIPLY"
    strength.inputs[1].default_value = 1.0
    links.new(split.outputs[0], strength.inputs[0])
    links.new(strength.outputs[0], bsdf.inputs["Emission Strength"])
    links.new(split.outputs[1], bsdf.inputs["Metallic"])
    bsdf.inputs["Roughness"].default_value = 0.38
    return material


def assemble(name, parts, sockets, material, reach=0.04):
    """Tạo cây đối tượng: gốc rỗng, các mesh con và các điểm gắn. Trả về (gốc, số tam giác)."""
    bake_contact_shadow(parts, reach)

    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    triangles = 0
    for part in parts:
        triangles += sum(len(f.verts) - 2 for f in part.bm.faces)
        part.bm.transform(TO_BLENDER @ Matrix.Translation(-part.pivot))
        bmesh.ops.reverse_faces(part.bm, faces=part.bm.faces)
        for face in part.bm.faces:
            face.smooth = True
        # Góc gắt giữ cạnh cứng; nếu không, mặt phẳng lớn cạnh thành vuông bị gợn sáng.
        for edge in part.bm.edges:
            edge.smooth = edge.calc_face_angle(math.pi) < math.radians(50)
        mesh = bpy.data.meshes.new(f"{name}_{part.name}")
        part.bm.to_mesh(mesh)
        part.bm.free()
        mesh.color_attributes.active_color_index = 0
        mesh.color_attributes.render_color_index = 0
        mesh.materials.append(material)
        obj = bpy.data.objects.new(part.name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.parent = root
        obj.location = TO_BLENDER @ part.pivot
        modifier = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
        modifier.weight = 90
        modifier.keep_sharp = True
        # Chia tam giác sau cùng, để cách chia không làm gợn pháp tuyến.
        obj.modifiers.new("Triangulate", "TRIANGULATE")
    for socket, position in sockets.items():
        empty = bpy.data.objects.new(socket, None)
        empty.empty_display_size = 0.02
        bpy.context.collection.objects.link(empty)
        empty.parent = root
        empty.location = TO_BLENDER @ Vector(position)
    return root, triangles


def export_fbx(root, path):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (root, *root.children_recursive):
        obj.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type="OFF", colors_type="LINEAR", add_leaf_bones=False,
        bake_anim=False, path_mode="STRIP")
