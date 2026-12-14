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

"""Park tree C, ~5.5 m: umbrella / layered flat crown on a taller trunk, yellower green."""
def build():
    bark = material("TreeBark", (0.2, 0.11, 0.06), 0.9)
    l1 = material("TreeLeafC1", (0.36, 0.5, 0.1), 0.8)
    l2 = material("TreeLeafC2", (0.28, 0.45, 0.09), 0.8)
    root = empty("Tree")
    cone("Trunk", 0.28, 0.2, 3.6, (0, 0, 1.8), bark, root, verts=10)
    cylinder("Branch_L", 0.09, 1.4, (-0.5, 0, 3.9), bark, root, rotation=(0, 0.9, 0), verts=6)
    blob("Crown_Low", 2.2, (0, 0, 4.1), (1, 1, 0.3), l2, root)
    blob("Crown_Top", 1.6, (0.1, 0, 4.9), (1, 1, 0.38), l1, root)
    return root
