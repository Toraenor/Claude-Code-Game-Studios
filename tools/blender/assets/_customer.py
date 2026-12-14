"""Customer people (customer_a .. customer_d) for the delivery stops. Not an asset itself; build.py never loads it.

Story 012. ~1.75 m tall, low-poly flat colour like the truck and the props. Nose/front = +Y, origin on the ground between the feet.
The model is split into the parts the game animates procedurally, each ONE mesh object that is a direct child of the root and has its
origin on its joint (no pivot empties: the FBX exporter shifts the children of nested empties):
  Body   (torso and hips, origin on the ground between the feet)   Head (origin at the neck)
  Arm_L / Arm_R (origin at the shoulder, the arm hangs down -Z)   Leg_L / Leg_R (origin at the hip, the leg hangs down -Z)
Material names are per variant (Cust_<V>_*) so the shared-material step in Unity does not merge two people's colours.
"""
import math
import os
import sys
import bpy

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from lib import box, cylinder, empty, material, sphere  # noqa: E402

HIP_Z = 0.85
SHOULDER_Z = 1.36
NECK_Z = 1.45
SHOULDER_X = 0.27
HIP_X = 0.10


def _merge(name, objs, origin, root):
    """Joins the objects into one mesh (keeping every material), puts its origin on `origin` and parents it to root."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    bpy.context.scene.cursor.location = origin
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o.parent = root
    return o


def _squash(o, scale):
    o.scale = scale
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.object.transform_apply(scale=True)
    return o


def person(v, skin, hair, shirt, shirt2, trousers, shoes, hat=None, hair_style="short", sleeves="short"):
    """Builds one customer. v = variant letter; colours are (r, g, b) linear."""
    n = "Cust_%s_" % v.upper()
    m_skin = material(n + "Skin", skin, 0.8)
    m_hair = material(n + "Hair", hair, 0.9)
    m_shirt = material(n + "Shirt", shirt, 0.8)
    m_shirt2 = material(n + "Trim", shirt2, 0.8)
    m_pants = material(n + "Trousers", trousers, 0.85)
    m_shoes = material(n + "Shoes", shoes, 0.6)
    m_eye = material(n + "Eye", (0.03, 0.03, 0.04), 0.5)
    root = empty("Customer_" + v.upper())

    # Body: torso, hips, a belt/trim stripe, neck
    parts = [
        box("Torso", (0.42, 0.23, 0.56), (0, 0, 1.12), m_shirt),
        box("Hips", (0.38, 0.22, 0.2), (0, 0, 0.90), m_pants),
        box("Trim", (0.43, 0.24, 0.07), (0, 0, 0.99), m_shirt2),
        cylinder("Neck", 0.05, 0.1, (0, 0, 1.42), m_skin, verts=8),
    ]
    _merge("Body", parts, (0, 0, 0), root)

    # Head: skull, eyes, nose, hair and hat (all merged so they turn with the head)
    head = [sphere("Skull", 0.13, (0, 0, 1.60), m_skin)]
    _squash(head[0], (0.95, 1.0, 1.05))
    head.append(box("Eye_L", (0.03, 0.02, 0.035), (-0.05, 0.118, 1.62), m_eye))
    head.append(box("Eye_R", (0.03, 0.02, 0.035), (0.05, 0.118, 1.62), m_eye))
    head.append(box("Nose", (0.03, 0.04, 0.04), (0, 0.13, 1.58), m_skin))
    if hair_style == "short":
        hh = sphere("Hair", 0.138, (0, -0.02, 1.64), m_hair)
        head.append(_squash(hh, (0.98, 1.0, 0.85)))
    elif hair_style == "afro":
        hh = sphere("Hair", 0.18, (0, -0.07, 1.70), m_hair)
        head.append(_squash(hh, (1.0, 0.95, 0.95)))
        head.append(box("Hairline", (0.2, 0.02, 0.05), (0, 0.10, 1.69), m_hair))
    elif hair_style == "long":
        hh = sphere("Hair", 0.14, (0, -0.02, 1.64), m_hair)
        head.append(_squash(hh, (1.0, 1.0, 0.85)))
        head.append(box("HairBack", (0.28, 0.08, 0.34), (0, -0.10, 1.52), m_hair))
    elif hair_style == "bun":
        hh = sphere("Hair", 0.138, (0, -0.02, 1.64), m_hair)
        head.append(_squash(hh, (0.98, 1.0, 0.85)))
        head.append(sphere("Bun", 0.07, (0, -0.10, 1.76), m_hair))
    if hat == "cap":
        head.append(cylinder("CapTop", 0.14, 0.09, (0, 0, 1.70), m_shirt2, verts=12))
        head.append(box("CapPeak", (0.2, 0.16, 0.02), (0, 0.18, 1.67), m_shirt2))
    elif hat == "beanie":
        hh = sphere("Beanie", 0.15, (0, 0, 1.66), m_shirt2)
        head.append(_squash(hh, (1.0, 1.0, 0.8)))
        head.append(cylinder("BeanieRim", 0.145, 0.05, (0, 0, 1.62), m_shirt, verts=12))
        head.append(sphere("Pom", 0.04, (0, 0, 1.79), m_shirt))
    elif hat == "straw":
        head.append(cylinder("StrawBrim", 0.30, 0.02, (0, 0, 1.69), m_hair, verts=14))
        head.append(cylinder("StrawTop", 0.14, 0.12, (0, 0, 1.75), m_hair, verts=12))
        head.append(cylinder("StrawBand", 0.145, 0.04, (0, 0, 1.70), m_shirt2, verts=12))
    _merge("Head", head, (0, 0, NECK_Z), root)

    # Arms: origin at the shoulder, hanging down -Z. Short sleeves show skin on the forearm.
    for side, sx in (("L", -1), ("R", 1)):
        x = sx * SHOULDER_X
        if sleeves == "long":
            arm = [box("Upper", (0.095, 0.095, 0.34), (x, 0, SHOULDER_Z - 0.16), m_shirt),
                   box("Fore", (0.085, 0.085, 0.25), (x, 0, SHOULDER_Z - 0.43), m_shirt)]
        else:
            arm = [box("Upper", (0.10, 0.10, 0.22), (x, 0, SHOULDER_Z - 0.09), m_shirt),
                   box("Fore", (0.08, 0.08, 0.36), (x, 0, SHOULDER_Z - 0.38), m_skin)]
        arm.append(box("Shoulder", (0.11, 0.11, 0.11), (x, 0, SHOULDER_Z - 0.02), m_shirt))
        arm.append(sphere("Hand", 0.055, (x, 0, SHOULDER_Z - 0.60), m_skin))
        _merge("Arm_" + side, arm, (x, 0, SHOULDER_Z), root)

    # Legs: origin at the hip, hanging down -Z, shoe at the bottom
    for side, sx in (("L", -1), ("R", 1)):
        x = sx * HIP_X
        leg = [box("Thigh", (0.15, 0.17, HIP_Z - 0.06), (x, 0, (HIP_Z + 0.06) / 2), m_pants),
               box("Shoe", (0.16, 0.27, 0.09), (x, 0.045, 0.045), m_shoes)]
        _merge("Leg_" + side, leg, (x, 0, HIP_Z), root)
    return root

