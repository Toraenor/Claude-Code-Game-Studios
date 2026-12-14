"""Storm drain A: horizontal-bar street grate in a concrete surround. About 0.94 x 0.54 m grate, 0.06 m high, flush with the road.

Parts: Surround (concrete pad), Frame (cast iron), Pit (dark), Grate (empty) holding the Bar children.
"""
from lib import box, empty, material


def build():
    conc = material("DrainConcrete", (0.3, 0.3, 0.29), 0.95)
    iron = material("DrainIron", (0.07, 0.07, 0.08), 0.6)
    pit = material("DrainPit", (0.01, 0.01, 0.012), 0.9)
    root = empty("StormDrainA")
    box("Surround", (1.5, 0.95, 0.03), (0, 0, 0.015), conc, root)
    for sy in (-1, 1):
        box("Frame", (0.94, 0.07, 0.05), (0, sy * 0.235, 0.025), iron, root)
    for sx in (-1, 1):
        box("Frame", (0.07, 0.4, 0.05), (sx * 0.435, 0, 0.025), iron, root)
    box("Pit", (0.8, 0.4, 0.04), (0, 0, 0.02), pit, root)
    grate = empty("Grate")
    grate.parent = root
    for i in range(8):
        box("Bar", (0.8, 0.03, 0.04), (0, -0.175 + i * 0.05, 0.04), iron, grate)
    box("Brace", (0.03, 0.4, 0.04), (0, 0, 0.04), iron, grate)
    root.location.z += 0.02   # the road surface is at 0.03 m: lift the drain so its top is not coplanar with it (z-fighting)
    return root
