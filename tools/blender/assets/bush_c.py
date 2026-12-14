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

"""Bush C: flowering round bush, ~1.3 m wide, 1.1 m tall, pink and yellow dots."""
def build():
    g = material("BushGreenC", (0.2, 0.4, 0.1), 0.85)
    pink = material("BushFlowerPink", (0.9, 0.3, 0.5), 0.6)
    yel = material("BushFlowerYellow", (0.95, 0.8, 0.15), 0.6)
    root = empty("Bush")
    blob("Body", 0.62, (0, 0, 0.55), (1, 1, 0.9), g, root)
    blob("Lobe", 0.4, (0.35, -0.2, 0.4), (1, 1, 0.9), g, root)
    pts = [(0.3, 0.45, 0.8), (-0.4, 0.3, 0.7), (0.0, -0.5, 0.75), (-0.2, 0.0, 1.07),
           (0.5, -0.1, 0.8), (-0.55, -0.2, 0.55), (0.25, 0.1, 1.0), (0.6, 0.25, 0.45)]
    for i, p in enumerate(pts):
        sphere("Flower_%d" % i, 0.09, p, pink if i % 2 == 0 else yel, root)
    return root
