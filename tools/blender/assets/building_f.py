"""Building F as stackable modules (GroundFloor 4 m, Floor 3.5 m, Roof) on a 14x14 m footprint, base z=0."""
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
    """Building F: warehouse, ribbed blue-grey walls, roller doors, loading dock, clerestory strips, sawtooth roof."""
    W["o"] = 6.6
    wall = material("WarehouseWall", (0.25, 0.3, 0.34), 0.7)
    rib = material("WarehouseRib", (0.18, 0.22, 0.26), 0.7)
    grey = material("WarehouseDoor", (0.55, 0.57, 0.58), 0.6)
    dark = material("WarehouseDark", (0.05, 0.055, 0.06), 0.7)
    conc = material("WarehouseConcrete", (0.55, 0.55, 0.53), 0.9)
    glass = material("WarehouseGlass", (0.18, 0.4, 0.55), 0.2)
    yellow = material("WarehouseYellow", (0.9, 0.65, 0.05), 0.6)
    roofm = material("WarehouseRoof", (0.3, 0.33, 0.36), 0.6)
    root = empty("BuildingF")

    def ribs(parent, h):
        for k in range(4):
            for i in range(10):
                sbox("Rib", k, -6.3 + 1.4 * i, 6.63, h / 2, (0.14, 0.06, h), rib, parent)

    g = mod(root, "GroundFloor")
    shell(g, 4.0, wall)
    band(g, "Plinth", 0.2, 0.4, conc, 13.4)
    ribs(g, 4.0)
    for t in (-3.4, 3.4):
        sbox("RollerFrame", 0, t, 6.65, 1.85, (4.8, 0.1, 3.7), dark, g)
        sbox("RollerDoor", 0, t, 6.72, 1.8, (4.4, 0.1, 3.4), grey, g)
        for i in range(6):
            sbox("RollerSlat", 0, t, 6.8, 0.5 + i * 0.6, (4.4, 0.04, 0.06), dark, g)
    sbox("DoorFrame", 1, 0, 6.65, 1.2, (1.4, 0.1, 2.5), dark, g)
    sbox("Door", 1, 0, 6.72, 1.15, (1.2, 0.1, 2.3), grey, g)
    sbox("LoadingDock", 3, 0, 6.8, 0.55, (8.0, 0.4, 1.1), conc, g)
    for t in (-2.2, 2.2):
        sbox("DockDoor", 3, t, 6.72, 2.6, (2.2, 0.1, 2.4), grey, g)
    for sx in (-1, 1):
        cylinder("Bollard", 0.12, 0.9, (sx * 6.4, 6.8, 0.45), yellow, g, verts=8)

    f = mod(root, "Floor")
    shell(f, 3.5, wall)
    band(f, "Band", 0.15, 0.3, conc, 13.4)
    ribs(f, 3.5)
    windows(f, 2.4, 5, 2.0, 0.9, glass, dark, mullion=False)

    r = mod(root, "Roof")
    band(r, "Cornice", 0.15, 0.3, rib, 14.0)
    for y in (-4.2, 0.0, 4.2):
        prism("Sawtooth", 12.4, 3.6, 1.3, (0, y, 0.3), roofm, r)
    for x in (-4.0, 0.0, 4.0):
        cylinder("TurbineVent", 0.3, 0.7, (x, -6.0, 0.65), conc, r, verts=10)
        cone("TurbineCap", 0.4, 0.05, 0.4, (x, -6.0, 1.2), grey, r, verts=10)
    box("RoofAccess", (1.6, 2.2, 1.2), (5.0, 2.0, 0.9), conc, r)
    cylinder("Pipe", 0.15, 6.0, (0, 6.2, 0.5), grey, r, rotation=(0, math.pi / 2, 0), verts=8)
    return finish(root, g, f, r)
