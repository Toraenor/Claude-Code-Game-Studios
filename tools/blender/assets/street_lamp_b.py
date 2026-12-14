import math
import bpy
from lib import box, cone, cylinder, empty, material, sphere


def blob(name, radius, loc, scale, mat, parent):
    """Squashed/stretched sphere with the scale baked in."""
    o = sphere(name, radius, loc, mat, parent)
    o.scale = scale
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.transform_apply(scale=True)
    return o

"""Street lamp B, 5 m tall: curly-neck swan arm toward +Y with a hanging lantern (cone cap, glowing Lens)."""
def _seg(name, p0, p1, t, mat, parent):
    (y0, z0), (y1, z1) = p0, p1
    return box(name, (t, math.hypot(y1 - y0, z1 - z0), t), (0, (y0 + y1) / 2, (z0 + z1) / 2), mat, parent,
               rotation=(math.atan2(z1 - z0, y1 - y0), 0, 0))


def build():
    metal = material("LampPoleB", (0.1, 0.22, 0.17), 0.5)
    trim = material("LampTrimB", (0.75, 0.6, 0.25), 0.4)
    glow = material("LampLight", (1.0, 0.85, 0.5), 0.3, emission=(1.0, 0.8, 0.4))
    root = empty("StreetLamp")
    cylinder("Base", 0.24, 0.3, (0, 0, 0.15), metal, root, verts=8)
    cone("BaseCollar", 0.2, 0.1, 0.5, (0, 0, 0.55), trim, root, verts=8)
    cylinder("Pole", 0.09, 3.9, (0, 0, 2.5), metal, root, verts=8)
    cylinder("PoleRing", 0.13, 0.08, (0, 0, 3.0), trim, root, verts=8)
    # swan neck: arc up and over, ending in a downward curl at y=1.0
    pts = [(0, 4.4)]
    for i in range(1, 9):
        a = math.pi * i / 8.0
        pts.append((0.5 - 0.5 * math.cos(a), 4.4 + 0.55 * math.sin(a)))
    for i in range(len(pts) - 1):
        _seg("Neck_%d" % i, pts[i], pts[i + 1], 0.09, metal, root)
    cylinder("Hanger", 0.03, 0.2, (0, 1.0, 4.3), trim, root, verts=6)
    cone("LanternCap", 0.26, 0.05, 0.2, (0, 1.0, 4.1), trim, root, verts=8)
    cone("Lens", 0.2, 0.26, 0.36, (0, 1.0, 3.82), glow, root, verts=8)
    cone("LanternBase", 0.12, 0.2, 0.08, (0, 1.0, 3.6), trim, root, verts=8)
    return root
