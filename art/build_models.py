"""Builds every model, texture and icon of the mod. Needs only Blender's Python module: pip install bpy

    python art/build_models.py            all of them
    python art/build_models.py box core1  only these
    python art/build_models.py --draft    half-size textures, for a quick look
    python art/build_models.py --pictures only the icons, from the last build

Writes assets/src/*.glb, assets/textures/*.png and icons/*.png into AncientReliquary/. Then run art/README.md's cook step.
All of it is our own work: nothing here is taken from the game.

Blender's axes: X right, Z up, and the front is -Y. Sizes are metres.
"""
import math
import sys
from pathlib import Path

import bpy  # first: it brings bmesh and mathutils
import bmesh
import numpy as np
from mathutils import Matrix, Vector

MOD = Path(__file__).resolve().parent.parent / "AncientReliquary"
BLEND = Path(__file__).resolve().parent / "blend"  # to look at in Blender; not kept in git
DRAFT = "--draft" in sys.argv

# All chests of the game share one skeleton. Its last joint is the hinge at the top of the front panel, and the game's own
# animation swings it 16 degrees. The joints must be exactly here, or the cook refuses the model.
HINGE = Vector((0, -0.4009518623, 1.0012420416))


# ---------------------------------------------------------------------------------------------------------- shapes ----

def new_object(name, bm, material, bevel=0.0, smooth=35):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    ob = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(ob)
    if bevel:
        m = ob.modifiers.new("bevel", "BEVEL")
        m.width, m.segments, m.limit_method, m.angle_limit = bevel, 1, "ANGLE", math.radians(40)
    select(ob)
    if bevel:
        bpy.ops.object.modifier_apply(modifier="bevel")
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth))
    return ob


def select(*obs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]


def block(name, lo, hi, material, bevel=0.006):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    lo, hi = Vector(lo), Vector(hi)
    for v in bm.verts:
        v.co = Vector(((v.co[i] + 0.5) * (hi[i] - lo[i]) + lo[i]) for i in range(3))
    return new_object(name, bm, material, bevel)


def loft(name, rings, material, bevel=0.0, cap=True, smooth=35, closed=False):
    """Skins a list of rings; each ring is a list of points, all of the same length."""
    bm = bmesh.new()
    rows = [[bm.verts.new(p) for p in ring] for ring in rings]
    pairs = list(zip(rows, rows[1:])) + ([(rows[-1], rows[0])] if closed else [])
    for a, b in pairs:
        for i in range(len(a)):
            j = (i + 1) % len(a)
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if cap and not closed:
        bm.faces.new(rows[0])
        bm.faces.new(rows[-1])
    return new_object(name, bm, material, bevel, smooth)


def rect(x0, x1, y0, y1, z):
    return [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]


def lathe(name, profile, material, segments, matrix, smooth=35, closed=False, cap=False):
    """Turns a profile of (radius, height) around Z, then moves it with the matrix."""
    rings = [[matrix @ Vector((r * math.cos(a), r * math.sin(a), h)) for a in np.linspace(0, math.tau, segments, endpoint=False)]
             for r, h in profile]
    return loft(name, rings, material, cap=cap, smooth=smooth, closed=closed)


def facing_front(at):
    """Turns +Z to the front (-Y) and moves to a point."""
    return Matrix.Translation(at) @ Matrix.Rotation(math.radians(90), 4, "X")


# ------------------------------------------------------------------------------------------------------- materials ----

