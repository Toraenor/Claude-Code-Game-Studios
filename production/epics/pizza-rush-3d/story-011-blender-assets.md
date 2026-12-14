# Story 011: Blender models and variations for the placeholder props

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-14

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4` (the world the truck drives in), continuing story 010: replace the remaining grey-box primitives with real models, and give the props variations so the city does not repeat one object everywhere.

**Why**: After story 010 only the truck and the street lamp have real models. Buildings, trees, bushes, hydrants, road hazards and traffic cars are still primitives, and every prop of a kind looks the same.

**What changes in the code** (found by reading it, not guessed):
- Buildings are unit cubes: `CityBuilder.PlaceBox` stretches the prefab to each footprint and height (12–40 m tall). A modelled building cannot just be stretched without distorting its windows and doors.
- The city places one tree prefab (`PropSpec.Variant` is always 0) and one prefab per hazard kind; furniture and buildings already pick from arrays (`CityLayout` variants).
- Crashes use rectangles from the layout, not Unity colliders, so models are visual only.
- `TrafficCar` tints the `_tinted` renderers with the car colours; the cars are built in `RouteSceneBuilder.CreateCar`.
- The Blender pipeline is `tools/blender/` (`build.sh <asset>`, scripts in `assets/`, helpers in `lib.py`).

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after stories 007, 008 and 010 (all touch the city and the truck).

---

## Acceptance Criteria

- [ ] **Blender scripts.** Each asset below is a script in `tools/blender/assets/`, built with `tools/blender/build.sh`, exporting an FBX to `PizzaCoop/Assets/Models/`. The preview images were opened and checked.
- [ ] **Buildings.** At least 6 distinct building models (shape, roof, windows, ground-floor details) replace the four coloured cubes. Details are not visibly stretched across the footprints and heights `CityBuilder` uses.
- [ ] **Street furniture and nature.** 3 variants each of the tree, the bush, the hydrant and the street lamp (the lamp keeps its current model as one of them).
- [ ] **Storm drain.** A new decorative storm-drain prop in 3 variants, placed at the road edges by the city layout. It has no gameplay behaviour and no crash shape.
- [ ] **Hazards and road pieces.** 3 variants each of the cone, hay bale, pothole, oil slick and speed bump, and a modelled ramp. Gameplay shapes, hit sizes and tuning are unchanged.
- [ ] **Traffic cars.** 3 variants each of the sedan, van and tractor. The paint tint still works and the wheels sit on the ground.
- [ ] **Variants are chosen by the seed.** A run looks the same every time. Picking variants does not change the street grid, the building footprints or the delivery destinations (compare the delivery spots before and after).
- [ ] **Look.** Captured screenshots show a block of the city with the new buildings and props, the storm drain, and traffic.
- [ ] **Nothing else breaks.** `Game`, `City`, `RouteTest` and `DrivingTest` launch. Crash, delivery and truck behaviour is unchanged.
- [ ] **Prefab rule.** Each model is wrapped in a prefab in `Assets/Prefabs/`, patched only where missing (`.claude/rules/unity-prefabs.md`). Existing links on the City and hazard prefabs keep working. Materials are URP Lit in `Assets/Materials/`.
- [ ] **Coherence review.** At the end, the `art-director` reviews every model made so far (truck, street lamp and all of this story's) for one consistent style: proportions, palette, level of detail, silhouette, material finish. Findings are listed; each is fixed or accepted by the person.

---

## Implementation Notes

- **Style**: match the existing truck and lamp models (low-poly, flat colours, no textures or UVs, 1 unit = 1 m, scripted with `lib.py`). The truck is the reference for palette and detail level.
- **Buildings**: one approach is a unit-cube body stretched as today with the modelled details (storefront, awning, roof props) placed unstretched at footprint-relative spots; another is modules by floor. Decide in play, and report the choice.
- **Variants**: pick by a hash of position or an own seeded draw, never by taking draws from the layout's random stream, so the layout stays identical. Compare the layout and the delivery spots (`DeliveryTuning` seed 11) before and after.
- **Storm drain**: the city layout needs a place for it (road edge or kerb). Keep it clear of the driving line and out of the solids list.
- **Cars**: keep `_tinted` parts for the paint colour; the wheels stay separate parts of the model.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- Textures and UVs, and animation.
- The truck and the kitchen (models already done in story 010).
- Gameplay for the storm drain or any new hazard behaviour; changes to hazard tuning.
- Sound.

---

## Files

*Real list at the end of the Unity half (the Blender scripts and FBX are the artists' part).*

**Code (`PizzaCoop/Assets/Scripts/City/`)**
- `CityVariants.cs` (new): variant picks by a hash of the seed and position, never the layout's random stream.
- `BuildingStack.cs`, `BuildingModules.cs` (new): stacks GroundFloor + N x Floor + Roof to a height, tiles bays across a wide footprint, scales x and z only.
- `CityBuilder.cs`: wall prefab, building stacking and facing, variant lists (trees, lamps, hydrants, hazards, ramps, cars), storm drains, bushes and hay bales.
- `CityLayout.cs`: storm drain, bush and hay-bale lists from their own generators (the layout hash is unchanged).
- `CityTuning.cs`: storm drain and bush / hay-bale values.
- `../Route/RouteBuilder.cs`: the same variant lists for the route; `../Route/Hazards/Ramp.cs`: optional modelled `_body`.

**Editor (`PizzaCoop/Assets/Editor/`)**
- `PropModelsBuilder.cs` (new; menu PizzaRush/Set Up Prop Models, `-executeMethod PropModelsBuilder.Apply`): materials, variant prefabs, combined building modules, City and Route prefab lists, import fix for the models.
- `CitySceneBuilder.cs`, `RouteSceneBuilder.cs`: set the wall prefab, call `PropModelsBuilder.Apply`, grass colours.

**Data and assets**
- `PizzaCoop/Assets/Data/BuildingModules_A..F.asset`
- `PizzaCoop/Assets/Models/*.fbx` (artists) and `PizzaCoop/Assets/Models/Combined/building_*_{GroundFloor,Floor,Roof}.asset` (combined meshes)
- `PizzaCoop/Assets/Materials/Prop_*.mat`, `Grass.mat`, `ParkGrass.mat`
- `PizzaCoop/Assets/Prefabs/`: Building_A..F, Tree_, Bush_, Hydrant_, HayBale_, StormDrain_, Cone_, Pothole_, OilSlick_, SpeedBump_, Sedan_, Van_, Tractor_ A..C, StreetLamp_B, StreetLamp_C; Ramp_A..C once ramp_a..c.fbx exist; `City.prefab` and `Route.prefab` (lists filled)
- `PizzaCoop/Assets/Scenes/Game.unity`, `City.unity` (rebuilt), `RouteTest.unity` (rebuild)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-011-blender-assets/`: a city block with the new buildings, props and storm drain, traffic, and the hazards.
- The art director's coherence review in `production/qa/evidence/story-011-blender-assets/art-review.md`.
- A Visual/Feel sign-off in `production/qa/evidence/story-011-blender-assets-evidence.md`.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-007-city-free-driving.md`, `production/epics/pizza-rush-3d/story-010-real-models.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-12-14
**Criteria**: 11/11 passing (none deferred)
**Deviations**: Advisory only. The pothole ring is proven up close but not at 40 m or more. The river's last teal tint was not re-captured. Hay bale B and bush C are accepted carry-overs. The art director opened 11 of 26 final captures. RouteTest and DrivingTest were not launched by me; the person confirmed "nothing else breaks".
**Test Evidence**: `production/qa/evidence/story-011-blender-assets/` (shots, final, final2, art-review.md with three reviews), sign-off `production/qa/evidence/story-011-blender-assets-evidence.md` (all rows approved 2026-12-14)
**Reviewed by**: self, no independent review (solo mode); art-director coherence review ran separately, final verdict COHERENT

## Calls beyond the design
- Storm drains about every 48 m (±8), 0.55 m in from the asphalt edge (`CityTuning`) · kept 2026-12-14
- Bushes about every 16 m at 60% chance; 3 hay bales per park; all walk-through (`CityTuning`) · kept 2026-12-14
- At most one warehouse (Building F) per block (`CityBuilder.PickBuilding`) · kept 2026-12-14
- Tractor paints ochre, olive, tomato (`RouteTuning.tractorColors`) · kept 2026-12-14
- Sage grass, dusty-teal river, dark-brown boundary wall (`CitySceneBuilder`) · kept 2026-12-14
- Ramps 7 m × 7 m × 1.1 m (`Ramp.cs`) · kept 2026-12-14
- Cars narrowed to fit their hit boxes (`tools/blender/assets/_traffic.py`) · kept 2026-12-14
