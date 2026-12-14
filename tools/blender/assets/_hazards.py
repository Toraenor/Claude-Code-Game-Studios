"""Road hazards: cones, potholes, oil slicks, speed bumps. Origin = centre of the base, on the ground.

Each public function takes a variant letter ("a".."c") and returns the root empty (Cone_A, Pothole_B, ...).
"""
import math
import random
import bpy
from lib import box, cylinder, cone as cone_prim, empty, material
import _common as C


# ---------------------------------------------------------------- cones
def cone(v):
    orange = material("ConeOrange", (1.0, 0.5, 0.06), 0.9)
    white = material("ConeWhite", (1.0, 0.95, 0.8), 0.9)
    black = material("ConeBase", (0.1, 0.1, 0.1), 0.8)
    silver = material("ConeReflective", (1.0, 0.96, 0.82), 0.6)
    root = empty("Cone_" + v.upper())

    def body(zb, zt, rb, rt, verts):
        cone_prim("Body", rb, rt, zt - zb, (0, 0, (zb + zt) / 2), orange, root, verts=verts)

        def r(z):
            return rb + (rt - rb) * (z - zb) / (zt - zb)

        def band(name, za, zc, mat):
            cone_prim(name, r(za) + 0.012, r(zc) + 0.012, zc - za, (0, 0, (za + zc) / 2), mat, root, verts=verts)
        return band

    if v == "a":  # classic: square base, two white stripes
        box("Base", (0.55, 0.55, 0.05), (0, 0, 0.025), black, root)
        band = body(0.05, 0.8, 0.2, 0.045, 12)
        band("Band_Lower", 0.28, 0.43, white)
        band("Band_Upper", 0.5, 0.62, white)
    elif v == "b":  # tall slim, four alternating stripes
        box("Base", (0.5, 0.5, 0.04), (0, 0, 0.02), black, root)
        box("BaseFoot", (0.4, 0.4, 0.03), (0, 0, 0.055), black, root)
        band = body(0.07, 0.8, 0.14, 0.03, 8)
        for i, (za, zc) in enumerate([(0.17, 0.27), (0.35, 0.45), (0.53, 0.63)]):
            band("Band_%d" % i, za, zc, white)
        cylinder("Tip", 0.04, 0.05, (0, 0, 0.805), black, root, verts=8)
    else:  # weighted rubber base, reflective collar
        cylinder("Base", 0.275, 0.08, (0, 0, 0.04), black, root, verts=8)
        cone_prim("BaseTaper", 0.24, 0.19, 0.06, (0, 0, 0.11), black, root, verts=8)
        band = body(0.14, 0.8, 0.17, 0.045, 12)
        band("Band_Reflective", 0.3, 0.5, silver)
        band("Band_Narrow", 0.6, 0.67, silver)
    return root


# ---------------------------------------------------------------- potholes
def pothole(v):
    rim_m = material("PotholeRim", (0.72, 0.64, 0.5), 0.95)
    hole_m = material("PotholeHole", (0.01, 0.01, 0.01), 0.95)
    chip_m = material("PotholeChip", (1.0, 0.5, 0.06), 0.8)
    crack_m = material("PotholeCrack", (0.07, 0.065, 0.065), 0.9)
    grav_m = material("PotholeGravel", (0.34, 0.32, 0.29), 0.95)
    root = empty("Pothole_" + v.upper())
    rng = random.Random({"a": 11, "b": 22, "c": 33}[v])
    n = 18
    if v == "a":  # round
        outer = C.blob(1.3, 1.25, n, 0.03, rng)
        inner = [(x * 0.62, y * 0.62) for x, y in outer]
    elif v == "b":  # jagged
        outer = [(math.cos(6.283185 * i / n) * (1.2 + rng.uniform(-0.16, 0.18)),
                  math.sin(6.283185 * i / n) * (1.2 + rng.uniform(-0.16, 0.18))) for i in range(n)]
        inner = [(x * rng.uniform(0.4, 0.64), y * rng.uniform(0.4, 0.64)) for x, y in outer]
    else:  # cracked with gravel
        outer = C.blob(1.2, 1.15, n, 0.04, rng)
        inner = [(x * 0.6, y * 0.6) for x, y in outer]
    # the road surface is at 0.03 m: the hole sits 1.5 cm ABOVE it (a top at 0.03 shared its plane with the road: z-fighting)
    C.ring("Rim", outer, inner, 0.065, 0.045, rim_m, root)
    C.slab("Hole", inner, 0.0, 0.045, hole_m, root)
    for i in range(0, n, 2):  # orange hazard chips on the rim (top at 0.08 m)
        mx, my = (outer[i][0] + inner[i][0]) / 2, (outer[i][1] + inner[i][1]) / 2
        box("Chip_%d" % i, (0.27, 0.19, 0.025), (mx, my, 0.0725), chip_m, root, rotation=(0, 0, math.atan2(my, mx)))
    if v == "a":
        for i in range(5):  # a few broken chunks on the rim
            a = rng.uniform(0, 6.283)
            box("Chunk_%d" % i, (rng.uniform(0.12, 0.25), rng.uniform(0.12, 0.2), 0.03),
                (math.cos(a) * 1.08, math.sin(a) * 1.04, 0.065), rim_m, root, rotation=(0, 0, rng.uniform(0, 3)))
    if v == "c":
        for i in range(6):
            a = 6.283 * i / 6 + rng.uniform(-0.2, 0.2)
            box("Crack_%d" % i, (0.06, rng.uniform(0.5, 0.7), 0.012),
                (math.cos(a) * 1.07, math.sin(a) * 1.04, 0.066), crack_m, root, rotation=(0, 0, a - math.pi / 2 + rng.uniform(-0.2, 0.2)))
        for i in range(16):
            a = rng.uniform(0, 6.283)
            d = rng.uniform(0.0, 0.6)
            s = rng.uniform(0.08, 0.17)
            box("Gravel_%d" % i, (s, s * rng.uniform(0.7, 1.2), 0.05), (math.cos(a) * d, math.sin(a) * d, 0.055),
                grav_m, root, rotation=(0, 0, rng.uniform(0, 3)))
    return root


