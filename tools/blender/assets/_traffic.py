"""Traffic cars: sedan, van, tractor (3 variants each). Nose = +Y, origin on the ground at the centre.

Paintable parts are named Paint_* and use the material CarPaint (warm pale cream; the game tints it); glass = CarGlass, tyres = Tyre.
Wheel_FL/FR/RL/RR are empties at the axle centre (tyre bottom at z=0) with Tyre and Hub children.
"""
import math
import bpy
from lib import box, cylinder, empty, material
import _common as C


_ACCENT = {"a": (0.62, 0.42, 0.12), "b": (0.3, 0.4, 0.2), "c": (0.7, 0.5, 0.15)}  # tractor ochre / dusty green / mustard


def _mats(tractor=None):
    trim = (0.14, 0.09, 0.06)
    return dict(
        accent=material("TractorAccent_" + tractor, _ACCENT[tractor], 0.7) if tractor else material("CarTrim", trim, 0.6),
        paint=material("CarPaint", (1.0, 0.86, 0.56), 0.6),
        glass=material("CarGlass", (0.2, 0.38, 0.45), 0.2),
        tyre=material("Tyre", (0.05, 0.04, 0.04), 0.9),
        trim=material("CarTrim", trim, 0.6),
        hub=material("CarHub", (0.72, 0.6, 0.4), 0.4),
        lamp=material("CarHeadlight", (1.0, 0.85, 0.45), 0.3, emission=(1.0, 0.8, 0.35)),
        tail=material("CarTaillight", (0.9, 0.03, 0.02), 0.3, emission=(1.0, 0.05, 0.02)),
    )


def _wheel(name, x, y, r, width, root, m, verts=16):
    w = empty(name, (x, y, r))
    w.parent = root
    rot = (0, math.pi / 2, 0)
    t = cylinder(name + "_Tyre", r, width, (x, y, r), m["tyre"], None, rot, verts=verts)
    h = cylinder(name + "_Hub", r * 0.5, width + 0.04, (x, y, r), m["hub"], None, rot, verts=8)
    for o in (t, h):
        o.parent = w
        o.matrix_parent_inverse = w.matrix_world.inverted()


def _four_wheels(root, m, x, y_front, y_rear, r_front, r_rear, w_front, w_rear, x_rear=None, flares=True):
    x_rear = x if x_rear is None else x_rear
    _wheel("Wheel_FL", -x, y_front, r_front, w_front, root, m)
    _wheel("Wheel_FR", x, y_front, r_front, w_front, root, m)
    _wheel("Wheel_RL", -x_rear, y_rear, r_rear, w_rear, root, m)
    _wheel("Wheel_RR", x_rear, y_rear, r_rear, w_rear, root, m)
    if not flares:
        return
    # fender flares: a cap over each wheel so the tyre tucks under the body instead of poking through it
    for nm, sx, y, r, w in (("FL", -x, y_front, r_front, w_front), ("FR", x, y_front, r_front, w_front),
                            ("RL", -x_rear, y_rear, r_rear, w_rear), ("RR", x_rear, y_rear, r_rear, w_rear)):
        box("Paint_Flare_" + nm, (w + 0.12, 2 * r + 0.2, 0.2), (sx, y, 2 * r + 0.03), m["paint"], root)


def _round(root, width=0.08, prefixes=("Paint_", "Bumper", "Underbody", "Chassis", "Flare_", "Seat")):
    """Bevel the big hard edges (applied) so bodies read chunky and rounded like the pizza truck."""
    for o in list(root.children_recursive):
        if o.type != "MESH" or not o.name.startswith(prefixes):
            continue
        w = min(width, 0.3 * min(o.dimensions))
        if w < 0.015:
            continue
        mod = o.modifiers.new("b", "BEVEL")
        mod.width, mod.segments, mod.limit_method, mod.angle_limit = w, 2, "ANGLE", math.radians(35)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier="b")


def _lights(root, m, hw, y_front, y_rear, z_front, z_rear, size=(0.34, 0.06, 0.16)):
    for s, nm in ((1, "R"), (-1, "L")):
        box("Headlight_" + nm, size, (s * hw * 0.68, y_front, z_front), m["lamp"], root)
        box("Taillight_" + nm, size, (s * hw * 0.68, y_rear, z_rear), m["tail"], root)


