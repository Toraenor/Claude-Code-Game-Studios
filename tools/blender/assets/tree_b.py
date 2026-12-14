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

"""Park tree B, ~7 m: tall conical (pine-like) crown, three stacked cones, deeper green."""
def build():
    bark = material("TreeBark", (0.2, 0.11, 0.06), 0.9)
    l1 = material("TreeLeafB1", (0.1, 0.33, 0.1), 0.8)
    l2 = material("TreeLeafB2", (0.14, 0.4, 0.1), 0.8)
    root = empty("Tree")
    cylinder("Trunk", 0.25, 2.0, (0, 0, 1.0), bark, root, verts=10)
    cone("Crown_Low", 1.9, 0.5, 2.4, (0, 0, 3.0), l1, root, verts=12)
    cone("Crown_Mid", 1.5, 0.3, 2.2, (0, 0, 4.4), l2, root, verts=12)
    cone("Crown_Top", 1.0, 0.0, 2.0, (0, 0, 6.0), l1, root, verts=12)
    return root
