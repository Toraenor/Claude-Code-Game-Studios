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

"""Bush B: hedge-like block, 1.6 x 0.8 x 1.0 m, rounded top bumps."""
def build():
    g = material("BushGreenB", (0.14, 0.34, 0.1), 0.85)
    g2 = material("BushGreenB2", (0.2, 0.42, 0.1), 0.85)
    root = empty("Bush")
    box("Hedge", (1.6, 0.8, 0.7), (0, 0, 0.35), g, root)
    for i, x in enumerate((-0.5, 0, 0.5)):
        blob("Top_%d" % i, 0.4, (x, 0, 0.7), (1, 1, 0.75), g2, root)
    return root
