"""Storybook pizza delivery truck (art bible: round, convex, chunky, fat wheels, one oversized pizza-slice roof sign).

~2.6 m wide, 6.4 m long, nose along +Y, origin on the ground under the centre. Same skeleton as the prototype so the
game code is untouched: Wheel_FL/FR/RL/RR are EMPTIES at the axle with their parts as children (origin on the axle);
KitchenBox_* is the kitchen shell (floor top 1.05 m, inside 2.3 m wide, serving hatch on +X); Awning_*, HatchCounter and
RoofSign_* are the parts the cook camera cuts away.
Everything is bevelled so the toon shader's ink outline wraps soft, convex forms (smooth-shaded, sharp edges by angle).
"""
import math
import bpy
import bmesh
from lib import box, cylinder, empty, material, sphere

SMOOTH = "EDGE"
WHEEL_R = 0.55
WHEEL_X = 1.17
WHEEL_Y_FRONT = 2.0
WHEEL_Y_REAR = -1.9


def lin(hexstr):
    """Bible hex (sRGB) -> linear rgb for Blender materials (Unity gets its colours from the bible palette)."""
    h = hexstr.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92 for v in c)


def _bevel(o, width, segments):
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=width, offset_type="OFFSET", segments=segments, profile=0.5, affect="EDGES")
    bm.to_mesh(me)
    bm.free()


def rbox(name, size, loc, mat, parent, bevel=0.08, seg=2, rotation=(0, 0, 0)):
    """Box with rounded edges; the bevel never exceeds 45% of the thinnest side."""
    o = box(name, size, loc, mat, parent, rotation, soft=False)
    _bevel(o, min(bevel, min(size) * 0.45), 1 if min(size) < 0.2 else seg)
    return o


def rcyl(name, radius, depth, loc, mat, parent, rotation=(0, 0, 0), verts=20, bevel=0.03, seg=2):
    o = cylinder(name, radius, depth, loc, mat, parent, rotation, verts, soft=False)
    _bevel(o, min(bevel, radius * 0.45, depth * 0.45), seg)
    return o


def _prism(name, pts_xz, depth, y_center, mat, parent, bevel=0.07):
    """Extrude a polygon given in the XZ plane along Y (centred on y_center), then round its edges."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [bm.verts.new((x, y_center - depth / 2, z)) for x, z in pts_xz]
    bm.faces.new(verts)
    res = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    moved = [v for v in res["geom"] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(0, depth, 0), verts=moved)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, offset_type="OFFSET", segments=3, profile=0.5, affect="EDGES")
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
    rbox(prefix + "_Lower", (thick, y1 - y0, hz0 - z0), (x, (y0 + y1) / 2, (z0 + hz0) / 2), mat, parent, 0.03, 1)
    rbox(prefix + "_Upper", (thick, y1 - y0, z1 - hz1), (x, (y0 + y1) / 2, (hz1 + z1) / 2), mat, parent, 0.03, 1)
    rbox(prefix + "_Front", (thick, y1 - hy1, hz1 - hz0), (x, (hy1 + y1) / 2, (hz0 + hz1) / 2), mat, parent, 0.03, 1)
    rbox(prefix + "_Rear", (thick, hy0 - y0, hz1 - hz0), (x, (y0 + hy0) / 2, (hz0 + hz1) / 2), mat, parent, 0.03, 1)


def _wheel(name, x, y, root, tyre, hub, cap, rim):
    """Fat tyre, cream hub with a red cap. Every part's origin is the axle, so Unity spins and steers the empty."""
    w = empty(name, (x, y, WHEEL_R))
    w.parent = root
    rot = (0, math.pi / 2, 0)
    side = 1 if x > 0 else -1
    parts = [
        rcyl(name + "_Tyre", WHEEL_R, 0.62, (x, y, WHEEL_R), tyre, None, rot, 20, 0.16, 2),
        rcyl(name + "_Hub", 0.34, 0.66, (x, y, WHEEL_R), hub, None, rot, 16, 0.06, 1),
        rcyl(name + "_Rim", 0.38, 0.6, (x, y, WHEEL_R), rim, None, rot, 16, 0.05, 1),
        rcyl(name + "_Cap", 0.13, 0.72, (x, y, WHEEL_R), cap, None, rot, 10, 0.04, 1),
    ]
    for o in parts:
        o.parent = w
        o.matrix_parent_inverse = w.matrix_world.inverted()
    return w


