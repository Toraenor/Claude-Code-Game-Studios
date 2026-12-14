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

"""Street lamp C, 5 m tall: twin-head lamp, a crossbar along X with a Lens_L and Lens_R pointing toward +Y."""
def build():
    metal = material("LampPoleC", (0.25, 0.25, 0.28), 0.5)
    trim = material("LampTrimC", (0.5, 0.1, 0.1), 0.5)
    glow = material("LampLight", (1.0, 0.85, 0.5), 0.3, emission=(1.0, 0.8, 0.4))
    root = empty("StreetLamp")
    cylinder("Base", 0.25, 0.2, (0, 0, 0.1), metal, root, verts=12)
    cone("BaseCollar", 0.2, 0.12, 0.4, (0, 0, 0.4), trim, root, verts=12)
    cylinder("Pole", 0.1, 4.4, (0, 0, 2.6), metal, root, verts=12)
    cylinder("PoleRing", 0.15, 0.08, (0, 0, 4.0), trim, root, verts=12)
    box("Crossbar", (1.5, 0.12, 0.12), (0, 0, 4.8), metal, root)
    box("Joint", (0.25, 0.25, 0.25), (0, 0, 4.8), trim, root)
    for s, n in ((-1, "L"), (1, "R")):
        x = s * 0.75
        box("Arm_" + n, (0.09, 0.8, 0.09), (x, 0.4, 4.8), metal, root)
        box("Head_" + n, (0.4, 0.6, 0.1), (x, 0.85, 4.74), metal, root)
        cone("HeadCap_" + n, 0.3, 0.17, 0.12, (x, 0.85, 4.8), metal, root, verts=8)
        box("Lens_" + n, (0.3, 0.46, 0.08), (x, 0.85, 4.66), glow, root)
    return root
