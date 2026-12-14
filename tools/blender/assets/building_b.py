"""Building B as stackable modules (GroundFloor 4 m, Floor 3.5 m, Roof) on a 14x14 m footprint, base z=0."""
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
    """Building B: brick apartment block, stone trim and pilasters, entrance with canopy, chimneys and antenna."""
    W["o"] = 6.8
    brick = material("BrickWall", (0.42, 0.13, 0.07), 0.9)
    stone = material("BrickStone", (0.62, 0.55, 0.42), 0.8)
    glass = material("BrickGlass", (0.18, 0.4, 0.55), 0.2)
    frame = material("BrickFrame", (0.85, 0.8, 0.68), 0.7)
    wood = material("BrickDoor", (0.25, 0.12, 0.05), 0.6)
    dark = material("BrickDark", (0.08, 0.08, 0.09), 0.7)
    metal = material("BrickMetal", (0.45, 0.47, 0.5), 0.5)
    root = empty("BuildingB")

    g = mod(root, "GroundFloor")
    shell(g, 4.0, brick)
    box("Plinth", (13.8, 13.8, 1.0), (0, 0, 0.5), stone, g)
    pilasters(g, 4.0, stone)
    band(g, "FloorBand", 3.85, 0.3, stone, 13.9)
    windows(g, 2.3, 4, 1.2, 1.6, glass, frame, sill=stone)
    sbox("DoorSurround", 0, 0, 6.9, 1.6, (2.6, 0.24, 3.0), stone, g)
    sbox("Door", 0, 0, 7.0, 1.4, (1.8, 0.08, 2.5), wood, g)
    sbox("DoorTransom", 0, 0, 6.97, 2.8, (1.6, 0.06, 0.4), glass, g)
    sbox("Canopy", 0, 0, 6.8, 3.2, (3.0, 0.4, 0.12), dark, g)
    sbox("Step", 0, 0, 6.95, 0.1, (3.0, 0.1, 0.2), stone, g)

    f = mod(root, "Floor")
    shell(f, 3.5, brick)
    pilasters(f, 3.5, stone)
    band(f, "FloorBand", 0.15, 0.3, stone, 13.9)
    windows(f, 1.9, 4, 1.3, 2.0, glass, frame, sill=stone)
    for i in range(4):
        t = -6.8 + 3.4 * (i + 0.5)
        sbox("JulietRail", 0, t, 7.0, 1.0, (1.5, 0.05, 0.07), metal, f)
        sbox("JulietPost", 0, t - 0.7, 7.0, 0.8, (0.05, 0.05, 0.5), metal, f)
        sbox("JulietPost", 0, t + 0.7, 7.0, 0.8, (0.05, 0.05, 0.5), metal, f)

    r = mod(root, "Roof")
    band(r, "Cornice", 0.25, 0.5, stone, 14.0)
    parapet(r, 0.48, 0.72, 0.3, brick, 13.6)
    for cx in (-4.0, 4.0):
        box("Chimney", (1.0, 1.0, 1.8), (cx, -3.0, 1.4), brick, r)
        box("ChimneyCap", (1.3, 1.3, 0.15), (cx, -3.0, 2.35), stone, r)
    cylinder("Vent", 0.15, 0.8, (-1.5, 3.0, 0.9), metal, r, verts=8)
    cone("VentCap", 0.28, 0.02, 0.2, (-1.5, 3.0, 1.4), metal, r, verts=8)
    box("RoofAC", (2.2, 1.4, 0.9), (3.0, 3.5, 0.95), metal, r)
    cylinder("Fan", 0.45, 0.06, (3.0, 3.5, 1.42), dark, r, verts=12)
    cylinder("Mast", 0.04, 2.4, (-3.0, 4.5, 1.7), metal, r, verts=6)
    for zz, ln in ((1.5, 1.0), (1.9, 0.8), (2.3, 0.6)):
        box("MastBar", (ln, 0.04, 0.04), (-3.0, 4.5, zz), metal, r)
    # roof props sink 2 cm into the deck so no prop face is coplanar with the deck top (z-fighting)
    for ch in list(r.children):
        if ch.name.split(".")[0] not in ("Cornice", "SlabEdge", "Parapet"):
            ch.location.z -= 0.02
    return finish(root, g, f, r)
