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

"""Hydrant A: classic red, ~0.9 m tall."""
def build():
    red = material("HydrantRed", (0.7, 0.06, 0.05), 0.5)
    dark = material("HydrantCap", (0.4, 0.04, 0.04), 0.5)
    root = empty("Hydrant")
    cylinder("Base", 0.2, 0.1, (0, 0, 0.05), red, root, verts=10)
    cylinder("Body", 0.14, 0.55, (0, 0, 0.37), red, root, verts=10)
    cylinder("Band", 0.17, 0.07, (0, 0, 0.62), dark, root, verts=10)
    blob("Dome", 0.15, (0, 0, 0.68), (1, 1, 0.8), red, root)
    cylinder("TopNut", 0.05, 0.1, (0, 0, 0.85), dark, root, verts=6)
    cylinder("Nozzle_L", 0.06, 0.34, (-0.17, 0, 0.45), dark, root, rotation=(0, math.pi / 2, 0), verts=8)
    cylinder("Nozzle_R", 0.06, 0.34, (0.17, 0, 0.45), dark, root, rotation=(0, math.pi / 2, 0), verts=8)
    cylinder("Nozzle_F", 0.075, 0.2, (0, 0.17, 0.4), dark, root, rotation=(math.pi / 2, 0, 0), verts=8)
    return root
