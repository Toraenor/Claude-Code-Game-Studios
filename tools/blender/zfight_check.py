"""Finds z-fighting candidates in an asset: faces of two different objects (different materials) that face the same way,
lie less than TOL metres apart along their normal, and overlap in that plane.
Usage: blender --background --python tools/blender/zfight_check.py -- <asset> [tol_m]"""
import importlib.util, os, sys
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lib  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:]
name = args[0]
TOL = float(args[1]) if len(args) > 1 else 0.012
spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, "assets", name + ".py"))
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)
lib.reset()
root = mod.build()
bpy.context.view_layer.update()

from mathutils.bvhtree import BVHTree
_verts, _tris, _owner = [], [], []
faces = []
for o in [root] + list(root.children_recursive):
    if o.type != "MESH":
        continue
    mw = o.matrix_world
    base = len(_verts)
    _verts.extend([mw @ v.co for v in o.data.vertices])
    for p in o.data.polygons:
        vi = list(p.vertices)
        for k in range(1, len(vi) - 1):
            _tris.append((base + vi[0], base + vi[k], base + vi[k + 1])); _owner.append(o.name)
    mats = [m.name if m else "" for m in o.data.materials]
    for p in o.data.polygons:
        if p.area < 0.002:
            continue
        pts = [mw @ o.data.vertices[i].co for i in p.vertices]
        n = (mw.to_3x3() @ p.normal).normalized()
        c = sum(pts, Vector()) / len(pts)
        mat = mats[p.material_index] if p.material_index < len(mats) else ""
        faces.append((o.name, mat, n, n.dot(c), pts, c))


def inside(pt, pts, n):
    # project to the plane's 2D basis and run an even-odd test
    a = Vector((1, 0, 0)) if abs(n.x) < 0.9 else Vector((0, 1, 0))
    u = n.cross(a).normalized(); v = n.cross(u)
    P = [(q.dot(u), q.dot(v)) for q in pts]
    x, y = pt.dot(u), pt.dot(v)
    ins = False
    j = len(P) - 1
    for i in range(len(P)):
        if (P[i][1] > y) != (P[j][1] > y) and x < (P[j][0] - P[i][0]) * (y - P[i][1]) / (P[j][1] - P[i][1] + 1e-12) + P[i][0]:
            ins = not ins
        j = i
    return ins


def samples(f):
    pts = f[4]
    out = [f[5]] + pts
    out += [(pts[i] + pts[(i + 1) % len(pts)]) / 2 for i in range(len(pts))]
    out += [(pts[i] * 0.5 + f[5] * 0.5) for i in range(len(pts))]
    return out


BVH = BVHTree.FromPolygons(_verts, _tris)


def exposed(pt, n, a, b):
    # a ray from 5 cm in front of the surface back at it: the first thing it meets must be one of the two objects
    origin = pt + n * 0.05
    loc, nor, idx, dist = BVH.ray_cast(origin, -n, 0.2)
    return idx is not None and _owner[idx] in (a, b) and dist < 0.05 + 0.03


hits = {}
for i in range(len(faces)):
    a = faces[i]
    for j in range(i + 1, len(faces)):
        b = faces[j]
        if a[0] == b[0] or a[1] == b[1]:
            continue
        if a[2].dot(b[2]) < 0.995:
            continue
        # distance of b's plane from a's plane, along the normal
        if abs(a[3] - b[2].dot(b[5]) * 1.0 - 0.0) > 5 and False:
            continue
        gap = abs(a[2].dot(b[5]) - a[3])
        if gap > TOL:
            continue
        ov = any(inside(s, b[4], b[2]) and exposed(s, a[2], a[0], b[0]) for s in samples(a)) or \
            any(inside(s, a[4], a[2]) and exposed(s, b[2], a[0], b[0]) for s in samples(b))
        if ov:
            key = tuple(sorted((a[0], b[0])))
            hits.setdefault(key, []).append(round(gap * 1000, 1))
for (x, y), gaps in sorted(hits.items()):
    print("ZFIGHT %-34s %-34s faces=%d min_gap_mm=%.1f" % (x, y, len(gaps), min(gaps)))
print("ZFIGHT_TOTAL", len(hits))