# ---------------------------------------------------------------- oil slicks
def oil_slick(v):
    edge = material("OilEdge", (0.1, 0.06, 0.2), 0.35)
    gloss = material("OilGloss", (0.03, 0.02, 0.07), 0.05)
    splat = material("OilSplat", (0.015, 0.01, 0.035), 0.1)
    root = empty("OilSlick_" + v.upper())
    seed, wob, lobes, nsp = {"a": (5, 0.1, 3, 4), "b": (7, 0.13, 4, 6), "c": (9, 0.16, 3, 8)}[v]
    rng = random.Random(seed)
    outer = C.blob(2.2, 1.8, 72, wob * 0.8, rng, lobes, 0.2)
    C.slab("Slick", outer, 0.0, 0.055, edge, root)
    C.slab("Gloss", [(x * 0.62, y * 0.62) for x, y in C.blob(2.2, 1.8, 64, wob, rng, lobes + 1, 0.2)], 0.0, 0.075, gloss, root)
    for i in range(nsp):
        a = rng.uniform(0, 6.283)
        d = rng.uniform(0.55, 0.85)
        r = rng.uniform(0.15, 0.4)
        cx, cy = math.cos(a) * 2.2 * d, math.sin(a) * 1.8 * d
        pts = [(cx + x, cy + y) for x, y in C.blob(r, r * rng.uniform(0.6, 1.0), 24, 0.12, rng, 3, 0.2)]
        C.slab("Splatter_%d" % i, pts, 0.0, 0.065, splat, root)
    return root


# ---------------------------------------------------------------- speed bumps
BUMP_PROFILE = [(-0.45, 0.0), (-0.36, 0.7), (-0.15, 1.0), (0.15, 1.0), (0.36, 0.7), (0.45, 0.0)]


def _hump(h, x0, x1):
    return [(y, z * h) for y, z in BUMP_PROFILE]


def speed_bump(v):
    yellow = material("BumpYellow", (0.95, 0.78, 0.12), 0.6)
    black = material("BumpBlack", (0.04, 0.04, 0.045), 0.7)
    white = material("BumpStud", (0.85, 0.85, 0.8), 0.3)
    root = empty("SpeedBump_" + v.upper())
    if v == "a":  # 12 stripes of 0.9 m
        for i in range(12):
            x0 = -5.4 + i * 0.9
            C.prism_x("Stripe_%d" % i, _hump(0.12, 0, 0), x0, x0 + 0.9, yellow if i % 2 == 0 else black, root)
    elif v == "b":  # studded: yellow hump, black cross bands, white studs on the bands
        C.prism_x("Body", _hump(0.12, 0, 0), -5.4, 5.4, yellow, root)
        for i in range(6):
            x0 = -4.5 + i * 1.8
            C.prism_x("Band_%d" % i, _hump(0.126, 0, 0), x0, x0 + 0.9, black, root)
            for k, sy in enumerate((-0.18, 0.18)):
                cylinder("Stud_%d" % (i * 2 + k), 0.1, 0.04, (x0 + 0.45, sy, 0.14), white, root, verts=8)
    else:  # six chunky rubber segments, yellow couplings between, yellow top stripe
        for i in range(6):
            xc = -4.5 + i * 1.8
            xa = xc - 0.75 - (0.15 if i == 0 else 0)
            xb = xc + 0.75 + (0.15 if i == 5 else 0)
            C.prism_x("Rubber_%d" % i, _hump(0.12, 0, 0), xa, xb, black, root)
            box("Strip_%d" % i, (1.2, 0.3, 0.02), (xc, 0, 0.13), yellow, root)
        for i in range(5):
            C.prism_x("Coupling_%d" % i, _hump(0.12, 0, 0), -3.6 + i * 1.8 - 0.15, -3.6 + i * 1.8 + 0.15, yellow, root)
    return root