class Nodes:
    """A thin layer over Blender's shader nodes, so the materials below read like formulas."""

    def __init__(self, name):
        self.mat = bpy.data.materials.new(name)
        self.mat.use_nodes = True
        self.tree = self.mat.node_tree
        self.tree.nodes.clear()
        self.pos = self.node("ShaderNodeNewGeometry").outputs["Position"]

    def node(self, kind, **props):
        n = self.tree.nodes.new(kind)
        for k, v in props.items():
            setattr(n, k, v)
        return n

    def put(self, socket, value):
        if isinstance(value, bpy.types.NodeSocket):
            self.tree.links.new(value, socket)
        else:
            socket.default_value = value

    def math(self, op, a, b=0.0, clamp=False):
        n = self.node("ShaderNodeMath", operation=op, use_clamp=clamp)
        self.put(n.inputs[0], a)
        self.put(n.inputs[1], b)
        return n.outputs[0]

    def vec(self, op, a, b, out="Value"):
        n = self.node("ShaderNodeVectorMath", operation=op)
        self.put(n.inputs[0], a)
        self.put(n.inputs[1], b)
        return n.outputs[out]

    def noise(self, scale, detail=4.0, rough=0.55):
        n = self.node("ShaderNodeTexNoise")
        self.put(n.inputs["Vector"], self.pos)
        n.inputs["Scale"].default_value, n.inputs["Detail"].default_value, n.inputs["Roughness"].default_value = scale, detail, rough
        return n.outputs[0]

    def ramp(self, x, lo, hi):
        """0 below lo, 1 above hi, smooth between."""
        n = self.node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
        self.put(n.inputs["Value"], x)
        n.inputs["From Min"].default_value, n.inputs["From Max"].default_value = lo, hi
        return n.outputs[0]

    def mix(self, f, a, b):
        n = self.node("ShaderNodeMix", data_type="RGBA")
        self.put(n.inputs[0], f)
        self.put(n.inputs[6], a)
        self.put(n.inputs[7], b)
        return n.outputs[2]

    def edges(self, radius):
        """1 on outer and inner edges, 0 on flat parts."""
        b = self.node("ShaderNodeBevel", samples=8)
        b.inputs["Radius"].default_value = radius
        flat = self.node("ShaderNodeNewGeometry").outputs["Normal"]
        return self.math("SUBTRACT", 1.0, self.vec("DOT_PRODUCT", b.outputs[0], flat)), b.outputs[0]

    def recess(self, distance):
        ao = self.node("ShaderNodeAmbientOcclusion", samples=12)
        ao.inputs["Distance"].default_value = distance
        return self.math("SUBTRACT", 1.0, ao.outputs["AO"])

    def lines(self, circles, width):
        """1 on thin rings. A ring is where the surface cuts a ball: (centre, radius)."""
        total = 0.0
        for centre, r in circles:
            d = self.math("ABSOLUTE", self.math("SUBTRACT", self.vec("DISTANCE", self.pos, tuple(centre)), r))
            line = self.math("SUBTRACT", 1.0, self.ramp(d, width * 0.35, width * 0.65))
            total = self.math("MAXIMUM", total, line)
        return total

    def finish(self, color, rough, metal, height, normal, glow=(0, 0, 0, 1)):
        bump = self.node("ShaderNodeBump")
        bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = 1.0, 0.004
        self.put(bump.inputs["Height"], height)
        self.put(bump.inputs["Normal"], normal)
        self.parts = {"color": color, "rough": rough, "metal": metal, "glow": glow, "normal": bump.outputs[0]}
        return self.mat

    def show(self, part):
        """Makes the material give out one of its parts, to be baked."""
        for n in [n for n in self.tree.nodes if n.get("out")]:
            self.tree.nodes.remove(n)
        out = self.node("ShaderNodeOutputMaterial")
        out["out"] = 1
        if part == "normal":
            s = self.node("ShaderNodeBsdfDiffuse")
            self.put(s.inputs["Normal"], self.parts["normal"])
        else:
            s = self.node("ShaderNodeEmission")
            v = self.parts[part]
            if isinstance(v, float):
                v = (v, v, v, 1)
            self.put(s.inputs[0], v)
        s["out"] = 1
        self.tree.links.new(s.outputs[0], out.inputs[0])


