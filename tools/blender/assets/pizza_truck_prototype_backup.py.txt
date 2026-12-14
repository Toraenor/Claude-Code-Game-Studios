"""Stylised pizza delivery truck. ~2.6 m wide, 6.4 m long, nose along +Y, origin on the ground under the centre.

Parts (children of PizzaTruck): Chassis, Cab parts, Hood, Bumpers, lights, KitchenBox_* shell (open serving hatch
on the +X side, windowed rear and -X side so the cook can be seen), Awning, RoofSign_* pizza slice, and four wheels
Wheel_FL/FR/RL/RR. Each Wheel_* is an EMPTY whose origin is the wheel centre (axle); Tyre and Hub are its children,
so Unity can rotate it around X (spin) and Y (steer) without any offset.
"""
import math
import bpy
import bmesh
from lib import box, cylinder, empty, material

WHEEL_R = 0.55
WHEEL_X = 1.17
WHEEL_Y_FRONT = 2.0
WHEEL_Y_REAR = -1.9


def _prism(name, pts_xz, depth, y_center, mat, parent):
    """Extrude a polygon given in the XZ plane along Y (centred on y_center)."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [bm.verts.new((x, y_center - depth / 2, z)) for x, z in pts_xz]
    bm.faces.new(verts)
    res = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    moved = [v for v in res["geom"] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, depth, 0), verts=moved)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(mat)
    o.parent = parent
    return o


def _wall_x(prefix, x, y0, y1, z0, z1, hole, thick, mat, parent):
    """Side wall (at x) built from 4 pieces around a rectangular hole (hy0, hy1, hz0, hz1)."""
    hy0, hy1, hz0, hz1 = hole
    box(prefix + "_Lower", (thick, y1 - y0, hz0 - z0), (x, (y0 + y1) / 2, (z0 + hz0) / 2), mat, parent)
    box(prefix + "_Upper", (thick, y1 - y0, z1 - hz1), (x, (y0 + y1) / 2, (hz1 + z1) / 2), mat, parent)
    box(prefix + "_Front", (thick, y1 - hy1, hz1 - hz0), (x, (hy1 + y1) / 2, (hz0 + hz1) / 2), mat, parent)
    box(prefix + "_Rear", (thick, hy0 - y0, hz1 - hz0), (x, (y0 + hy0) / 2, (hz0 + hz1) / 2), mat, parent)


def _wheel(name, x, y, root, tyre, hub):
    w = empty(name, (x, y, WHEEL_R))
    w.parent = root
    rot = (0, math.pi / 2, 0)
    t = cylinder(name + "_Tyre", WHEEL_R, 0.46, (x, y, WHEEL_R), tyre, None, rot, verts=14)
    h = cylinder(name + "_Hub", 0.3, 0.5, (x, y, WHEEL_R), hub, None, rot, verts=8)
    side = 1 if x > 0 else -1
    n = cylinder(name + "_Cap", 0.1, 0.56, (x, y, WHEEL_R), tyre, None, rot, verts=6)
    for o in (t, h, n):
        o.parent = w
        o.matrix_parent_inverse = w.matrix_world.inverted()
    return w


def build():
    red = material("TruckRed", (0.62, 0.04, 0.03), 0.6)
    cream = material("TruckCream", (0.85, 0.74, 0.5), 0.7)
    inner = material("TruckInterior", (0.28, 0.2, 0.14), 0.9)
    dark = material("TruckDark", (0.04, 0.045, 0.05), 0.6)
    glass = material("TruckGlass", (0.18, 0.4, 0.55), 0.2)
    lamp = material("TruckHeadlight", (1.0, 0.85, 0.4), 0.3, emission=(1.0, 0.8, 0.35))
    tail = material("TruckTaillight", (0.9, 0.03, 0.02), 0.3, emission=(1.0, 0.05, 0.02))
    tyre = material("TruckTyre", (0.02, 0.02, 0.025), 0.9)
    hub = material("TruckHub", (0.5, 0.52, 0.55), 0.4)
    crust = material("PizzaCrust", (0.65, 0.33, 0.07), 0.8)
    cheese = material("PizzaCheese", (0.95, 0.65, 0.1), 0.6)
    pepp = material("PizzaPepperoni", (0.55, 0.05, 0.03), 0.7)

    root = empty("PizzaTruck")

    # ---- chassis / underbody
    box("Chassis", (2.3, 6.1, 0.35), (0, 0.0, 0.78), dark, root)
    box("Skirt_Cab", (2.5, 2.7, 0.3), (0, 1.75, 0.95), red, root)

    # ---- cab (y 0.55 .. 1.95), hood (1.95 .. 3.0)
    box("Cab", (2.5, 1.3, 1.8), (0, 1.2, 1.85), red, root)
    box("CabRoof", (2.56, 1.56, 0.1), (0, 1.3, 2.78), red, root)
    box("Hood", (2.5, 1.2, 0.85), (0, 2.4, 1.38), red, root)
    box("HoodTop", (2.4, 1.1, 0.12), (0, 2.45, 1.86), red, root, rotation=(math.radians(-6), 0, 0))
    box("Grille", (1.5, 0.08, 0.5), (0, 3.02, 1.2), dark, root)
    for i in range(3):
        box("GrilleBar_%d" % i, (1.4, 0.04, 0.06), (0, 3.07, 1.05 + i * 0.17), hub, root)
    box("FrontFlare_L", (0.3, 1.5, 0.12), (-1.33, WHEEL_Y_FRONT, 1.2), red, root)
    box("FrontFlare_R", (0.3, 1.5, 0.12), (1.33, WHEEL_Y_FRONT, 1.2), red, root)
    box("RearFlare_L", (0.3, 1.5, 0.12), (-1.33, WHEEL_Y_REAR, 1.2), cream, root)
    box("RearFlare_R", (0.3, 1.5, 0.12), (1.33, WHEEL_Y_REAR, 1.2), cream, root)

    # windshield (sloped), side windows
    box("WindshieldFrame", (2.4, 0.1, 1.05), (0, 1.93, 2.3), dark, root, rotation=(math.radians(12.5), 0, 0))
    box("Windshield", (2.2, 0.04, 0.9), (0, 1.99, 2.31), glass, root, rotation=(math.radians(12.5), 0, 0))
    for s, nm in ((1, "R"), (-1, "L")):
        box("CabWindow_" + nm, (0.06, 1.0, 0.8), (s * 1.26, 1.45, 2.3), glass, root)
        box("CabDoorLine_" + nm, (0.05, 0.05, 1.5), (s * 1.26, 0.95, 1.9), dark, root)
        box("DoorHandle_" + nm, (0.08, 0.2, 0.06), (s * 1.27, 1.1, 1.8), dark, root)
        box("Mirror_" + nm, (0.3, 0.1, 0.35), (s * 1.5, 1.95, 2.3), dark, root)
        box("MirrorArm_" + nm, (0.3, 0.05, 0.05), (s * 1.38, 1.95, 2.2), dark, root)

    # ---- lights & bumpers
    box("FrontBumper", (2.6, 0.32, 0.32), (0, 3.04, 0.78), dark, root)
    box("RearBumper", (2.6, 0.3, 0.3), (0, -3.05, 0.78), dark, root)
    for s, nm in ((1, "R"), (-1, "L")):
        cylinder("Headlight_" + nm, 0.24, 0.12, (s * 0.88, 3.02, 1.45), lamp, root, rotation=(math.pi / 2, 0, 0), verts=10)
        box("Taillight_" + nm, (0.3, 0.1, 0.4), (s * 1.0, -3.2, 1.35), tail, root)
        box("Indicator_" + nm, (0.2, 0.1, 0.14), (s * 1.12, 3.0, 1.05), lamp, root)
    box("NumberPlate", (0.6, 0.04, 0.22), (0, -3.22, 0.95), cream, root)

    # ---- kitchen box shell: x +-1.25, y -3.1 .. 0.5, z 0.95 .. 3.3 (2.35 m high inside)
    ky0, ky1, kz0, kz1, th = -3.1, 0.5, 0.95, 3.3, 0.1
    box("KitchenBox_Floor", (2.5, ky1 - ky0, 0.1), (0, (ky0 + ky1) / 2, kz0 + 0.05), inner, root)
    box("KitchenBox_Roof", (2.5, ky1 - ky0, th), (0, (ky0 + ky1) / 2, kz1 - th / 2), cream, root)
    box("KitchenBox_RoofTrim", (2.7, ky1 - ky0 + 0.2, 0.1), (0, (ky0 + ky1) / 2, kz1 + 0.05), cream, root)
    for s_, nm in ((1, "R"), (-1, "L")):
        box("KitchenBox_RoofEdge_" + nm, (0.1, ky1 - ky0 + 0.2, 0.14), (s_ * 1.3, (ky0 + ky1) / 2, kz1 + 0.04), red, root)
    box("KitchenBox_RoofEdge_Rear", (2.7, 0.1, 0.14), (0, ky0 - 0.1, kz1 + 0.04), red, root)
    box("KitchenBox_FrontWall", (2.5, th, kz1 - kz0), (0, ky1 - th / 2, (kz0 + kz1) / 2), inner, root)
    # +X side: big serving hatch (open)
    _wall_x("KitchenBox_WallR", 1.2, ky0, ky1, kz0, kz1, (-2.7, -0.4, 1.9, 2.9), th, cream, root)
    # -X side: smaller window with glass
    _wall_x("KitchenBox_WallL", -1.2, ky0, ky1, kz0, kz1, (-2.4, -0.7, 1.9, 2.8), th, cream, root)
    box("KitchenBox_GlassL", (0.04, 1.7, 0.9), (-1.2, -1.55, 2.35), glass, root)
    # rear wall with open window
    rx0, rx1, rz0, rz1 = -0.85, 0.85, 1.7, 2.8
    ry = ky0 + th / 2
    box("KitchenBox_RearLower", (2.5, th, rz0 - kz0), (0, ry, (kz0 + rz0) / 2), cream, root)
    box("KitchenBox_RearUpper", (2.5, th, kz1 - rz1), (0, ry, (rz1 + kz1) / 2), cream, root)
    box("KitchenBox_RearPillarL", (rx0 + 1.25, th, rz1 - rz0), ((-1.25 + rx0) / 2, ry, (rz0 + rz1) / 2), cream, root)
    box("KitchenBox_RearPillarR", (1.25 - rx1, th, rz1 - rz0), ((1.25 + rx1) / 2, ry, (rz0 + rz1) / 2), cream, root)
    # red livery band + inside counter
    box("KitchenBox_BandR", (0.04, 3.5, 0.28), (1.27, -1.3, 1.3), red, root)
    box("KitchenBox_BandL", (0.04, 3.5, 0.28), (-1.27, -1.3, 1.3), red, root)
    box("KitchenBox_BandRear", (2.5, 0.04, 0.28), (0, ky0 - 0.03, 1.3), red, root)

    # ---- awning over the hatch (+X): striped, sloping outward/down
    ang = math.radians(22)
    n = 6
    seg = 2.6 / n
    for i in range(n):
        yc = -0.2 - seg * (i + 0.5) + 0.1
        yc = -0.2 - seg * (i + 0.5)
        box("Awning_Stripe_%d" % i, (0.95, seg, 0.06), (1.7, yc - 0.0, 3.05), red if i % 2 == 0 else cream, root, rotation=(0, ang, 0))
    box("Awning_Valance", (0.05, 2.6, 0.18), (2.14, -1.5, 2.85), red, root)
    box("Awning_Post_F", (0.06, 0.06, 0.95), (2.1, -0.3, 2.35), dark, root)
    box("Awning_Post_R", (0.06, 0.06, 0.95), (2.1, -2.7, 2.35), dark, root)
    box("HatchCounter", (0.5, 2.0, 0.07), (1.5, -1.55, 1.9), hub, root)

    # ---- roof pizza slice (reads from behind and in front). Tip down, crust up.
    cy = -1.3
    box("RoofSign_Stand", (0.2, 0.2, 0.5), (0, cy, 3.6), dark, root)
    _prism("RoofSign_Cheese", [(0, 3.75), (-0.85, 5.0), (0.85, 5.0)], 0.3, cy, cheese, root)
    box("RoofSign_Crust", (1.9, 0.36, 0.25), (0, cy, 5.05), crust, root)
    for i, (px, pz) in enumerate([(-0.4, 4.7), (0.35, 4.55), (0.0, 4.15)]):
        for side in (1, -1):
            cylinder("RoofSign_Pepperoni_%d_%d" % (i, side), 0.15, 0.06, (px, cy + side * 0.16, pz), pepp, root, rotation=(math.pi / 2, 0, 0), verts=8)

    # ---- wheels (empties at the axle centre)
    _wheel("Wheel_FL", -WHEEL_X, WHEEL_Y_FRONT, root, tyre, hub)
    _wheel("Wheel_FR", WHEEL_X, WHEEL_Y_FRONT, root, tyre, hub)
    _wheel("Wheel_RL", -WHEEL_X, WHEEL_Y_REAR, root, tyre, hub)
    _wheel("Wheel_RR", WHEEL_X, WHEEL_Y_REAR, root, tyre, hub)
    return root
