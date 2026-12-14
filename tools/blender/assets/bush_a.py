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

"""Bush A: round, three merged blobs, ~1.4 m wide, 1.0 m tall."""
def build():
    g = material("BushGreenA", (0.18, 0.4, 0.09), 0.85)
    g2 = material("BushGreenA2", (0.25, 0.47, 0.1), 0.85)
    root = empty("Bush")
    blob("Body", 0.65, (0, 0, 0.5), (1, 1, 0.85), g, root)
    blob("Lobe_A", 0.45, (0.4, 0.2, 0.4), (1, 1, 0.9), g2, root)
    blob("Lobe_B", 0.42, (-0.35, -0.2, 0.42), (1, 1, 0.9), g2, root)
    return root
