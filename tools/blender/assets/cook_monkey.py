"""The cook: a stylized low-poly monkey pizza cook (story 013). ~1.27 m with the hat (built at 1/0.8 scale, then scaled by FINAL_SCALE), front/nose = +Y, origin on the ground between the feet.

Parts are ONE mesh each, direct children of the root, origin ON the joint (no nested pivot empties):
  Body (origin on the ground, striped shirt, neckerchief, pizza logo)   Head (neck, with face, eyes, brows)   Hat (base of the hat)
  Ear_L / Ear_R (side of the head)   Arm_L / Arm_R (shoulder, hanging down)   Leg_L / Leg_R (hip, hanging down)
  Tail_1 (rear of the body) -> Tail_2 (end of Tail_1) -> Tail_3 (end of Tail_2), each origin at its own joint
  HandAnchor_R (1 cm marker mesh at the right hand, for held items)
Materials: Cook_Fur, Cook_Face, Cook_Red, Cook_White, Cook_Hat, Cook_Cheese, Cook_Dark.
"""
import math
import os
import sys
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _customer  # noqa: E402  (also puts tools/blender on the path for lib)
from lib import box, cone, cylinder, empty, material, _finish  # noqa: E402
from _customer import _merge, _squash  # noqa: E402

FINAL_SCALE = 0.80  # whole character is shrunk at the end (locations and meshes)
HIP_Z = 0.30
SHOULDER_Z = 0.70
SHOULDER_X = 0.31
NECK_Z = 0.80
HEAD_Z = 0.99
EAR_X = 0.22
HEAD_TILT = 16  # degrees, face tipped up toward the top-down camera (rotation about the neck joint)


def sphere(name, radius, location, mat=None, parent=None):
    """Chunky low-segment sphere (10 x 7), flat shaded in the FBX, to match the van/building style."""
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, segments=10, ring_count=7, location=location)
    return _finish(bpy.context.active_object, name, mat, parent)


def rot_x(objs, pivot, deg):
    """Rotates objects about the X axis through pivot (world), before they are merged."""
    from mathutils import Matrix
    m = Matrix.Translation(pivot) @ Matrix.Rotation(math.radians(deg), 4, "X") @ Matrix.Translation(-Vector(pivot))
    for o in objs:
        o.matrix_world = m @ o.matrix_world


def limb(name, p0, p1, r0, r1, mat, verts=10):
    """Tapered tube from p0 (radius r0) to p1 (radius r1)."""
    a, b = Vector(p0), Vector(p1)
    d = b - a
    o = cone(name, r0, r1, d.length, tuple((a + b) / 2), mat, verts=verts)
    o.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return o


def tilt(o, rot):
    """Rotates o about its own geometry centre (box() bakes its location, so the origin is moved to the centre first)."""
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
    o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    return o


