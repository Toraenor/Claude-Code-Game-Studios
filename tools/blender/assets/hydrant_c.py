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

"""Hydrant C: short stubby, ~0.8 m tall, warm orange body with a cream dome (same family as a/b)."""
def build():
    o = material("HydrantOrange", (1.0, 0.42, 0.06), 0.5)
    w = material("HydrantWhite", (1.0, 0.93, 0.75), 0.5)
    root = empty("Hydrant")
    cylinder("Body", 0.2, 0.55, (0, 0, 0.275), o, root, verts=10)
    cylinder("Rim", 0.25, 0.1, (0, 0, 0.05), o, root, verts=10)
    cylinder("Collar", 0.23, 0.06, (0, 0, 0.55), w, root, verts=10)
    blob("Dome", 0.2, (0, 0, 0.58), (1, 1, 0.75), o, root)
    cylinder("TopNut", 0.07, 0.1, (0, 0, 0.74), w, root, verts=8)
    cylinder("Nozzle_L", 0.08, 0.56, (0, 0, 0.35), w, root, rotation=(0, math.pi / 2, 0), verts=8)
    return root
