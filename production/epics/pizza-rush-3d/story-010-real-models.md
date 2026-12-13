# Story 010: Real models for the truck and the street lamp

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-13

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 2` (the 3D truck) and `feature 4` (the world it drives in): replace grey-box primitives with real models.

**Why**: The truck and the city lamps are still primitives. The `technical-artist` modelled both with the scripted Blender pipeline (`tools/blender/`, assets `pizza_truck.py` and `street_lamp.py`), and the FBX files sit in `PizzaCoop/Assets/Models/`, but nothing uses them yet.

**What changes in the code** (found by reading it):
- The Truck prefab is built from primitives with a `Box` part that `GameTruck` mounts the kitchen on (`GameSceneBuilder`).
- `TruckController` already tracks the steering angle (`_steer`) and forward speed, which the wheels need.
- The `StreetLamp` prefab is created from primitives by `CitySceneBuilder`.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after stories 005, 006, 007 and 009, which all touch the Truck prefab and `TruckController`.

---

## Acceptance Criteria

- [ ] **Import is correct.** `pizza_truck.fbx` and `street_lamp.fbx` import at the right scale (the truck is 2.6 x 6.4 m) and the right way round (nose along +Z, standing upright). Their materials render in URP Lit and are not pink. The extracted materials live in `Assets/Materials/`, and the lamp lens uses emission.
- [ ] **The truck wears the model.** The Truck prefab shows the model instead of its primitive cab and box. The gameplay hit box, `TruckController`, the crash-feedback squash and roll, and every existing link stay unchanged. Visual and physical parts are separate, so the model can be swapped again without touching the physics.
- [ ] **The kitchen still fits.** The model's rear box is about 2.5 x 3.6 x 2.35 m. The kitchen (`KitchenPhysics`, the cook, the stations and the cook camera) keeps working in it. Either the kitchen's interior is retuned to match the model or the model is rescaled. The cook stands inside the box, with the counters, oven and rack where the player expects, and nothing sticks through the walls.
- [ ] **Wheels move.** The four `Wheel_FL`, `Wheel_FR`, `Wheel_RL` and `Wheel_RR` pivots spin with the truck's speed, forward and in reverse. The front pair steer with the current steering angle. The wheels stay on the ground over ramps and while the truck is airborne. A small component on the Truck prefab does this, and its values (such as the steer scale) live in a data asset.
- [ ] **The cook can be seen.** From the driver's camera, the serving hatch and windows show the cook inside. From the cook camera, the cook is not hidden by the roof.
- [ ] **Lamps use the model.** The `StreetLamp` prefab uses the new model. The solid hit box that crashes use is unchanged. The lamps in `City.unity` update through the prefab, not by rebuilding the scene.
- [ ] **Nothing else breaks.** `Game`, `City`, `RouteTest` and `DrivingTest` still launch. The crash, penalty, boost and handbrake behaviours of stories 006 and 009 work as before, and `GameTruck` keeps its links.
- [ ] **Prefab rule.** The changes are made in the prefabs, or by an editor script that patches only what is missing (`.claude/rules/unity-prefabs.md`).

---

## Implementation Notes

- **Materials**: Unity may import FBX materials with a non-URP shader. Extract them as URP Lit materials in `Assets/Materials/` and remap them on import.
- **Axis and scale**: the pipeline exports with -Z forward / Y up and 1 unit = 1 m (`tools/blender/README.md`). Check orientation and size in the first import. The FBX has not been opened in Unity yet.
- **Wheels**: the `Wheel_*` objects are empties whose origin is the axle centre. Spin them around local X, steer the front pair around Y.
- **Kitchen**: the model's kitchen box is x ±1.25, y -3.1 to 0.5, floor at z 0.95, roof at z 3.3 (Blender axes; Unity y/z swap). The placeholder is 2.4 x 2.2 x 4.2 centred 1.4 m behind the origin. Decide in play which side should adapt.
- **Flaws reported by the artist** (do not fix in this story): the awning and mirrors stick out past 2.6 m, the lens faces down, the wheel arches are flat flares, and there are no UVs.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- Models for the traffic cars, buildings and hydrant.
- Textures and UVs, and animation beyond the wheels.
- Interior detail in the kitchen, like a modelled oven.
- Changes to the Blender models themselves: flaws found on import go back to the `technical-artist` as a separate task.

---

## Files

- PizzaCoop/Assets/Scripts/Truck/WheelAnimator.cs
- PizzaCoop/Assets/Scripts/Truck/WheelTuning.cs
- PizzaCoop/Assets/Scripts/Truck/TruckController.cs
- PizzaCoop/Assets/Editor/RealModelsBuilder.cs
- PizzaCoop/Assets/Data/WheelTuning.asset
- PizzaCoop/Assets/Prefabs/Truck.prefab
- PizzaCoop/Assets/Prefabs/GameTruck.prefab
- PizzaCoop/Assets/Prefabs/Kitchen.prefab
- PizzaCoop/Assets/Prefabs/KitchenShell.prefab
- PizzaCoop/Assets/Prefabs/StreetLamp.prefab
- PizzaCoop/Assets/Models/pizza_truck.fbx.meta
- PizzaCoop/Assets/Models/street_lamp.fbx.meta
- PizzaCoop/Assets/Materials/pizza_truck_*.mat (12), street_lamp_*.mat (3)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-010-real-models/`: the truck from the chase camera, the kitchen seen from the cook camera, a lamp in the city, the wheels turning.
- A Visual/Feel sign-off in `production/qa/evidence/story-010-real-models-evidence.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-006-crash-chaos.md`, `production/epics/pizza-rush-3d/story-007-city-free-driving.md`, `production/epics/pizza-rush-3d/story-009-nervous-handling.md`
- Unlocks: none

---

## Completion Notes
**Completed**: 2026-12-13
**Criteria**: 8/8 passing. Wheels, lamps and "nothing else breaks" rest on the person's "Yes — passes" with no retained image.
**Deviations**: Closed with the person's acceptance despite two BLOCKING visual gaps: no retained wheel-turning image, no lamp close-up (only a distant view in `City.png`), and no Visual/Feel sign-off file (`production/qa/evidence/story-010-real-models-evidence.md`). Advisory: `GameTruck.prefab` had three dangling Box overrides removed by a YAML text edit.
**Test Evidence**: waived at qa.level minimal; screenshots in `production/qa/evidence/story-010-real-models/` (Game, City, DrivingTest, RouteTest, KitchenTest), stamp unchanged.
**Reviewed by**: self, no independent review
**Flaws for the technical-artist** (separate task): Wheel_* children import offset from their pivots (worked around by an import hook), the README axis note is wrong, the lamp base is wider than its hit box, and all lamp arms point the same way.

## Calls beyond the design
- Kitchen interior retuned, counter shortened 1.95 to 1.32 m instead of rescaling the model (`Prefabs/Kitchen.prefab`, `Editor/RealModelsBuilder.cs`) · kept 2026-12-13
- Roof, upper walls and awning on cut-away layer 6 (`Prefabs/GameTruck.prefab`) · kept 2026-12-13
- Wheel defaults radius 0.55, steer scale 1, max steer 45° (`Data/WheelTuning.asset`) · kept 2026-12-13
- Model turned 180° about Y on a `Model` child (`Prefabs/Truck.prefab`, `Prefabs/StreetLamp.prefab`) · kept 2026-12-13
