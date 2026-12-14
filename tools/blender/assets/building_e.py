"""Building E as stackable modules (GroundFloor 4 m, Floor 3.5 m, Roof) on a 14x14 m footprint, base z=0."""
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
    """Building E: pizzeria, cream walls with red band, checker trim, striped awning, portholes, pizza sign on the roof."""
    W["o"] = 6.0
    cream = material("PizzeriaWall", (0.85, 0.74, 0.5), 0.8)
    red = material("PizzeriaRed", (0.72, 0.1, 0.05), 0.6)
    dark = material("PizzeriaDark", (0.16, 0.09, 0.06), 0.6)
    glass = material("PizzeriaGlass", (0.32, 0.5, 0.48), 0.2)
    metal = material("PizzeriaMetal", (0.66, 0.56, 0.42), 0.5)
    crust = material("PizzaCrust", (0.65, 0.33, 0.07), 0.8)
    cheese = material("PizzaCheese", (0.95, 0.65, 0.1), 0.6)
    pepp = material("PizzaPepperoni", (0.55, 0.05, 0.03), 0.7)
    lit = material("PizzeriaOpenSign", (1.0, 0.85, 0.4), 0.3, emission=(1.0, 0.8, 0.35))
    root = empty("BuildingE")

    g = mod(root, "GroundFloor")
    shell(g, 4.0, cream)
    box("Plinth", (12.2, 12.2, 1.0), (0, 0, 0.5), red, g)
    windows(g, 2.2, 2, 4.4, 1.8, glass, red, sides=(0, 3), mullion=False)
    windows(g, 2.1, 3, 1.4, 1.2, glass, red, sides=(1, 2))
    for k in (0, 3):
        for i in range(16):
            sbox("Check", k, -5.625 + 0.75 * i, 6.05, 3.75, (0.75, 0.1, 0.3), dark if i % 2 else cream, g)
    sbox("DoorFrame", 0, 0, 6.05, 1.4, (1.9, 0.1, 2.8), red, g)
    sbox("Door", 0, 0, 6.12, 1.3, (1.5, 0.08, 2.6), dark, g)
    sbox("DoorGlass", 0, 0, 6.18, 1.7, (1.0, 0.05, 1.5), glass, g)
    sbox("OpenSign", 0, 1.3, 6.1, 2.2, (0.7, 0.05, 0.3), lit, g)
    awning(g, 0, -6, 6, 3.5, red, cream)
    awning(g, 3, -6, 6, 3.45, red, cream)

    f = mod(root, "Floor")
    shell(f, 3.5, cream)
    box("RedBand", (12.15, 12.15, 0.5), (0, 0, 3.0), red, f)
    for k in (0, 1, 2, 3):
        for t in (-4.0, 0.0, 4.0):
            scyl("PortholeRim", k, t, 6.03, 1.7, 0.95, 0.06, red, f)
            scyl("Porthole", k, t, 6.07, 1.7, 0.75, 0.06, glass, f)

    r = mod(root, "Roof")
    band(r, "Cornice", 0.2, 0.4, red, 14.0)
    parapet(r, 0.38, 0.52, 0.25, cream, 13.6)
    cylinder("SignPole", 0.1, 1.4, (0, 2.0, 1.1), metal, r, verts=8)
    rot = (math.pi / 2, 0, 0)
    cylinder("PizzaCrust", 1.0, 0.25, (0, 2.0, 2.1), crust, r, rotation=rot, verts=24)
    cylinder("PizzaCheese", 0.85, 0.29, (0, 2.0, 2.1), cheese, r, rotation=rot, verts=24)
    for px, pz in ((0, 0.4), (0.45, -0.1), (-0.45, -0.1), (0.2, -0.5), (-0.25, -0.5)):
        cylinder("PizzaPepperoni", 0.17, 0.33, (px, 2.0, 2.1 + pz), pepp, r, rotation=rot, verts=10)
    box("VentHood", (1.6, 1.2, 0.8), (-3.5, -2.5, 0.8), metal, r)
    cylinder("VentPipe", 0.3, 1.2, (-3.5, -2.5, 1.6), metal, r, verts=10)
    cone("VentCap", 0.45, 0.05, 0.3, (-3.5, -2.5, 2.35), metal, r, verts=10)
    box("RoofAC", (1.8, 1.2, 0.8), (3.5, -2.5, 0.8), metal, r)
    # roof props sink 2 cm into the deck so no prop face is coplanar with the deck top (z-fighting)
    for ch in list(r.children):
        if ch.name.split(".")[0] not in ("Cornice", "SlabEdge", "Parapet"):
            ch.location.z -= 0.02
    return finish(root, g, f, r)
