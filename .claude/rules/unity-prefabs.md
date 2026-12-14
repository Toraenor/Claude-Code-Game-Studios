---
paths:
  - "PizzaCoop/Assets/**/*.cs"
  - "Assets/**/*.cs"
  - "**/*.unity"
  - "**/*.prefab"
---

# Unity: Prefabs, Never Raw Scripts in a Scene

The user's standing rule for this project. It applies to every agent and every skill
that writes Unity code, scenes, prefabs or the editor scripts that build them.

## The rule

- **Every scene object that carries one of the game's own MonoBehaviours is an
  instance of a prefab** in `Assets/Prefabs/`: the truck, the road, the cameras,
  hazards, kitchen stations, and so on. Never `AddComponent<OurScript>()` onto a
  bare GameObject in a scene, and never build such an object by hand in a scene
  builder or bootstrap script.
- **A scene holds prefab instances plus scene-only overrides**: links to other
  objects in the same scene (the truck's road, the camera's truck) and placement.
  Everything else (tuning assets, input actions, materials, child parts) is set on
  the prefab.
- Objects with no script of the game's own (a directional light, a plain
  Unity camera with no game script) may stay plain scene objects.

## What the prefab exposes

- **Configuration lives in assets, set in the inspector**: tuning values in a
  ScriptableObject (e.g. `Assets/Data/TruckTuning.asset`), never literals in code.
- **Input is exposed, never hard-coded**: actions live in
  `Assets/Input/PizzaRushControls.inputactions`, and scripts take
  `InputActionReference` fields assigned on the prefab. Never write binding strings
  (`"<Keyboard>/..."`, `"<Gamepad>/..."`) in `Awake` or anywhere else in code.
- A script whose required references are empty logs one clear error naming the
  prefab to use, and disables itself; it does not throw every frame.

## Editor scripts that build prefabs and scenes

- Create a prefab **only when it is missing** (`PrefabUtility.SaveAsPrefabAsset`),
  so the user's edits to it are never overwritten.
- Place prefabs with `PrefabUtility.InstantiatePrefab`, then set only the scene
  links as overrides.
- **Load every asset after `EditorSceneManager.NewScene`**: opening a new scene
  unloads assets no scene uses yet, and a reference loaded before it goes dead
  (seen in this project: the camera's tuning link saved empty).
- Check the links before saving, and refuse to save a scene or prefab whose
  required references are empty.

## Checking it

After building a scene, the scene file should contain no
`m_Script: {fileID: 11500000, guid: <one of our scripts>}` block except `stripped`
ones (`--- !u!114 &… stripped`, with `m_PrefabInstance` set), which are how a scene
points into a prefab instance.
