"""Shared mesh helpers for the road-hazard and traffic-car assets (not an asset itself; build.py never loads it).

Asset files add this folder to sys.path and `import _common`.
"""
import math
import bpy
import bmesh


def _link(name, bm, mat, parent):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(mat)
    o.parent = parent
    return o


def blob(rx, ry, n, wobble, rng, lobes=3, harm=0.6):
    """Star-shaped outline (counter-clockwise) with smooth random wobble, as a list of (x, y)."""
    phases = [rng.uniform(0, 6.283) for _ in range(3)]
    amps = [rng.uniform(0.5, 1.0) for _ in range(3)]
    pts = []
    for i in range(n):
        a = 6.283185 * i / n
        w = amps[0] * math.sin(a * lobes + phases[0]) + amps[1] * math.sin(a * (lobes + 2) + phases[1]) * harm \
            + amps[2] * math.sin(a * 2 + phases[2]) * 0.5
        r = 1.0 + wobble * w
        pts.append((rx * r * math.cos(a), ry * r * math.sin(a)))
    return pts


def slab(name, pts, z0, z1, mat, parent):
    """Star-shaped (about its centroid) counter-clockwise polygon extruded from z0 to z1. No bottom face."""
    bm = bmesh.new()
    n = len(pts)
    b = [bm.verts.new((x, y, z0)) for x, y in pts]
    t = [bm.verts.new((x, y, z1)) for x, y in pts]
    c = bm.verts.new((sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n, z1))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((t[i], t[j], c))
        bm.faces.new((b[i], b[j], t[j], t[i]))
    return _link(name, bm, mat, parent)


def ring(name, outer, inner, z_top, z_inner, mat, parent):
    """Flat ring between two counter-clockwise outlines with the same point count. Outer wall goes to z=0,
    inner wall drops to z_inner."""
    bm = bmesh.new()
    n = len(outer)
    ot = [bm.verts.new((x, y, z_top)) for x, y in outer]
    ob = [bm.verts.new((x, y, 0.0)) for x, y in outer]
    it = [bm.verts.new((x, y, z_top)) for x, y in inner]
    ib = [bm.verts.new((x, y, z_inner)) for x, y in inner]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ot[i], ot[j], it[j], it[i]))
        bm.faces.new((ob[i], ob[j], ot[j], ot[i]))
        bm.faces.new((it[i], it[j], ib[j], ib[i]))
    return _link(name, bm, mat, parent)


def prism_x(name, pts_yz, x0, x1, mat, parent):
    """Side profile polygon given as (y, z) points, extruded along X from x0 to x1."""
    bm = bmesh.new()
    verts = [bm.verts.new((x0, y, z)) for y, z in pts_yz]
    bm.faces.new(verts)
    res = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))
    moved = [v for v in res["geom"] if isinstance(v, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, vec=(x1 - x0, 0, 0), verts=moved)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    return _link(name, bm, mat, parent)
