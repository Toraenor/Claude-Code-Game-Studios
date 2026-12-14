# Scripted Blender pipeline

Procedural low-poly models: a Python script builds the mesh, this pipeline exports it to Unity
and renders previews so the result can be looked at. Blender 4.2 LTS (`winget install BlenderFoundation.Blender.LTS.4.2`).

```
tools/blender/build.sh <asset> [--no-preview]
```

- `assets/<asset>.py` defines `build()` and returns a root empty with the parts as children (see `assets/street_lamp.py`).
- Output: `PizzaCoop/Assets/Models/<asset>.fbx` (1 unit = 1 m, nose along +Y in Blender = +Z in Unity) and
  `tools/blender/out/<asset>_{front,side,three_quarter,top}.png` (not committed).
- `lib.py` has the helpers: `material`, `box`, `cylinder`, `cone`, `sphere`, `empty`, `export_fbx`, `render_previews`.
- Set `BLENDER=<path>` if Blender is not in the default install folder.

Workflow for an agent: write `assets/<name>.py` -> `build.sh <name>` -> open the preview PNGs -> fix the script -> repeat.
In Unity the FBX is a model, not a prefab: wrap it in a prefab in `Assets/Prefabs/` per `.claude/rules/unity-prefabs.md`.