def build():
    fur = material("Cook_Fur", (0.30, 0.15, 0.07), 0.9)
    face = material("Cook_Face", (0.78, 0.55, 0.34), 0.85)
    red = material("Cook_Red", (0.65, 0.07, 0.045), 0.8)  # deep brick/wine: not the truck red
    white = material("Cook_White", (0.88, 0.77, 0.52), 0.8)  # warm cream-yellow
    hatm = material("Cook_Hat", (0.98, 0.95, 0.85), 0.8)  # explicit warm off-white
    trim = material("Cook_Trim", (0.10, 0.05, 0.025), 0.7)  # dark brown trim
    cheese = material("Cook_Cheese", (0.95, 0.68, 0.08), 0.7)
    dark = material("Cook_Dark", (0.025, 0.018, 0.015), 0.5)
    root = empty("Cook_Monkey")

    # ---- Body: pear-shaped belly of red/white bands, neckerchief, pizza logo
    prof = [(0.26, 0.22), (0.38, 0.30), (0.48, 0.335), (0.58, 0.32), (0.68, 0.26), (0.78, 0.16)]
    parts = []
    for i in range(len(prof) - 1):
        (z0, r0), (z1, r1) = prof[i], prof[i + 1]
        c = cone("Band%d" % i, r0, r1, z1 - z0, (0, 0, (z0 + z1) / 2), red if i % 2 == 0 else white, verts=12)
        parts.append(_squash(c, (1.0, 0.92, 1.0)))
    parts.append(_squash(cylinder("Belt", 0.318, 0.03, (0, 0, 0.40), trim, verts=12), (1.0, 0.92, 1.0)))
    parts.append(sphere("Seat", 0.22, (0, -0.04, 0.30), white))
    _squash(parts[-1], (1.1, 1.0, 0.7))
    parts.append(cylinder("NeckBase", 0.10, 0.12, (0, 0, 0.80), fur, verts=10))
    scarf = cone("Scarf", 0.19, 0.15, 0.09, (0, 0, 0.80), white, verts=12)
    parts.append(scarf)
    knot = box("Knot", (0.11, 0.05, 0.11), (0, 0.15, 0.74), white)
    parts.append(tilt(knot, (0, math.radians(45), 0)))
    # pizza logo on the chest: cheese disc (axis along Y), pepperoni dots
    parts.append(cylinder("LogoCrust", 0.125, 0.03, (0, 0.30, 0.54), white, rotation=(math.pi / 2, 0, 0), verts=12))
    parts.append(cylinder("LogoCheese", 0.10, 0.04, (0, 0.30, 0.54), cheese, rotation=(math.pi / 2, 0, 0), verts=12))
    for k, (dx, dz) in enumerate(((-0.035, 0.03), (0.04, 0.015), (0.0, -0.045))):
        parts.append(cylinder("Pep%d" % k, 0.022, 0.05, (dx, 0.31, 0.54 + dz), red, rotation=(math.pi / 2, 0, 0), verts=8))
    # back badge: small pizza patch on the shirt back
    parts.append(cylinder("BackCrust", 0.11, 0.03, (0, -0.295, 0.55), white, rotation=(math.pi / 2, 0, 0), verts=12))
    parts.append(cylinder("BackCheese", 0.085, 0.04, (0, -0.295, 0.55), cheese, rotation=(math.pi / 2, 0, 0), verts=12))
    for k, (dx, dz) in enumerate(((-0.03, 0.025), (0.035, 0.01), (0.0, -0.04))):
        parts.append(cylinder("BPep%d" % k, 0.02, 0.05, (dx, -0.305, 0.55 + dz), red, rotation=(math.pi / 2, 0, 0), verts=8))
    _merge("Body", parts, (0, 0, 0), root)

    # ---- Head: skull, face patch, big eyes, brows, nose, grin
    h = HEAD_Z
    head = [_squash(sphere("Skull", 0.235, (0, 0, h), fur), (1.12, 1.0, 0.95))]
    head.append(_squash(sphere("PatchL", 0.115, (-0.08, 0.17, h + 0.03), face), (1.0, 0.55, 1.0)))
    head.append(_squash(sphere("PatchR", 0.115, (0.08, 0.17, h + 0.03), face), (1.0, 0.55, 1.0)))
    head.append(_squash(sphere("Muzzle", 0.11, (0, 0.195, h - 0.07), face), (1.3, 0.95, 0.85)))
    for sx in (-1, 1):
        head.append(sphere("EyeW", 0.086, (sx * 0.088, 0.185, h + 0.055), white))
        head.append(sphere("Pupil", 0.055, (sx * 0.075, 0.255, h + 0.045), dark))
        head.append(tilt(box("Brow", (0.13, 0.04, 0.04), (sx * 0.09, 0.21, h + 0.165), fur),
                         (0, sx * math.radians(20), 0)))
        head.append(sphere("Nostril", 0.016, (sx * 0.03, 0.293, h - 0.04), dark))
    # grin: a smile arc of small dark boxes, tongue below the middle
    for k in range(-3, 4):
        x = k * 0.026
        z = h - 0.115 + 0.022 * (k / 3.0) ** 2 * 1.0
        slope = 2 * 0.022 * (k / 3.0) / (3 * 0.026)
        head.append(tilt(box("Grin", (0.034, 0.02, 0.03), (x, 0.29, z), dark), (0, -math.atan(slope), 0)))
    head.append(box("Tongue", (0.05, 0.02, 0.03), (0.02, 0.292, h - 0.14), red))
    rot_x(head, (0, 0, NECK_Z), HEAD_TILT)
    _merge("Head", head, (0, 0, NECK_Z), root)

    # ---- Hat: red band with a pizza-slice badge, tall white tube, floppy puff leaning back-left
    z0 = 1.12
    hat = [cylinder("Band", 0.25, 0.09, (0, 0, z0 + 0.045), red, verts=14),
           cylinder("BandLow", 0.256, 0.018, (0, 0, z0 + 0.009), trim, verts=14),
           cylinder("BandHigh", 0.256, 0.018, (0, 0, z0 + 0.091), trim, verts=14)]
    hat.append(cone("Tube", 0.24, 0.27, 0.13, (0, 0, z0 + 0.155), hatm, verts=14))
    hat.append(_squash(sphere("Puff", 0.25, (0.02, -0.03, z0 + 0.29), hatm), (1.0, 1.0, 0.8)))
    hat.append(cylinder("TopDisc", 0.11, 0.03, (0.02, -0.03, z0 + 0.485), red, verts=12))
    hat.append(sphere("Flop", 0.115, (0.18, -0.12, z0 + 0.27), hatm))
    # badge: cheese triangle (tip down) with a crust edge and a pepperoni, on the band front
    tri = cylinder("Slice", 0.075, 0.02, (0, 0.257, z0 + 0.05), cheese, rotation=(math.pi / 2, 0, 0), verts=3)
    hat.append(tilt(tri, (0, math.pi / 2, 0)))
    hat.append(box("Crust", (0.13, 0.026, 0.025), (0, 0.262, z0 + 0.085), white))
    hat.append(sphere("PepBadge", 0.02, (0, 0.268, z0 + 0.05), red))
    rot_x(hat, (0, 0, NECK_Z), HEAD_TILT)  # sits on the tilted head
    _merge("Hat", hat, (0, 0, z0), root)

    # ---- Ears: big round discs with a tan inner
    for side, sx in (("L", -1), ("R", 1)):
        e = [_squash(sphere("Ear", 0.17, (sx * 0.33, -0.01, 1.02), fur), (0.4, 1.0, 1.0)),
             _squash(sphere("EarIn", 0.145, (sx * 0.368, 0.01, 1.02), face), (0.35, 1.0, 1.0))]
        rot_x(e, (0, 0, NECK_Z), HEAD_TILT)
        _merge("Ear_" + side, e, (sx * EAR_X, 0, 1.02), root)

    # ---- Arms: long, striped sleeve, white cuff, huge fur hands (origin at the shoulder)
    for side, sx in (("L", -1), ("R", 1)):
        s = (sx * SHOULDER_X, 0, SHOULDER_Z)
        el = (sx * 0.37, 0.03, 0.53)
        wr = (sx * 0.39, 0.06, 0.42)
        arm = [sphere("Shoulder", 0.105, s, red),
               limb("Upper", s, el, 0.10, 0.085, red),
               limb("Fore", el, wr, 0.075, 0.07, fur),
               cylinder("Cuff", 0.088, 0.06, (sx * 0.388, 0.058, 0.44), trim, verts=10),
               _squash(sphere("Hand", 0.104, (sx * 0.395, 0.085, 0.335), fur), (1.0, 1.0, 0.95)),
               _squash(sphere("Palm", 0.07, (sx * 0.385, 0.135, 0.33), face), (1.0, 0.7, 0.8))]
        tilt(arm[3], (0, sx * math.radians(-6), 0))
        _merge("Arm_" + side, arm, s, root)

    # ---- Legs: white shorts, short fur shin, oversized feet (origin at the hip)
    for side, sx in (("L", -1), ("R", 1)):
        x = sx * 0.15
        leg = [cylinder("Shorts", 0.12, 0.17, (x, 0, HIP_Z - 0.06), white, verts=10),
               cylinder("ShortsHem", 0.125, 0.04, (x, 0, HIP_Z - 0.13), trim, verts=10),
               cylinder("Shin", 0.08, 0.14, (x, 0, 0.14), fur, verts=10),
               _squash(sphere("Foot", 0.15, (x + sx * 0.02, 0.07, 0.07), face), (0.9, 1.45, 0.5)),
               _squash(sphere("Toes", 0.1, (x + sx * 0.02, 0.2, 0.06), face), (1.1, 0.7, 0.55))]
        _merge("Leg_" + side, leg, (x, 0, HIP_Z), root)

    # ---- Tail: three segments curling up and forward; each origin at its own joint
    j0 = Vector((0, -0.27, 0.34))
    j1 = j0 + Vector((0, -0.20, 0.10))
    j2 = j1 + Vector((0, -0.10, 0.20))
    j3 = j2 + Vector((0, 0.06, 0.20))
    tip = j3 + Vector((0.14, 0.13, 0.05))  # curls sideways so it reads from above
    segs = [("Tail_1", j0, j1, 0.088, 0.08, fur), ("Tail_2", j1, j2, 0.08, 0.072, fur), ("Tail_3", j2, j3, 0.072, 0.064, fur)]
    for name, a, b, r0, r1, m in segs:
        t = [limb("Seg", a, b, r0, r1, m), sphere("Knuckle", r1 * 1.05, tuple(b), m)]
        if name == "Tail_3":
            t.append(limb("Curl", j3, tip, 0.064, 0.058, fur))
            t.append(sphere("TipBall", 0.095, tuple(tip), white))
        _merge(name, t, tuple(a), root)

    # ---- Hand anchor: 1 cm marker mesh at the right hand (empties are unreliable through the exporter)
    anchor = box("HandAnchor_R", (0.01, 0.01, 0.01), (0.395, 0.155, 0.33), dark)
    bpy.context.view_layer.objects.active = anchor
    bpy.ops.object.select_all(action="DESELECT")
    anchor.select_set(True)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")  # origin ON the hand point
    anchor.parent = root

    # ---- shrink the whole character: positions and meshes together, so every origin stays on its joint
    for o in list(root.children):
        o.location = o.location * FINAL_SCALE
        o.scale = (FINAL_SCALE,) * 3
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return root
