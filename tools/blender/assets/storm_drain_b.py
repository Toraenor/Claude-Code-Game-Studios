"""Storm drain B: kerb-inlet drain. Grate with cross bars next to a kerb opening (the throat slot) on the +Y edge. 0.06 m high max.

Parts: Surround, KerbStrip (kerb line along +Y edge), KerbOpening (dark slot), Frame, Pit, Grate (empty with Bar children).
+Y is the kerb side.
"""
from lib import box, empty, material


def build():
    conc = material("DrainConcrete", (0.3, 0.3, 0.29), 0.95)
    kerb = material("DrainKerb", (0.5, 0.5, 0.48), 0.9)
    iron = material("DrainIron", (0.07, 0.07, 0.08), 0.6)
    pit = material("DrainPit", (0.01, 0.01, 0.012), 0.9)
    root = empty("StormDrainB")
    box("Surround", (1.6, 0.9, 0.03), (0, 0, 0.015), conc, root)
    box("KerbStrip", (1.6, 0.16, 0.06), (0, 0.37, 0.03), kerb, root)
    box("KerbOpening", (0.9, 0.12, 0.062), (0, 0.37, 0.031), pit, root)
    for sy in (-1, 1):
        box("Frame", (0.94, 0.06, 0.05), (0, -0.05 + sy * 0.22, 0.025), iron, root)
    for sx in (-1, 1):
        box("Frame", (0.06, 0.38, 0.05), (sx * 0.44, -0.05, 0.025), iron, root)
    box("Pit", (0.82, 0.38, 0.04), (0, -0.05, 0.02), pit, root)
    grate = empty("Grate")
    grate.parent = root
    for i in range(12):
        box("Bar", (0.03, 0.38, 0.04), (-0.4 + i * 0.0727, -0.05, 0.04), iron, grate)
    root.location.z += 0.02   # the road surface is at 0.03 m: lift the drain so its top is not coplanar with it (z-fighting)
    return root
