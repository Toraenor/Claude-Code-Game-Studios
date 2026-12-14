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

"""Hydrant B: yellow with a chained cap, ~1.0 m tall."""
def build():
    y = material("HydrantYellow", (0.9, 0.65, 0.05), 0.5)
    blk = material("HydrantBlack", (0.1, 0.1, 0.11), 0.5)
    root = empty("Hydrant")
    cylinder("Base", 0.2, 0.1, (0, 0, 0.05), y, root, verts=10)
    cone("Body", 0.16, 0.12, 0.7, (0, 0, 0.45), y, root, verts=10)
    cylinder("Collar", 0.15, 0.06, (0, 0, 0.82), blk, root, verts=10)
    cylinder("Cap", 0.1, 0.12, (0, 0, 0.91), y, root, verts=8)
    cylinder("CapKnob", 0.04, 0.06, (0, 0, 0.99), blk, root, verts=6)
    cylinder("Nozzle_L", 0.065, 0.36, (-0.17, 0, 0.55), blk, root, rotation=(0, math.pi / 2, 0), verts=8)
    cylinder("Nozzle_R", 0.065, 0.36, (0.17, 0, 0.55), blk, root, rotation=(0, math.pi / 2, 0), verts=8)
    for i in range(4):  # chain from nozzle to cap
        a = i / 3.0
        box("Chain_%d" % i, (0.04, 0.04, 0.05), (0.17 - a * 0.1, -0.1 - 0.0, 0.62 + a * 0.2 - 0.12 * math.sin(a * math.pi)), blk, root, rotation=(0, a * 1.0, a * 0.5))
    return root
