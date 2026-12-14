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

"""Hay bale B: rectangular bale 1.2 x 0.6 x 0.6 m with two straps."""
def build():
    s = material("Straw", (0.75, 0.55, 0.18), 0.95)
    d = material("StrawDark", (0.55, 0.38, 0.1), 0.95)
    root = empty("HayBale")
    box("Bale", (1.2, 0.6, 0.6), (0, 0, 0.3), s, root)
    for i, x in enumerate((-0.3, 0.3)):
        box("Strap_%d" % i, (0.05, 0.62, 0.62), (x, 0, 0.3), d, root)
    return root