def _slope_glass(root, m, name, yb, zb, yt, zt, width, x=0.0):
    """Tilted glass panel on a slope from (yb, zb) low to (yt, zt) high, top leaning toward -Y."""
    th = math.atan2(yb - yt, zt - zb)
    length = math.hypot(yb - yt, zt - zb)
    cy, cz = (yb + yt) / 2 + math.cos(th) * 0.03, (zb + zt) / 2 + math.sin(th) * 0.03
    box(name, (width, 0.05, length), (x, cy, cz), m["glass"], root, rotation=(th, 0, 0))


# ---------------------------------------------------------------- sedan family
def sedan(v):
    m = _mats()
    root = empty("Sedan_" + v.upper())
    hl, gh, roof_w = {
        "a": (2.0, [(-1.75, 0.95), (-1.62, 1.55), (0.45, 1.55), (1.0, 0.95)], 1.5),  # hatchback
        "b": (2.1, [(-1.4, 0.95), (-0.75, 1.4), (0.3, 1.4), (0.95, 0.95)], 1.5),     # coupe
        "c": (2.1, [(-1.0, 0.95), (-0.65, 1.5), (0.4, 1.5), (1.0, 0.95)], 1.5),      # notchback sedan
    }[v]
    box("Paint_Body", (1.62, 2 * hl, 0.6), (0, 0, 0.68), m["paint"], root)
    box("Underbody", (1.3, 2 * hl - 0.3, 0.2), (0, 0, 0.32), m["trim"], root)
    box("Bumper_Front", (1.8, 0.24, 0.28), (0, hl, 0.5), m["trim"], root)
    box("Bumper_Rear", (1.8, 0.24, 0.28), (0, -hl, 0.5), m["trim"], root)
    box("Grille", (0.8, 0.05, 0.16), (0, hl + 0.01, 0.78), m["trim"], root)
    box("Paint_Hood", (1.5, 1.0, 0.09), (0, hl - 0.7, 0.98), m["paint"], root)
    C.prism_x("Glass", gh, -0.71, 0.71, m["glass"], root)
    top = max(z for _, z in gh)
    ys = [y for y, z in gh if z == top]
    box("Paint_Roof", (roof_w, ys[1] - ys[0], 0.07), (0, (ys[0] + ys[1]) / 2, top + 0.02), m["paint"], root)
    for s, nm in ((1, "R"), (-1, "L")):
        box("Paint_Pillar_" + nm, (0.07, 0.1, top - 0.95), (s * 0.74, (ys[0] + ys[1]) / 2, (top + 0.95) / 2), m["paint"], root)
        box("Mirror_" + nm, (0.12, 0.1, 0.1), (s * 0.87, gh[-1][0] - 0.25, 1.05), m["trim"], root)
    if v == "b":
        box("Paint_Spoiler", (1.3, 0.3, 0.07), (0, -hl + 0.15, 1.25), m["paint"], root)
        for s in (-1, 1):
            box("SpoilerPost_%d" % s, (0.08, 0.1, 0.25), (s * 0.45, -hl + 0.15, 1.1), m["trim"], root)
    if v == "c":
        box("Paint_Trunk", (1.5, 1.0, 0.09), (0, -hl + 0.65, 0.98), m["paint"], root)
    if v == "a":
        box("Paint_Hatch_Lip", (1.5, 0.12, 0.08), (0, -1.78, 1.57), m["paint"], root)
    _lights(root, m, 0.85, hl + 0.01, -hl - 0.01, 0.78, 0.8)
    _four_wheels(root, m, 0.74, 1.3, -1.3, 0.44, 0.44, 0.26, 0.26)
    _round(root)
    return root


