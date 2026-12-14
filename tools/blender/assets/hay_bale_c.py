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

"""Hay bale C: stack of two small rectangular bales (0.9 x 0.45 x 0.45 m), top one turned 90 deg."""
def build():
    s = material("Straw", (0.75, 0.55, 0.18), 0.95)
    s2 = material("StrawLight", (0.85, 0.65, 0.25), 0.95)
    d = material("StrawDark", (0.55, 0.38, 0.1), 0.95)
    root = empty("HayBale")
    box("Bale_Bottom", (0.9, 0.45, 0.45), (0, 0, 0.225), s, root)
    box("Bale_Top", (0.9, 0.45, 0.45), (0.05, 0, 0.675), s2, root, rotation=(0, 0, math.radians(90)))
    for i, x in enumerate((-0.22, 0.22)):
        box("Strap_B%d" % i, (0.04, 0.47, 0.47), (x, 0, 0.225), d, root)
        box("Strap_T%d" % i, (0.47, 0.04, 0.47), (0.05, x, 0.675), d, root)
    return root