def rgb(hex_, k=1.0):
    c = [int(hex_[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return (*[((x + 0.055) / 1.055) ** 2.4 * k if x > 0.04045 else x / 12.92 * k for x in c], 1)


def stone(name, circles, width=0.007, scale=1.0):
    """Dark blue-grey, matte, finely worked, with thin raised gold rings."""
    n = Nodes(name)
    big, fine = n.noise(5 / scale, 6), n.noise(70 / scale, 5, 0.7)
    edge, soft = n.edges(0.008 * scale)
    gold = n.lines(circles, width)
    worn = n.math("MULTIPLY", n.ramp(edge, 0.02, 0.18), n.ramp(n.noise(22 / scale), 0.35, 0.65))
    c = n.mix(n.ramp(big, 0.3, 0.7), rgb("#22262a"), rgb("#3e4347"))
    c = n.mix(n.math("MULTIPLY", n.ramp(fine, 0.48, 0.70), 0.5), c, rgb("#585d5e"))
    c = n.mix(n.math("MULTIPLY", worn, 0.6), c, rgb("#74797a"))
    c = n.mix(n.ramp(n.recess(0.05 * scale), 0.25, 0.9), c, rgb("#101315"))
    c = n.mix(gold, c, n.mix(n.ramp(fine, 0.3, 0.7), rgb("#86703f"), rgb("#b3965a")))
    rough = n.math("SUBTRACT", n.math("ADD", 0.72, n.math("MULTIPLY", fine, 0.2)), n.math("MULTIPLY", gold, 0.42))
    height = n.math("ADD", n.math("ADD", n.math("MULTIPLY", fine, 0.10), n.math("MULTIPLY", big, 0.10)), n.math("MULTIPLY", gold, 0.45))
    n.finish(c, rough, n.math("MULTIPLY", gold, 0.95), height, soft)
    return n


def bronze(name, scale=1.0):
    """Golden-olive, rubbed bright on edges, brown to green-grey in recesses."""
    n = Nodes(name)
    big, fine = n.noise(7 / scale, 5), n.noise(55 / scale, 5, 0.65)
    edge, soft = n.edges(0.007 * scale)
    rub = n.math("MULTIPLY", n.ramp(edge, 0.01, 0.14), n.ramp(n.noise(18 / scale), 0.25, 0.55))
    deep = n.math("MULTIPLY", n.ramp(n.recess(0.06 * scale), 0.22, 0.75), n.ramp(big, 0.1, 0.6))
    c = n.mix(n.ramp(big, 0.3, 0.7), rgb("#5a4e36"), rgb("#7c6e4e"))
    c = n.mix(n.math("MULTIPLY", n.ramp(fine, 0.5, 0.8), 0.5), c, rgb("#443a29"))
    c = n.mix(deep, c, n.mix(n.ramp(n.noise(12 / scale), 0.4, 0.62), rgb("#292319"), rgb("#434d40")))
    c = n.mix(n.math("MULTIPLY", rub, 0.85), c, rgb("#b5a27a"))
    rough = n.math("ADD", 0.42, n.math("ADD", n.math("MULTIPLY", fine, 0.2), n.math("MULTIPLY", deep, 0.3)))
    rough = n.math("SUBTRACT", rough, n.math("MULTIPLY", rub, 0.14))
    metal = n.math("SUBTRACT", 0.95, n.math("MULTIPLY", deep, 0.55))
    n.finish(c, rough, metal, n.math("ADD", n.math("MULTIPLY", fine, 0.08), n.math("MULTIPLY", big, 0.16)), soft)
    return n


def plain(name, hex_, rough, glow=None, scale=1.0):
    n = Nodes(name)
    f = n.noise(30 / scale)
    c = n.mix(f, rgb(hex_, 0.7), rgb(hex_, 1.2))
    lit = (0, 0, 0, 1) if glow is None else n.mix(n.ramp(n.noise(22 / scale, 3), 0.35, 0.65), rgb(glow[0]), rgb(glow[1]))
    n.finish(c, rough, 0.0, n.math("MULTIPLY", f, 0.05), n.node("ShaderNodeNewGeometry").outputs["Normal"], lit)
    return n


# --------------------------------------------------------------------------------------------------------- objects ----

def round_eye(at, r, depth, metal, light, segments=28):
    """A round opening with stepped rings and a small light deep inside."""
    m = facing_front(at)
    ring = lathe("eye", [(r, -0.002), (r, depth * 0.55), (r * 0.94, depth), (r * 0.80, depth), (r * 0.74, depth * 0.45), (r * 0.62, depth * 0.45),
                         (r * 0.60, depth * 0.62), (r * 0.50, depth * 0.62), (r * 0.44, depth * 0.05), (r * 0.30, depth * 0.05), (r * 0.28, -depth * 0.35)],
                 metal, segments, m)
    lamp = lathe("light", [(r * 0.30, -depth * 0.30), (r * 0.27, -depth * 0.05), (r * 0.17, depth * 0.10), (r * 0.02, depth * 0.15)], light, 12, m, smooth=80, cap=True)
    return [ring, lamp]


def box():
    """The Ancient Reliquary. Same size as the game's largest magic chest: 1.05 x 0.98 x 1.0 m, because we keep that chest's collision."""
    m = bronze("bronze").mat
    f = -0.415  # the front panel's outer face
    front = [((0, f, 0.545), 0.225), ((0, f, 0.545), 0.30), ((-0.40, f, 0.22), 0.27), ((0.40, f, 0.22), 0.27), ((-0.40, f, 0.80), 0.27), ((0.40, f, 0.80), 0.27),
             ((-0.40, f, 0.51), 0.12), ((0.40, f, 0.51), 0.12)]
    side = [((s * 0.43, y, z), r) for s in (-1, 1) for y, z, r in ((0, 0.52, 0.26), (0, 0.52, 0.17), (0.30, 0.22, 0.24), (-0.30, 0.22, 0.24), (0.30, 0.82, 0.24), (-0.30, 0.82, 0.24))]
    back = [((x, 0.40, z), r) for x, z, r in ((0, 0.52, 0.29), (0, 0.52, 0.19), (0.38, 0.22, 0.26), (-0.38, 0.22, 0.26), (0.38, 0.82, 0.26), (-0.38, 0.82, 0.26))]
    top = [((x, y, 1.0), r) for x, y, r in ((0, 0, 0.30), (0, 0, 0.21), (0.26, 0, 0.26), (-0.26, 0, 0.26), (0, 0.26, 0.26), (0, -0.26, 0.26))]
    wall = stone("wall", side + back).mat
    slab = stone("slab", front).mat
    lid = stone("lid", top).mat
    dark = plain("dark", "#1b1d1f", 0.85).mat
    light = plain("light", "#c98a4a", 0.5, ("#8a420c", "#dc9c4c")).mat

    body, panel = [], []
    # feet and rim: one smooth curve each, wide at the end
    for sx in (-1, 1):
        for sy in (-1, 1):
            cx, cy = 0.425 * sx, 0.385 * sy
            rings = []
            for t in np.linspace(0, 1, 6):
                out = 0.045 * (1 - t) ** 2.2          # flares outward at the floor
                half = 0.058
                x0, x1 = sorted((cx - half * sx, cx + (half + out) * sx))
                y0, y1 = sorted((cy - half * sy, cy + (half + out) * sy))
                rings.append(rect(x0, x1, y0, y1, 0.0 + 0.19 * t))
            body.append(loft("foot", rings, m, bevel=0.007))
            x0, x1 = sorted((0.375 * sx, 0.472 * sx))
            y0, y1 = sorted((0.335 * sy, 0.432 * sy))
            body.append(block("post", (x0, y0, 0.18), (x1, y1, 0.86), m, 0.009))
    body.append(block("plinth", (-0.468, -0.428, 0.125), (0.468, 0.428, 0.205), m, 0.010))
    rings = []
    for t in np.linspace(0, 1, 6):
        out = 0.055 * t ** 2.2
        rings.append(rect(-0.462 - out, 0.462 + out, -0.422 - out, 0.422 + out, 0.835 + 0.095 * t))
    rings += [rect(-0.522, 0.522, -0.482, 0.482, 0.938), rect(-0.522, 0.522, -0.482, 0.482, 0.978), rect(-0.512, 0.512, -0.472, 0.472, 0.988),
              rect(-0.425, 0.425, -0.385, 0.385, 0.988), rect(-0.418, 0.418, -0.378, 0.378, 0.970)]
    body.append(loft("rim", rings, m, bevel=0.0, cap=False, smooth=40))
    body.append(block("lid", (-0.422, -0.382, 0.93), (0.422, 0.382, 0.981), lid, 0.004))
    # stone walls, and a dark inside that shows when the front panel swings out
    body.append(block("left", (-0.452, -0.36, 0.19), (-0.400, 0.36, 0.85), wall, 0.0))
    body.append(block("right", (0.400, -0.36, 0.19), (0.452, 0.36, 0.85), wall, 0.0))
    body.append(block("back", (-0.40, 0.372, 0.19), (0.40, 0.412, 0.85), wall, 0.0))
    inside = block("inside", (-0.401, -0.375, 0.204), (0.401, 0.373, 0.845), dark, 0.0)
    bm = bmesh.new()
    bm.from_mesh(inside.data)
    bmesh.ops.delete(bm, geom=[x for x in bm.faces if x.normal.y < -0.9], context="FACES")  # open at the front
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(inside.data)
    bm.free()
    body.append(inside)
    # two hinge clasps over the rim, where every chest of the game has them
    for x in (-0.27, 0.27):
        path = [(-0.36, 0.990), (-0.36, 1.004), (-0.470, 1.010), (-0.499, 0.985), (-0.499, 0.925), (-0.468, 0.875), (-0.440, 0.850), (-0.425, 0.850)]
        body.append(loft("clasp", [[(x - 0.036, y, z), (x + 0.036, y, z), (x + 0.036, y * 0.93, z - 0.022), (x - 0.036, y * 0.93, z - 0.022)] for y, z in path], m, bevel=0.004))
        body.append(lathe("stud", [(0.020, 0.0), (0.017, 0.010), (0.008, 0.015)], m, 10, Matrix.Translation((x, -0.415, 1.006)), smooth=80, cap=True))

    # the front panel: everything here swings
    panel.append(block("panel", (-0.374, f, 0.210), (0.374, f + 0.035, 0.828), slab, 0.006))
    for lo, hi in (((-0.374, 0.210), (0.374, 0.234)), ((-0.374, 0.804), (0.374, 0.828)), ((-0.374, 0.230), (-0.350, 0.808)), ((0.350, 0.230), (0.374, 0.808))):
        panel.append(block("border", (lo[0], f - 0.012, lo[1]), (hi[0], f + 0.01, hi[1]), m, 0.005))
    for sx in (-1, 1):  # quarter discs in the corners, like the curves of Ancient door frames
        for z, up in ((0.232, 1), (0.806, -1)):
            arc = [(sx * 0.352, z)] + [(sx * (0.352 - 0.088 * math.cos(a)), z + up * 0.088 * math.sin(a)) for a in np.linspace(0, math.pi / 2, 6)]
            panel.append(loft("corner", [[(x, y, h) for x, h in arc] for y in (f + 0.005, f - 0.009)], m, bevel=0.004))
    panel += round_eye((0, f, 0.545), 0.185, 0.055, m, light)
    for x, z in ((0, 0.742), (0, 0.348), (-0.197, 0.545), (0.197, 0.545)):  # four small lugs hold the ring
        panel.append(block("lug", (x - 0.024, f - 0.026, z - 0.024), (x + 0.024, f + 0.002, z + 0.024), m, 0.007))
    for i in range(5):  # one socket per core
        at = ((i - 2) * 0.115, f, 0.272)
        panel.append(lathe("socket", [(0.041, -0.001), (0.041, 0.011), (0.036, 0.016), (0.028, 0.016), (0.025, 0.002)], m, 14, facing_front(at)))
        panel.append(lathe("hole", [(0.0255, 0.0025), (0.017, 0.0015), (0.002, 0.0015)], dark, 14, facing_front(at), cap=True))
    return body, panel


def ring_band(r, width, thick, tilt, material, segments=40):
    """A smooth flat band around the core."""
    m = Matrix.Rotation(math.radians(tilt[0]), 4, "X") @ Matrix.Rotation(math.radians(tilt[1]), 4, "Y")
    w, t = width / 2, thick / 2
    return lathe("band", [(r - t, -w), (r + t * 0.6, -w), (r + t, -w * 0.5), (r + t, w * 0.5), (r + t * 0.6, w), (r - t, w)], material, segments, m, closed=True, smooth=50)


R = 0.085  # a core's radius


def core(rings, lit, gold):
    """A split shell, dark stone above and bronze below, with a stepped round opening at the front."""
    circles = [((0, -0.02, R * 1.05), 0.045), ((-0.06, -0.05, 0.05), 0.030), ((0.06, -0.05, 0.05), 0.030), ((0, 0.075, 0.05), 0.04)]
    if gold:
        circles += [((0, -0.02, R * 1.05), 0.032), ((-0.06, -0.05, 0.05), 0.018), ((0.06, -0.05, 0.05), 0.018), ((0, 0.075, 0.05), 0.026), ((0, 0, 0), R * 0.999)][:4]
    s = stone("shell", circles, 0.0035 if gold else 0.0026, 0.25).mat
    b = bronze("bronze", 0.25).mat
    light = (plain("light", "#e0a878", 0.5, ("#9a4f18", "#e6ab6c"), 0.25) if lit else plain("light", "#23262a", 0.6, None, 0.25)).mat
    seam = 0.004
    front = Matrix.Rotation(math.radians(90), 4, "X")
    opening = 0.042
    obs = []
    for name, sign, mat in (("top", 1, s), ("bottom", -1, b)):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=20, radius=R)
        for keep, no in (((0, 0, sign * seam / 2), (0, 0, -sign)), ((0, -math.sqrt(R * R - opening * opening), 0), (0, -1, 0))):
            geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
            bmesh.ops.bisect_plane(bm, geom=geom, plane_co=keep, plane_no=no, clear_outer=True)
        # turn the edge inward, so the seam looks deep
        edge = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - sign * seam / 2) < 1e-5 for v in e.verts)]
        new = [v for v in bmesh.ops.extrude_edge_only(bm, edges=edge)["geom"] if isinstance(v, bmesh.types.BMVert)]
        for v in new:
            v.co.x *= 0.93
            v.co.y *= 0.93
            v.co.z = sign * 0.0002
        obs.append(new_object(name, bm, mat, 0, 40))
    y = math.sqrt(R * R - opening * opening)
    obs.append(lathe("mouth", [(opening + 0.002, y - 0.006), (opening + 0.001, y + 0.0025), (opening - 0.006, y + 0.0015), (opening - 0.009, y - 0.007),
                               (opening - 0.015, y - 0.008), (opening - 0.018, y - 0.018), (opening - 0.023, y - 0.019), (opening - 0.026, y - 0.036)], b, 24, front))
    obs.append(lathe("light", [(0.0165, y - 0.037), (0.0135, y - 0.031), (0.0075, y - 0.0275), (0.0005, y - 0.0265)], light, 14, front, smooth=80, cap=True))
    if rings == 1:
        obs.append(ring_band(R + 0.006, 0.013, 0.008, (90, 24), b))
    if rings == 2:
        obs += [ring_band(R + 0.014, 0.017, 0.010, (58, 34), b), ring_band(R + 0.014 + 0.0105, 0.017, 0.010, (58, -34), b)]
    return obs, []


