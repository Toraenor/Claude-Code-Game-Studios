"""Storm drain C: round manhole-style grate, 0.7 m diameter, 0.06 m high, flush with the road.

Parts: Surround (concrete disc), Rim (cast-iron ring), Pit, Grate (empty with Spoke children and Hub).
"""
import math
from lib import box, cylinder, empty, material


def build():
    conc = material("DrainConcrete", (0.3, 0.3, 0.29), 0.95)
    iron = material("DrainIron", (0.07, 0.07, 0.08), 0.6)
    pit = material("DrainPit", (0.01, 0.01, 0.012), 0.9)
    root = empty("StormDrainC")
    cylinder("Surround", 0.6, 0.03, (0, 0, 0.015), conc, root, verts=24)
    cylinder("Rim", 0.37, 0.05, (0, 0, 0.025), iron, root, verts=24)
    cylinder("Pit", 0.3, 0.052, (0, 0, 0.026), pit, root, verts=24)
    grate = empty("Grate")
    grate.parent = root
    for i in range(6):
        box("Spoke", (0.6, 0.035, 0.04), (0, 0, 0.04), iron, grate, rotation=(0, 0, i * math.pi / 6))
    cylinder("Hub", 0.09, 0.06, (0, 0, 0.03), iron, grate, verts=12)
    cylinder("InnerRing", 0.17, 0.03, (0, 0, 0.035), iron, grate, verts=16)
    root.location.z += 0.02   # the road surface is at 0.03 m: lift the drain so its top is not coplanar with it (z-fighting)
    return root
