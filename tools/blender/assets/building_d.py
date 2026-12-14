"""Building D as stackable modules (GroundFloor 4 m, Floor 3.5 m, Roof) on a 14x14 m footprint, base z=0."""
import math
import os
import bmesh
import bpy
from lib import box, cone, cylinder, empty, material, sphere

# ---- modular-building helpers (same block in every building_*.py) ----
# Side index k: 0 = +Y (front), 1 = -X, 2 = -Y, 3 = +X.  t = along the wall, o = outward distance from centre.
W = {"o": 6.8}  # half width of the wall block; details may reach out to 7.0 (the 14 m footprint)


def side_xy(k, t, o):
    a = k * math.pi / 2
    return (t * math.cos(a) - o * math.sin(a), t * math.sin(a) + o * math.cos(a))


def sbox(name, k, t, o, z, sz, mat, parent):
    """Box on side k. sz = (along wall, depth outward, height)."""
    x, y = side_xy(k, t, o)
    return box(name, sz, (x, y, z), mat, parent, rotation=(0, 0, k * math.pi / 2))


def scyl(name, k, t, o, z, r, depth, mat, parent, verts=16):
    """Disc facing outward from side k."""
    x, y = side_xy(k, t, o)
    return cylinder(name, r, depth, (x, y, z), mat, parent, rotation=(math.pi / 2, 0, k * math.pi / 2), verts=verts)


def mod(root, name):
    m = empty(name)
    m.parent = root
    return m


def shell(parent, h, mat):
    o = W["o"]
    return box("Walls", (2 * o, 2 * o, h), (0, 0, h / 2), mat, parent)


def band(parent, name, z, h, mat, size=14.0):
    return box(name, (size, size, h), (0, 0, z), mat, parent)


def parapet(parent, z0, h, t, mat, size=14.0):
    s = size / 2 - t / 2
    for i, (sx, sy) in enumerate([((size, t, h), (0, s)), ((size, t, h), (0, -s)),
                                  ((t, size - 2 * t, h), (s, 0)), ((t, size - 2 * t, h), (-s, 0))]):
        box("Parapet", sx, (sy[0], sy[1], z0 + h / 2), mat, parent)


def pilasters(parent, h, mat):
    o = W["o"]
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Pilaster", (0.6, 0.6, h), (sx * (o - 0.2), sy * (o - 0.2), h / 2), mat, parent)


def windows(parent, z, n, ww, wh, glass, frame, sides=(0, 1, 2, 3), sill=None, shutter=None, mullion=True, prefix="Window"):
    o = W["o"]
    pitch = 2 * o / n
    for k in sides:
        for i in range(n):
            t = -o + pitch * (i + 0.5)
            sbox(prefix + "Frame", k, t, o + 0.03, z, (ww + 0.3, 0.06, wh + 0.3), frame, parent)
            sbox(prefix, k, t, o + 0.07, z, (ww, 0.06, wh), glass, parent)
            if mullion:
                sbox("Mullion", k, t, o + 0.1, z, (0.07, 0.05, wh), frame, parent)
            if sill:
                sbox("Sill", k, t, o + 0.1, z - wh / 2 - 0.2, (ww + 0.5, 0.2, 0.12), sill, parent)
            if shutter:
                for s in (-1, 1):
                    sbox("Shutter", k, t + s * (ww / 2 + 0.4), o + 0.05, z, (0.5, 0.06, wh + 0.3), shutter, parent)


def awning(parent, k, t0, t1, z, m1, m2, depth=1.0, sw=1.0):
    o = W["o"]
    n = max(1, int(round((t1 - t0) / sw)))
    w = (t1 - t0) / n
    for i in range(n):
        t = t0 + w * (i + 0.5)
        m = m1 if i % 2 == 0 else m2
        x, y = side_xy(k, t, o + depth / 2)
        box("Awning", (w, depth, 0.06), (x, y, z), m, parent, rotation=(-0.3, 0, k * math.pi / 2))
        sbox("AwningValance", k, t, o + depth - 0.03, z - 0.22, (w, 0.05, 0.25), m, parent)