def shard():
    """A broken-off piece of a core's shell: stone outside, bronze lining inside, gold rings cut through by the break."""
    turn = Matrix.Translation((0, 0.012, 0.014)) @ Matrix.Rotation(math.radians(62), 4, "X") @ Matrix.Translation((0, 0, -R + 0.012))
    s = stone("shell", [(turn @ Vector((0.012, 0.010, R)), 0.028), (turn @ Vector((0.012, 0.010, R)), 0.017), (turn @ Vector((-0.045, -0.02, 0.07)), 0.038)], 0.0034, 0.25).mat
    b = bronze("bronze", 0.25).mat
    outline = [(-0.030, -0.030), (-0.012, -0.036), (0.004, -0.030), (0.016, -0.037), (0.034, -0.024), (0.037, -0.004), (0.028, 0.010), (0.030, 0.026), (0.013, 0.036),
               (0.006, 0.058), (-0.008, 0.040), (-0.021, 0.034), (-0.024, 0.012), (-0.038, 0.002), (-0.030, -0.012)]

    def layer(outer, inner, mat, name, k):
        rings = []
        for radius, grow, steps in ((outer, 1.0, (0.02, 0.5, 0.97)), (inner, k, (1.0, 0.5, 0.02))):
            rings += [[(x * f * grow, y * f * grow, math.sqrt(radius ** 2 - (x * f * grow) ** 2 - (y * f * grow) ** 2)) for x, y in outline] for f in steps]
        ob = loft(name, rings, mat, smooth=35)
        ob.data.transform(turn)
        return ob
    return [layer(R, R - 0.012, s, "stone", 1.06), layer(R - 0.0115, R - 0.018, b, "lining", 0.90)], []


