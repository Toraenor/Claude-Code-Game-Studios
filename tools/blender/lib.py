"""Shared helpers for the scripted Blender asset pipeline.

Run through build.py (see README.md). Conventions: 1 Blender unit = 1 metre, +Z up in Blender,
exported to Unity as FBX with -Z forward / Y up so a model's nose points along Unity +Z.
Model nose = Blender +Y.
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS_DIR = os.path.join(REPO, "PizzaCoop", "Assets", "Models")
PREVIEW_DIR = os.path.join(REPO, "tools", "blender", "out")


def reset():
    """Empty scene."""
    bpy.ops.wm.read_factory_settings(use_empty=True)


_materials = {}


def material(name, rgba, roughness=0.7, emission=None):
    """Flat-colour material, one per name per run. rgba is (r, g, b[, a]) in 0..1 (linear)."""
    if name in _materials:
        return _materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    c = tuple(rgba) + ((1.0,) if len(rgba) == 3 else ())
    b.inputs["Base Color"].default_value = c
    b.inputs["Roughness"].default_value = roughness
    m.diffuse_color = c  # shown by the workbench preview
    if emission:
        b.inputs["Emission Color"].default_value = tuple(emission) + (1.0,)
        b.inputs["Emission Strength"].default_value = 2.0
    _materials[name] = m
    return m


def _finish(obj, name, mat, parent):
    obj.name = name
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def soften(o, width=None, segments=2):
    """Storybook Cel form language: round the hard edges (one bevel) and smooth-shade by angle.
    width=0 keeps the edges sharp; width=None picks ~12% of the smallest dimension."""
    me = o.data
    if width is None:
        d = sorted(o.dimensions)
        width = min(0.09, max(0.012, d[0] * 0.12))
    if width > 0:
        bm = bmesh.new()
        bm.from_mesh(me)
        edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.6]
        if edges:
            bmesh.ops.bevel(bm, geom=edges, offset=width, segments=segments, profile=0.5, affect="EDGES")
        bm.to_mesh(me)
        bm.free()
    for p in me.polygons:
        p.use_smooth = True
    if hasattr(me, "use_auto_smooth"):
        me.use_auto_smooth = True
    return o


def box(name, size, location, mat=None, parent=None, rotation=(0, 0, 0), soft=True):
    """Box of size (x, y, z) metres centred on location. soft=False skips the default bevel (for scripts that bevel themselves:
    a second bevel on top of the first one tears the mesh into spikes)."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=location, rotation=rotation)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if soft:
        soften(o)
    return _finish(o, name, mat, parent)


def cylinder(name, radius, depth, location, mat=None, parent=None, rotation=(0, 0, 0), verts=16, soft=True):
    """Cylinder along local Z (rotate to point it elsewhere)."""
    bpy.ops.mesh.primitive_cylinder_add(radius=radius, depth=depth, vertices=verts, location=location, rotation=rotation)
    o = bpy.context.active_object
    return _finish(soften(o) if soft else o, name, mat, parent)


def cone(name, r_bottom, r_top, depth, location, mat=None, parent=None, verts=16):
    """Truncated cone along Z."""
    bpy.ops.mesh.primitive_cone_add(radius1=r_bottom, radius2=r_top, depth=depth, vertices=verts, location=location)
    return _finish(soften(bpy.context.active_object, 0), name, mat, parent)


def sphere(name, radius, location, mat=None, parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, segments=20, ring_count=12, location=location)
    return _finish(soften(bpy.context.active_object, 0), name, mat, parent)


def empty(name, location=(0, 0, 0)):
    """Plain parent object for a model's parts."""
    bpy.ops.object.empty_add(location=location)
    o = bpy.context.active_object
    o.name = name
    return o


def export_fbx(name, root, smooth="EDGE"):
    """Write PizzaCoop/Assets/Models/<name>.fbx with everything under root."""
    os.makedirs(MODELS_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root] + list(root.children_recursive):
        o.select_set(True)
    path = os.path.join(MODELS_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, global_scale=1.0,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        object_types={"MESH", "EMPTY"}, mesh_smooth_type=smooth, add_leaf_bones=False,
        path_mode="COPY", embed_textures=False)
    return path


def render_previews(name, root, size=640):
    """Render PNGs from four angles into tools/blender/out/<name>_<view>.png so the result can be looked at."""
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    pts = [o for o in [root] + list(root.children_recursive) if o.type == "MESH"]
    xs, ys, zs = [], [], []
    for o in pts:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            xs.append(w.x); ys.append(w.y); zs.append(w.z)
    cx, cy, cz = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2
    r = max(max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)) * 1.15 + 0.4

    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.film_transparent = False
    sc.world = bpy.data.worlds.new("W")
    sc.world.color = (0.55, 0.62, 0.72)
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 28  # wide enough to frame 7-11 m wide props
    cam = bpy.data.objects.new("Cam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    views = {"front": (0, 1), "side": (1, 0), "three_quarter": (0.8, 0.8), "top": (0.001, 0.001), "top60": (0, 1)}
    for view, (dx, dy) in views.items():
        if view == "top":
            cam.location = (cx, cy, cz + r * 1.4)
        elif view == "top60":  # like the game cook camera: 60 degrees above the horizon, looking at the front
            cam.location = (cx, cy + r * 1.2 * math.cos(math.radians(60)), cz + r * 1.2 * math.sin(math.radians(60)))
        else:
            cam.location = (cx + dx * r, cy + dy * r, cz + r * 0.5)
        direction = Vector((cx, cy, cz)) - cam.location
        cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW_DIR, "%s_%s.png" % (name, view))
        bpy.ops.render.render(write_still=True)
