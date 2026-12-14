"""Street lamp, 5 m tall. Pole base at the origin (ground), arm reaching toward +Y.

Parts: Base collar, tapered Pole, curved Arm (3 angled segments), lamp Head with a glowing Lens.
"""
import math
from lib import box, cone, cylinder, empty, material, sphere


def _segment(name, p0, p1, thickness, mat, parent):
    """Square-section beam between two points (y, z plane at x=0)."""
    (y0, z0), (y1, z1) = p0, p1
    length = math.hypot(y1 - y0, z1 - z0)
    ang = math.atan2(z1 - z0, y1 - y0)  # angle above +Y
    return box(name, (thickness, length, thickness), (0, (y0 + y1) / 2, (z0 + z1) / 2), mat, parent, rotation=(ang, 0, 0))


def build():
    metal = material("LampPole", (0.12, 0.13, 0.15), 0.5)
    trim = material("LampTrim", (0.22, 0.24, 0.27), 0.5)
    glow = material("LampLight", (1.0, 0.85, 0.5), 0.3, emission=(1.0, 0.8, 0.4))
    root = empty("StreetLamp")

    cylinder("Base", 0.26, 0.25, (0, 0, 0.125), metal, root, verts=10)
    cone("BaseCollar", 0.2, 0.11, 0.45, (0, 0, 0.47), trim, root, verts=10)
    cone("Pole", 0.11, 0.065, 4.3, (0, 0, 2.7), metal, root, verts=10)
    cylinder("PoleRing", 0.14, 0.08, (0, 0, 4.2), trim, root, verts=10)

    # curved arm: up, bend, reach out toward +Y
    _segment("Arm_A", (0, 4.7), (0.1, 4.95), 0.12, metal, root)
    _segment("Arm_B", (0.1, 4.95), (0.5, 5.07), 0.11, metal, root)
    _segment("Arm_C", (0.5, 5.07), (1.0, 4.98), 0.1, metal, root)

    # lamp head: housing hanging at the end of the arm
    box("Head", (0.42, 0.66, 0.1), (0, 1.0, 4.96), metal, root)
    cone("HeadCap", 0.36, 0.2, 0.14, (0, 1.0, 5.03), metal, root, verts=8)
    box("Lens", (0.32, 0.52, 0.1), (0, 1.0, 4.86), glow, root)
    box("LensRim", (0.4, 0.6, 0.04), (0, 1.0, 4.91), trim, root)
    return root