# ---------------------------------------------------------------- van family
def van(v):
    m = _mats()
    root = empty("Van_" + v.upper())
    W = 1.84
    sx = W / 2 + 0.01
    if v == "a":  # panel van
        prof = [(-2.6, 0.3), (2.6, 0.3), (2.6, 1.2), (2.0, 1.3), (1.6, 2.1), (1.5, 2.35), (-2.6, 2.35)]
        C.prism_x("Paint_Body", prof, -W / 2, W / 2, m["paint"], root)
        _slope_glass(root, m, "Windscreen", 2.0, 1.3, 1.6, 2.1, 1.64)
        for s, nm in ((1, "R"), (-1, "L")):
            box("CabWindow_" + nm, (0.06, 0.55, 0.4), (s * sx, 1.4, 1.6), m["glass"], root)
            box("DoorLine_" + nm, (0.05, 0.04, 0.85), (s * sx, 1.0, 1.55), m["trim"], root)
        box("RoofRack_A", (1.74, 0.08, 0.08), (0, 0.4, 2.41), m["trim"], root)
        box("RoofRack_B", (1.74, 0.08, 0.08), (0, -1.4, 2.41), m["trim"], root)
        box("RearDoorLine", (0.04, 0.04, 1.6), (0, -2.61, 1.3), m["trim"], root)
    elif v == "b":  # minibus
        prof = [(-2.6, 0.3), (2.6, 0.3), (2.6, 1.1), (2.0, 1.2), (1.6, 2.35), (-2.5, 2.35), (-2.6, 2.2)]
        C.prism_x("Paint_Body", prof, -W / 2, W / 2, m["paint"], root)
        _slope_glass(root, m, "Windscreen", 2.0, 1.2, 1.6, 2.35, 1.64)
        for s, nm in ((1, "R"), (-1, "L")):
            for i in range(4):
                box("Window_%s_%d" % (nm, i), (0.06, 0.8, 0.5), (s * sx, 1.1 - i * 0.95, 1.7), m["glass"], root)
        box("Paint_RoofVent", (0.8, 0.8, 0.1), (0, -0.8, 2.4), m["paint"], root)
        box("RearWindow", (1.45, 0.05, 0.5), (0, -2.58, 1.7), m["glass"], root)
    else:  # delivery truck: cab + tall cargo box
        cab = [(0.9, 0.3), (2.6, 0.3), (2.6, 1.15), (2.1, 1.25), (1.7, 1.95), (0.9, 1.95)]
        C.prism_x("Paint_Cab", cab, -W / 2, W / 2, m["paint"], root)
        box("Paint_Cargo", (W, 3.5, 1.65), (0, -0.85, 1.375), m["paint"], root)
        box("Chassis", (1.4, 5.0, 0.25), (0, 0.0, 0.42), m["trim"], root)
        _slope_glass(root, m, "Windscreen", 2.1, 1.25, 1.7, 1.95, 1.64)
        for s, nm in ((1, "R"), (-1, "L")):
            box("CabWindow_" + nm, (0.06, 0.5, 0.4), (s * sx, 1.3, 1.55), m["glass"], root)
            box("CargoLine_" + nm, (0.05, 3.3, 0.05), (s * sx, -0.85, 1.0), m["trim"], root)
        box("CargoDoorLine", (0.04, 0.04, 1.5), (0, -2.61, 1.4), m["trim"], root)
    box("Bumper_Front", (1.9, 0.26, 0.32), (0, 2.62, 0.55), m["trim"], root)
    box("Bumper_Rear", (1.9, 0.26, 0.32), (0, -2.62, 0.55), m["trim"], root)
    box("Grille", (0.9, 0.05, 0.3), (0, 2.62, 0.82), m["trim"], root)
    _lights(root, m, 0.95, 2.62, -2.62, 0.9, 0.95, (0.36, 0.06, 0.2))
    _four_wheels(root, m, 0.82, 1.7, -1.7, 0.5, 0.5, 0.3, 0.3)
    _round(root, 0.12)
    return root


