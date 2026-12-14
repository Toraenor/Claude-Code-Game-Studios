"""Builds one asset: blender --background --python tools/blender/build.py -- <asset> [--no-preview]

<asset> is the file name (no .py) of a script in tools/blender/assets/. That script defines
build() -> root object (an empty with the model's parts as children). This driver resets the
scene, builds it, exports the FBX to PizzaCoop/Assets/Models/ and renders previews to tools/blender/out/.
"""
import importlib.util
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lib  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if not args:
    sys.exit("usage: build.py -- <asset> [--no-preview]")
name = args[0]
spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, "assets", name + ".py"))
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)

lib.reset()
root = mod.build()
print("EXPORTED", lib.export_fbx(name, root, getattr(mod, "SMOOTH", "EDGE")))
if "--no-preview" not in args:
    lib.render_previews(name, root)
    print("PREVIEWS", lib.PREVIEW_DIR)
