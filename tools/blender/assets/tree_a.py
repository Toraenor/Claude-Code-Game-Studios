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

"""Park tree A, ~6 m: round blobby crown of 4 overlapping blobs, warm mid green."""
def build():
    bark = material("TreeBark", (0.2, 0.11, 0.06), 0.9)
    leaf = material("TreeLeafA", (0.2, 0.42, 0.09), 0.8)
    leaf2 = material("TreeLeafA2", (0.3, 0.5, 0.1), 0.8)
    root = empty("Tree")
    cone("Trunk", 0.3, 0.2, 3.0, (0, 0, 1.5), bark, root, verts=10)
    blob("Crown_Main", 1.5, (0, 0, 4.3), (1, 1, 0.95), leaf, root)
    blob("Crown_B", 1.1, (0.9, 0.3, 3.8), (1, 1, 0.9), leaf2, root)
    blob("Crown_C", 1.1, (-0.8, -0.5, 3.9), (1, 1, 0.9), leaf2, root)
    blob("Crown_Top", 1.0, (0.1, 0.1, 5.1), (1, 1, 0.9), leaf, root)
    return root