def prism(name, w, d, h, loc, mat, parent):
    """Gable roof prism: ridge along X, base w x d at loc."""
    bm = bmesh.new()
    pts = [(-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0), (-w / 2, 0, h), (w / 2, 0, h)]
    v = [bm.verts.new(p) for p in pts]
    for f in [(0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)]:
        bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = loc
    ob.data.materials.append(mat)
    ob.parent = parent
    return ob


def finish(root, g, f, r):
    """Modules all sit at z=0 for export. STACK=1 in the environment stacks them for a preview only."""
    if os.environ.get("STACK"):
        f.location.z = 4.0
        r.location.z = 7.5
    return root
# ---- end helpers ----



def build():
    """Building D: narrow townhouse, ochre walls, green shutters, stoop, tiled gable roof with dormer."""
    W["o"] = 6.2
    ochre = material("TownWall", (0.7, 0.45, 0.2), 0.8)
    cream = material("TownTrim", (0.85, 0.78, 0.6), 0.7)
    green = material("TownGreen", (0.05, 0.2, 0.1), 0.7)
    tile = material("TownTile", (0.5, 0.12, 0.05), 0.8)
    glass = material("TownGlass", (0.18, 0.4, 0.55), 0.2)
    stone = material("TownStone", (0.45, 0.43, 0.4), 0.9)
    brick = material("TownBrick", (0.42, 0.13, 0.07), 0.9)
    root = empty("BuildingD")

    g = mod(root, "GroundFloor")
    shell(g, 4.0, ochre)
    box("Plinth", (12.6, 12.6, 0.6), (0, 0, 0.3), stone, g)
    band(g, "FloorBand", 3.9, 0.2, cream, 12.8)
    windows(g, 2.3, 2, 1.4, 1.8, glass, cream, shutter=green, sill=cream)
    sbox("Step", 0, 0, 6.6, 0.09, (3.2, 0.8, 0.18), stone, g)
    sbox("Step", 0, 0, 6.45, 0.27, (2.7, 0.5, 0.36), stone, g)
    sbox("Step", 0, 0, 6.35, 0.45, (2.2, 0.3, 0.54), stone, g)
    sbox("DoorFrame", 0, 0, 6.25, 2.1, (2.0, 0.14, 3.0), cream, g)
    sbox("Door", 0, 0, 6.34, 1.9, (1.4, 0.1, 2.5), green, g)
    sbox("DoorTransom", 0, 0, 6.34, 3.3, (1.4, 0.08, 0.4), glass, g)
    sbox("Canopy", 0, 0, 6.6, 3.6, (2.6, 0.8, 0.15), cream, g)

    f = mod(root, "Floor")
    shell(f, 3.5, ochre)
    band(f, "FloorBand", 0.1, 0.2, cream, 12.8)
    windows(f, 1.8, 2, 1.5, 2.2, glass, cream, shutter=green, sill=cream)
    sbox("FlowerBox", 0, -3.1, 6.35, 0.7, (1.8, 0.3, 0.25), green, f)
    sbox("FlowerBox", 0, 3.1, 6.35, 0.7, (1.8, 0.3, 0.25), green, f)

    r = mod(root, "Roof")
    band(r, "Eave", 0.1, 0.2, cream, 13.0)
    prism("RoofTiles", 14.0, 14.0, 2.6, (0, 0, 0.2), tile, r)
    for cx in (-4.0, 4.0):
        box("Chimney", (0.9, 0.9, 1.8), (cx, -2.5, 2.1), brick, r)
        box("ChimneyCap", (1.1, 1.1, 0.12), (cx, -2.5, 3.0), stone, r)
    box("DormerBox", (2.2, 1.2, 1.5), (0, 3.8, 1.3), cream, r)
    box("DormerRoof", (2.6, 1.6, 0.1), (0, 3.8, 2.1), tile, r)
    sbox("DormerWindow", 0, 0, 4.43, 1.3, (1.0, 0.06, 0.9), glass, r)
    sbox("DormerFrame", 0, 0, 4.41, 1.3, (1.3, 0.06, 1.2), green, r)
    return finish(root, g, f, r)