def socket():
    """One socket of the box, for the window."""
    m = bronze("bronze").mat
    at = (0, 0, 0)
    ring = lathe("socket", [(0.041, -0.001), (0.041, 0.011), (0.036, 0.016), (0.030, 0.016), (0.027, 0.002)], m, 48, facing_front(at))
    return [ring, lathe("hole", [(0.0275, 0.0025), (0.017, 0.0015), (0.002, 0.0015)], plain("dark", "#1b1d1f", 0.85).mat, 48, facing_front(at), cap=True)], []


THINGS = {  # name: (builder, texture size, how strongly it glows, share of triangles kept in each coarser model)
    "box": (box, 2048, (0.45, 0.16)),
    "core1": (lambda: core(1, True, False), 512, (0.4,)),
    "core2": (lambda: core(2, True, True), 512, (0.4,)),
    "silent": (lambda: core(0, False, False), 512, (0.4,)),
    "shard": (shard, 512, ()),
    "socket": (socket, 256, None),  # only a picture, no model
}


# ------------------------------------------------------------------------------------------------ textures, export ----

def join(obs, name):
    select(*obs)
    bpy.ops.object.join()
    ob = bpy.context.object
    ob.name = ob.data.name = name
    return ob


def unwrap(obs):
    select(*obs)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0.004, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def bake(obs, size):
    """Bakes the materials of all objects into one set of pictures. Returns {part: array of size x size x 3, linear or sRGB as stored}."""
    scene = bpy.context.scene
    scene.render.engine, scene.cycles.device = "CYCLES", "CPU"
    scene.render.bake.margin = max(4, size // 128)
    scene.render.bake.use_selected_to_active = False
    used = {m for o in obs for m in o.data.materials}
    materials = [n for n in Nodes.all if n.mat in used]
    out = {}
    for part in ("color", "rough", "metal", "glow", "normal"):
        scene.cycles.samples = 8 if part in ("color", "normal") else 4
        img = bpy.data.images.new(part, size, size, alpha=False, float_buffer=True, is_data=True)
        img.generated_color = (0.5, 0.5, 1, 1) if part == "normal" else (0, 0, 0, 1)
        for n in materials:
            n.show(part)
            t = n.node("ShaderNodeTexImage")
            t["out"], t.image = 1, img
            n.tree.nodes.active = t
        for i, o in enumerate(obs):
            select(o)
            bpy.ops.object.bake(type="NORMAL" if part == "normal" else "EMIT", use_clear=i == 0)
        px = np.empty(size * size * 4, np.float32)
        img.pixels.foreach_get(px)
        out[part] = px.reshape(size, size, 4)[:, :, :3].copy()
        bpy.data.images.remove(img)
    return out


def save_png(path, pixels, srgb=False):
    path.parent.mkdir(parents=True, exist_ok=True)
    h, w, c = pixels.shape
    if srgb:
        pixels = pixels.copy()
        p = np.clip(pixels[:, :, :3], 0, 1)
        pixels[:, :, :3] = np.where(p <= 0.0031308, p * 12.92, 1.055 * p ** (1 / 2.4) - 0.055)
    rgba = np.ones((h, w, 4), np.float32)
    rgba[:, :, :c] = np.clip(pixels, 0, 1)
    img = bpy.data.images.new("save", w, h, alpha=c == 4, is_data=True)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw, img.file_format = str(path), "PNG"
    img.save()
    bpy.data.images.remove(img)


def baked_material(name, textures):
    """The finished material, for our own renders. The game's material is written in blocks/materials.json."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t, p = m.node_tree, m.node_tree.nodes["Principled BSDF"]

    def image(part, data=True):
        n = t.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(str(textures / f"{name}_{part}.png"), check_existing=False)
        n.image.colorspace_settings.name = "Non-Color" if data else "sRGB"
        return n.outputs[0]
    t.links.new(image("albedo", False), p.inputs["Base Color"])
    split = t.nodes.new("ShaderNodeSeparateColor")
    t.links.new(image("mr"), split.inputs[0])
    t.links.new(split.outputs["Green"], p.inputs["Roughness"])
    t.links.new(split.outputs["Blue"], p.inputs["Metallic"])
    nm = t.nodes.new("ShaderNodeNormalMap")
    t.links.new(image("normal"), nm.inputs["Color"])
    t.links.new(nm.outputs[0], p.inputs["Normal"])
    glow = textures / f"{name}_glow.png"
    if glow.exists():
        t.links.new(image("glow", False), p.inputs["Emission Color"])
        p.inputs["Emission Strength"].default_value = 1.3
    return m


def export(path, body, panel, share=1.0):
    copies = []
    for o in (body, panel):
        if o is None:
            continue
        c = o.copy()
        c.data = o.data.copy()
        bpy.context.collection.objects.link(c)
        d = c.modifiers.new("fewer", "DECIMATE")
        d.ratio = share
        c.modifiers.new("tris", "TRIANGULATE")
        select(c)
        for m in list(c.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
        copies.append(c)
    joints = []
    if panel is not None:  # j0 and j1 stand still, j2 is the hinge; a mesh under a joint follows it
        parent = None
        for i, at in enumerate((Vector(), Vector(), HINGE)):
            e = bpy.data.objects.new(f"j{i}", None)
            bpy.context.collection.objects.link(e)
            e.location, e.parent = at, parent
            joints.append(e)
            parent = e
        copies[0].parent = joints[1]
        copies[1].parent = joints[2]
        copies[1].data.transform(Matrix.Translation(-HINGE))
    bpy.context.view_layer.update()
    select(*copies, *joints)
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", use_selection=True, export_materials="PLACEHOLDER", export_yup=True, export_animations=False)
    count = sum(len(c.data.polygons) for c in copies)
    for o in copies + joints:
        bpy.data.objects.remove(o)
    return count


def lights(strength=1.0):
    scene = bpy.context.scene
    w = bpy.data.worlds.new("w")
    scene.world, w.use_nodes = w, True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.64, 0.68, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.55 * strength
    for loc, energy, size, color in (((-2.2, -2.6, 3.2), 230, 1.6, (1, 0.93, 0.82)), ((2.8, -1.2, 1.6), 70, 2.0, (0.75, 0.85, 1)), ((0.5, 2.6, 2.4), 110, 1.2, (1, 0.9, 0.75))):
        d = bpy.data.lights.new("l", "AREA")
        d.energy, d.size, d.color = energy * strength, size, color
        o = bpy.data.objects.new("l", d)
        o.location = loc
        o.rotation_euler = (Vector((0, 0, 0.4)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        bpy.context.collection.objects.link(o)


def picture(path, size, target, distance, angle, height, lens=60, clear=True, samples=48):
    scene = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.collection.objects.link(cam)
    a = math.radians(angle)
    target = Vector(target)
    cam.location = target + Vector((math.sin(a) * distance, -math.cos(a) * distance, height))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens, cam.data.clip_start = lens, 0.01
    scene.camera = cam
    scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising = "CYCLES", samples, False
    scene.render.film_transparent = clear
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    path.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(path)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if clear else "RGB"
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


def fill_frame(path, size, margin):
    """Crops an icon to what it shows, so that every icon fills its slot equally."""
    img = bpy.data.images.load(str(path), check_existing=False)
    w, h = img.size
    px = np.empty(w * h * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)
    ys, xs = np.nonzero(px[:, :, 3] > 0.05)
    side = int(max(xs.max() - xs.min(), ys.max() - ys.min()) + 1)
    pad = side * margin // (size - 2 * margin)
    full = side + 2 * pad
    out = np.zeros((full, full, 4), np.float32)
    cut = px[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    y, x = (full - cut.shape[0]) // 2, (full - cut.shape[1]) // 2
    out[y:y + cut.shape[0], x:x + cut.shape[1]] = cut
    bpy.data.images.remove(img)
    img = bpy.data.images.new("icon", full, full, alpha=True)
    img.pixels.foreach_set(out.ravel())
    img.scale(size, size)
    img.filepath_raw, img.file_format = str(path), "PNG"
    img.save()


def make(name):
    build, size, lods = THINGS[name]
    size = size // 2 if DRAFT else size
    bpy.ops.wm.read_factory_settings(use_empty=True)
    Nodes.all = []
    first = Nodes.__init__

    def remember(self, n):
        first(self, n)
        Nodes.all.append(self)
    Nodes.__init__ = remember
    try:
        body, panel = build()
    finally:
        Nodes.__init__ = first
    body = join(body, name)
    panel = join(panel, name + "_panel") if panel else None
    obs = [o for o in (body, panel) if o]
    unwrap(obs)

    t = bake(obs, size)
    tex = BLEND if lods is None else MOD / "assets/textures"  # a picture needs no textures in the mod
    save_png(tex / f"{name}_albedo.png", t["color"], srgb=True)
    save_png(tex / f"{name}_normal.png", t["normal"])
    save_png(tex / f"{name}_mr.png", np.dstack([np.zeros((size, size)), t["rough"][:, :, 0], t["metal"][:, :, 0]]).astype(np.float32))
    glow = tex / f"{name}_glow.png"
    glow.unlink(missing_ok=True)
    if t["glow"].max() > 0.01:
        save_png(glow, t["glow"], srgb=True)

    mat = baked_material(name, tex)
    for o in obs:
        o.data.materials.clear()
        o.data.materials.append(mat)
        o.data.polygons.foreach_set("material_index", [0] * len(o.data.polygons))
    counts = [] if lods is None else [export(MOD / "assets/src" / f"{name}.glb", body, panel)]
    counts += [export(MOD / "assets/src" / f"{name}_lod{i + 1}.glb", body, panel, s) for i, s in enumerate(lods or ())]
    print(f"{name}: triangles {counts}")

    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND / f"{name}.blend"))
    pictures(name)


def pictures(name):
    lights(1.5)
    icon = MOD / "icons" / f"{name}.png"
    if name == "box":
        picture(icon, 512, (0, 0, 0.5), 3.1, 32, 1.05, 72)
    elif name == "shard":
        picture(icon, 512, (0, 0, 0.047), 0.42, 20, 0.16, 112)
    elif name == "socket":
        picture(icon, 512, (0, 0, 0), 0.40, 0, 0, 120)
    else:
        picture(icon, 512, (0, 0, 0), 0.60, 27, 0.22, 78 if name == "core2" else 90)
    fill_frame(icon, 256, 0 if name == "socket" else 10)
    if name == "box":
        (MOD / "mod-icon.png").write_bytes(icon.read_bytes())


if __name__ == "__main__":
    BLEND.mkdir(exist_ok=True)
    for thing in [a for a in sys.argv[1:] if not a.startswith("--")] or THINGS:
        if "--pictures" in sys.argv:
            bpy.ops.wm.open_mainfile(filepath=str(BLEND / f"{thing}.blend"))
            pictures(thing)
        else:
            make(thing)
