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

"""Hay bale A: round roll on its side (axis along X), 1.4 m diameter, 1.2 m long."""
def build():
    s = material("Straw", (0.75, 0.55, 0.18), 0.95)
    d = material("StrawDark", (0.55, 0.38, 0.1), 0.95)
    root = empty("HayBale")
    r = math.pi / 2
    cylinder("Roll", 0.7, 1.2, (0, 0, 0.7), s, root, rotation=(0, r, 0), verts=20)
    for i, x in enumerate((-0.35, 0.35)):
        cylinder("Band_%d" % i, 0.715, 0.06, (x, 0, 0.7), d, root, rotation=(0, r, 0), verts=20)
    for i, x in enumerate((-0.61, 0.61)):
        cylinder("Core_%d" % i, 0.25, 0.02, (x, 0, 0.7), d, root, rotation=(0, r, 0), verts=12)
    return root