def build():
    red = material("TruckRed", lin("#D8402E"), 0.6)
    cream = material("TruckCream", lin("#F6E8C8"), 0.7)
    inner = material("TruckInterior", lin("#B8895A"), 0.9)
    dark = material("TruckDark", lin("#1E1A2B"), 0.6)
    glass = material("TruckGlass", lin("#8FC4E8"), 0.2)
    lamp = material("TruckHeadlight", lin("#FFE9A8"), 0.3, emission=lin("#FFD23F"))
    tail = material("TruckTaillight", lin("#FF5A3C"), 0.3, emission=lin("#FF3A20"))
    tyre = material("TruckTyre", lin("#2A2438"), 0.9)
    hub = material("TruckHub", lin("#F6E8C8"), 0.5)
    chrome = material("TruckChrome", lin("#DCD6E4"), 0.3)
    crust = material("PizzaCrust", lin("#D9913A"), 0.8)
    cheese = material("PizzaCheese", lin("#FFD23F"), 0.6)
    pepp = material("PizzaPepperoni", lin("#C23424"), 0.7)

    root = empty("PizzaTruck")

    # ---- chassis / underbody
    rbox("Chassis", (2.3, 5.9, 0.35), (0, 0.0, 0.78), dark, root, 0.1, 2)
    rbox("Skirt_Cab", (2.55, 2.7, 0.32), (0, 1.75, 0.95), red, root, 0.12, 2)

    # ---- cab (y 0.55 .. 1.95) and a bulbous hood (1.95 .. 3.0)
    rbox("Cab", (2.5, 1.3, 1.8), (0, 1.2, 1.85), red, root, 0.42, 3)
    rbox("CabRoof", (2.6, 1.64, 0.2), (0, 1.34, 2.8), red, root, 0.09, 2)
    rbox("Hood", (2.5, 1.25, 0.95), (0, 2.4, 1.38), red, root, 0.4, 3)
    rbox("HoodTop", (2.3, 1.15, 0.2), (0, 2.42, 1.9), red, root, 0.09, 2, rotation=(math.radians(-5), 0, 0))
    rbox("Grille", (1.55, 0.1, 0.55), (0, 3.02, 1.18), dark, root, 0.1, 2)
    for i in range(3):
        rbox("GrilleBar_%d" % i, (1.4, 0.06, 0.07), (0, 3.09, 1.02 + i * 0.17), chrome, root, 0.025, 1)
    # fat fenders over every wheel (front red, rear cream)
    for s, nm in ((-1, "L"), (1, "R")):
        rbox("FrontFlare_" + nm, (0.38, 1.5, 0.22), (s * 1.33, WHEEL_Y_FRONT, 1.2), red, root, 0.1, 2)
        rbox("RearFlare_" + nm, (0.38, 1.5, 0.22), (s * 1.33, WHEEL_Y_REAR, 1.2), cream, root, 0.1, 2)

    # windshield (sloped), side windows
    rbox("WindshieldFrame", (2.4, 0.12, 1.1), (0, 1.93, 2.3), dark, root, 0.07, 2, rotation=(math.radians(12.5), 0, 0))
    rbox("Windshield", (2.2, 0.06, 0.92), (0, 1.99, 2.31), glass, root, 0.03, 1, rotation=(math.radians(12.5), 0, 0))
    for s, nm in ((1, "R"), (-1, "L")):
        rbox("CabWindow_" + nm, (0.08, 1.0, 0.82), (s * 1.265, 1.45, 2.3), glass, root, 0.05, 2)
        rbox("CabDoorLine_" + nm, (0.06, 0.05, 1.5), (s * 1.29, 0.95, 1.9), dark, root, 0.02, 1)
        rbox("DoorHandle_" + nm, (0.1, 0.24, 0.08), (s * 1.28, 1.1, 1.8), chrome, root, 0.03, 2)
        rbox("Mirror_" + nm, (0.14, 0.3, 0.36), (s * 1.55, 1.95, 2.3), chrome, root, 0.06, 2)
        rbox("MirrorArm_" + nm, (0.3, 0.06, 0.06), (s * 1.38, 1.95, 2.2), dark, root, 0.02, 1)

    # ---- lights & bumpers: fat chrome bumpers, big round "eye" headlights
    rbox("FrontBumper", (2.65, 0.3, 0.3), (0, 3.09, 0.78), chrome, root, 0.12, 3)
    rbox("RearBumper", (2.65, 0.3, 0.3), (0, -3.07, 0.78), chrome, root, 0.12, 3)
    for s, nm in ((1, "R"), (-1, "L")):
        tor = rcyl("HeadlightRing_" + nm, 0.34, 0.16, (s * 0.88, 3.04, 1.45), chrome, root, (math.pi / 2, 0, 0), 24, 0.05, 2)
        rcyl("Headlight_" + nm, 0.27, 0.2, (s * 0.88, 3.09, 1.45), lamp, root, (math.pi / 2, 0, 0), 24, 0.06, 2)
        rcyl("Taillight_" + nm, 0.2, 0.12, (s * 1.0, -3.2, 1.35), tail, root, (math.pi / 2, 0, 0), 16, 0.04, 2)
        rbox("Indicator_" + nm, (0.22, 0.12, 0.16), (s * 1.12, 3.09, 1.0), lamp, root, 0.05, 2)
    rbox("NumberPlate", (0.6, 0.05, 0.24), (0, -3.24, 0.96), cream, root, 0.05, 2)
    rcyl("ExhaustPipe", 0.08, 0.5, (0.85, -3.3, 0.62), chrome, root, (math.pi / 2, 0, 0), 12, 0.02, 1)

    # ---- kitchen box shell: x +-1.25, y -3.1 .. 0.5, z 0.95 .. 3.3 (2.35 m high inside); interior unchanged
    ky0, ky1, kz0, kz1, th = -3.1, 0.5, 0.95, 3.3, 0.1
    # the floor, roof and front wall are narrower / shorter than the side walls so no two outer faces share a plane (z-fighting)
    rbox("KitchenBox_Floor", (2.4, ky1 - ky0 - 0.06, 0.14), (0, (ky0 + ky1) / 2, kz0 + 0.01), inner, root, 0.03, 1)
    rbox("KitchenBox_Roof", (2.4, ky1 - ky0 - 0.04, th), (0, (ky0 + ky1) / 2, kz1 - th / 2 - 0.01), cream, root, 0.03, 1)
    rbox("KitchenBox_RoofTrim", (2.78, ky1 - ky0 + 0.24, 0.16), (0, (ky0 + ky1) / 2, kz1 + 0.07), cream, root, 0.07, 2)
    for s_, nm in ((1, "R"), (-1, "L")):
        rbox("KitchenBox_RoofEdge_" + nm, (0.14, ky1 - ky0 + 0.24, 0.2), (s_ * 1.34, (ky0 + ky1) / 2, kz1 + 0.05), red, root, 0.06, 2)
    rbox("KitchenBox_RoofEdge_Rear", (2.78, 0.14, 0.2), (0, ky0 - 0.12, kz1 + 0.05), red, root, 0.06, 2)
    rbox("KitchenBox_FrontWall", (2.4, th - 0.03, kz1 - kz0 - 0.08), (0, ky1 - th / 2 - 0.015, (kz0 + kz1) / 2 - 0.02), inner, root, 0.03, 1)
    _wall_x("KitchenBox_WallR", 1.2, ky0, ky1, kz0, kz1, (-2.7, -0.4, 1.9, 2.9), th, cream, root)
    _wall_x("KitchenBox_WallL", -1.2, ky0, ky1, kz0, kz1, (-2.4, -0.7, 1.9, 2.8), th, cream, root)
    rbox("KitchenBox_GlassL", (0.05, 1.84, 1.04), (-1.2, -1.55, 2.35), glass, root, 0.04, 1)
    rx0, rx1, rz0, rz1 = -0.85, 0.85, 1.7, 2.8
    ry = ky0 + th / 2
    rbox("KitchenBox_RearLower", (2.5, th, rz0 - kz0), (0, ry, (kz0 + rz0) / 2), cream, root, 0.03, 1)
    rbox("KitchenBox_RearUpper", (2.5, th, kz1 - rz1), (0, ry, (rz1 + kz1) / 2), cream, root, 0.03, 1)
    rbox("KitchenBox_RearPillarL", (rx0 + 1.25, th, rz1 - rz0), ((-1.25 + rx0) / 2, ry, (rz0 + rz1) / 2), cream, root, 0.03, 1)
    rbox("KitchenBox_RearPillarR", (1.25 - rx1, th, rz1 - rz0), ((1.25 + rx1) / 2, ry, (rz0 + rz1) / 2), cream, root, 0.03, 1)
    # the rear window stays OPEN on purpose: the driver sees the cook through it (and the cook sees the road)
    # livery band (wide red swoosh) + rear band
    rbox("KitchenBox_BandR", (0.06, 3.5, 0.34), (1.27, -1.3, 1.3), red, root, 0.05, 2)
    rbox("KitchenBox_BandL", (0.06, 3.5, 0.34), (-1.27, -1.3, 1.3), red, root, 0.05, 2)
    rbox("KitchenBox_BandRear", (2.5, 0.06, 0.34), (0, ky0 - 0.03, 1.3), red, root, 0.05, 2)
    # two red racing stripes down the roof: the driver camera mostly sees the roof, so it carries the livery
    for sx, nm in ((-0.45, "L"), (0.45, "R")):
        rbox("KitchenBox_RoofStripe_" + nm, (0.34, ky1 - ky0 + 0.1, 0.1), (sx, (ky0 + ky1) / 2, kz1 + 0.17), red, root, 0.02, 1)
    # roof vent (chimney) so the roof reads as a working kitchen
    rcyl("KitchenBox_Vent", 0.2, 0.5, (-0.98, -2.4, kz1 + 0.35), cream, root, (0, 0, 0), 14, 0.05, 2)
    rcyl("KitchenBox_VentCap", 0.3, 0.12, (-0.98, -2.4, kz1 + 0.64), red, root, (0, 0, 0), 14, 0.04, 2)

    # ---- serving hatch (+X) CLOSED for driving: roller shutter in the opening, awning rolled up above it, shelf folded flat
    hy0, hy1, hz0, hz1 = -2.7, -0.4, 1.9, 2.9
    hyc, hzc = (hy0 + hy1) / 2, (hz0 + hz1) / 2
    rbox("KitchenBox_HatchFrame", (0.16, hy1 - hy0 + 0.22, hz1 - hz0 + 0.22), (1.25, hyc, hzc), red, root, 0.07, 2)
    rbox("KitchenBox_HatchShutter", (0.12, hy1 - hy0 - 0.02, hz1 - hz0 - 0.02), (1.29, hyc, hzc), cream, root, 0.04, 1)
    for i in range(5):  # roller-shutter slats
        rbox("KitchenBox_HatchSlat_%d" % i, (0.05, hy1 - hy0 - 0.12, 0.05), (1.34, hyc, hz0 + 0.17 + i * 0.17), inner, root, 0.015, 1)
    rbox("KitchenBox_HatchHandle", (0.1, 0.5, 0.1), (1.36, hyc, hz0 + 0.1), chrome, root, 0.04, 1)
    # the awning, rolled up: a fat striped roll above the hatch (alternating red / cream segments) with end caps
    n = 6
    seg = 2.6 / n
    for i in range(n):
        rcyl("Awning_Roll_%d" % i, 0.2, seg, (1.37, -0.2 - seg * (i + 0.5), hz1 + 0.355), red if i % 2 == 0 else cream, root, (math.pi / 2, 0, 0), 14, 0.03, 1)
    rbox("Awning_Bracket_F", (0.12, 0.1, 0.12), (1.3, -0.12, hz1 + 0.3), dark, root, 0.03, 1)
    rbox("Awning_Bracket_R", (0.12, 0.1, 0.12), (1.3, -2.88, hz1 + 0.3), dark, root, 0.03, 1)
    # the serving shelf, folded up flat against the wall under the hatch
    rbox("HatchCounter", (0.1, 2.2, 0.5), (1.31, hyc, 1.5), hub, root, 0.04, 1)

    # ---- the oversized roof pizza slice (tip down, crust up). Chunky, rounded, with fat toppings.
    cy = -1.3
    rbox("RoofSign_Stand", (0.3, 0.3, 0.7), (0, cy, 3.7), dark, root, 0.08, 2)
    _prism("RoofSign_Cheese", [(0, 3.9), (-1.3, 5.9), (1.3, 5.9)], 0.4, cy, cheese, root, 0.1)
    rcyl("RoofSign_Crust", 0.22, 3.0, (0, cy, 5.95), crust, root, (0, math.pi / 2, 0), 16, 0.06, 2)
    for i, (px, pz) in enumerate([(-0.6, 5.45), (0.55, 5.25), (0.0, 4.6)]):
        for side in (1, -1):
            rcyl("RoofSign_Pepperoni_%d_%d" % (i, side), 0.25, 0.12, (px, cy + side * 0.22, pz), pepp, root, (math.pi / 2, 0, 0), 12, 0.05, 1)

    # ---- wheels (empties at the axle centre)
    _wheel("Wheel_FL", -WHEEL_X, WHEEL_Y_FRONT, root, tyre, hub, red, chrome)
    _wheel("Wheel_FR", WHEEL_X, WHEEL_Y_FRONT, root, tyre, hub, red, chrome)
    _wheel("Wheel_RL", -WHEEL_X, WHEEL_Y_REAR, root, tyre, hub, red, chrome)
    _wheel("Wheel_RR", WHEEL_X, WHEEL_Y_REAR, root, tyre, hub, red, chrome)

    # smooth shading by angle: round forms shade smoothly, sharp creases stay (the exporter writes EDGE smoothing)
    tris = 0
    for o in [root] + list(root.children_recursive):
        if o.type != "MESH":
            continue
        tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
    print("TRUCK_TRIS", tris)
    return root