# ---------------------------------------------------------------- tractor family
def tractor(v):
    m = _mats(v)
    root = empty("Tractor_" + v.upper())
    box("Chassis", (0.72, 3.0, 0.3), (0, 0.4, 0.8), m["accent"], root)
    box("FrontAxle", (1.5, 0.15, 0.15), (0, 1.2, 0.56), m["accent"], root)
    box("RearAxle", (1.76, 0.2, 0.2), (0, -1.1, 1.1), m["accent"], root)
    box("Paint_Hood", (0.85, 1.6, 0.95), (0, 0.95, 1.05), m["paint"], root)
    box("Grille", (0.62, 0.05, 0.5), (0, 1.76, 1.05), m["accent"], root)
    for s, nm in ((1, "R"), (-1, "L")):
        box("Headlight_" + nm, (0.2, 0.06, 0.16), (s * 0.25, 1.77, 1.3), m["lamp"], root)
        box("Taillight_" + nm, (0.2, 0.06, 0.14), (s * 0.44, -1.5, 1.2), m["tail"], root)
        box("Paint_Fender_" + nm, (0.5, 1.9, 0.12), (s * 0.87, -1.1, 2.4), m["paint"], root)
        box("FenderStay_" + nm, (0.08, 0.1, 1.1), (s * 0.69, -1.1, 1.85), m["accent"], root)
    if v == "b":  # modern: enclosed cab
        box("Paint_Cab", (1.25, 1.4, 1.3), (0, -0.5, 1.7), m["paint"], root)
        box("CabGlass", (1.31, 1.46, 0.9), (0, -0.5, 1.85), m["glass"], root)
        box("Paint_CabRoof", (1.5, 1.7, 0.1), (0, -0.5, 2.4), m["paint"], root)
        for sx in (-1, 1):
            for sy in (-1, 1):
                box("Paint_Pillar_%d_%d" % (sx, sy), (0.1, 0.1, 1.3), (sx * 0.64, -0.5 + sy * 0.72, 1.7), m["paint"], root)
        for i in range(3):
            box("LightBar_%d" % i, (0.25, 0.1, 0.1), (-0.35 + i * 0.35, 0.3, 2.5), m["lamp"], root)
        cylinder("Exhaust", 0.06, 1.1, (0.5, 0.75, 1.95), m["accent"], root, verts=8)
    else:  # open seat
        box("Paint_Platform", (1.3, 1.4, 0.12), (0, -0.5, 1.1), m["paint"], root)
        box("Seat", (0.6, 0.5, 0.15), (0, -0.6, 1.5), m["accent"], root)
        box("SeatBack", (0.6, 0.12, 0.45), (0, -0.88, 1.78), m["accent"], root)
        box("SeatPost", (0.15, 0.15, 0.35), (0, -0.6, 1.3), m["accent"], root)
        cylinder("SteeringColumn", 0.04, 0.6, (0, 0.0, 1.55), m["accent"], root, rotation=(math.radians(-30), 0, 0), verts=6)
        cylinder("SteeringWheel", 0.25, 0.05, (0, 0.12, 1.85), m["accent"], root, rotation=(math.radians(-30), 0, 0), verts=10)
        cylinder("Exhaust", 0.06, 1.0, (0.3, 1.4, 1.9), m["accent"], root, verts=8)
        cylinder("ExhaustCap", 0.09, 0.05, (0.3, 1.4, 2.42), m["accent"], root, verts=8)
    if v == "c":  # front loader
        for s, nm in ((1, "R"), (-1, "L")):
            box("Paint_Arm_" + nm, (0.1, 2.57, 0.12), (s * 0.52, 0.95, 1.2), m["paint"], root,
                rotation=(-math.atan2(0.6, 2.5), 0, 0))
            box("Paint_Mast_" + nm, (0.1, 0.15, 0.9), (s * 0.52, -0.35, 1.25), m["paint"], root)
        C.prism_x("Paint_Bucket", [(2.0, 0.1), (2.65, 0.1), (2.6, 0.4), (2.05, 0.8)], -0.66, 0.66, m["paint"], root)
        for i in range(5):
            box("BucketTooth_%d" % i, (0.1, 0.12, 0.07), (-0.54 + i * 0.27, 2.68, 0.12), m["accent"], root)
    _four_wheels(root, m, 0.84, 1.2, -1.1, 0.56, 1.1, 0.34, 0.5, x_rear=0.87, flares=False)
    _round(root, 0.1)
    return root
