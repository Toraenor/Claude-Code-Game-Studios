# Story 007: The city and free driving

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-13

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4`, revised after play (step 1 of 2): the driver's part is a straight line with nothing to decide. Replace it with a small city the driver crosses freely (Crazy Taxi style). Step 2, the destination marker, deliveries and the timer, is story 008.

**Why**: Playtest feedback after story 005 (and the crash feel of story 006). Dodging obstacles in a line has no decisions in it. A city gives the driver a choice every few seconds (which street, which shortcut, how hard to brake for a corner) and gives every crash somewhere to matter.

**What changes in the code** (found by reading it, not guessed):
- The truck's road is one-dimensional: `IRoadSurface` (`Assets/Scripts/Truck/IRoadSurface.cs`) gives `CenterX(z)`, `HalfWidth` and `HeightAt(z)`, and `TruckController` clamps its heading to the road heading and detects "off the road" by its x offset. None of that holds in a city.
- Traffic cars (`TrafficCar.cs`) run on rails: a distance along the route plus a lane offset.
- Hazards and the fence work in "distance along the route" (`RouteBuilder`, `Hazard.Interact`).

**Scope of this step**: the city exists and can be driven and crashed in. There is no destination, timer or win/lose yet (story 008). To keep the current game playable, `Game.unity` keeps the straight route until story 008 switches it; this story delivers a separate free-roam city scene, `City.unity`, with the join screen's two-player setup, the kitchen riding the truck and the reset key working, but no end condition.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset, never in code.*

- [ ] The truck drives freely in a small city district: a street grid of about 4 x 4 blocks, roughly 500 m across, built from modular block pieces and generated from a seed so it is the same every run. Streets are asphalt; sidewalks and parks slow the truck like the old gravel; buildings are solid.
- [ ] The truck no longer needs a road centre line: no heading clamp to the road, "off the road" means off the asphalt, and it can turn through 360 degrees. Handling from stories 001 and 006 (drift, crash impulses, launches, penalty) is unchanged on the new surface.
- [ ] Buildings, walls and street furniture are crashed into with the story-006 impulse model (an immovable body): they bounce, spin and shake the truck, and count as crashes. The truck can never end up inside a building or fall through the ground.
- [ ] Traffic cars drive the streets on fixed loops (a ring of waypoints along each street, no intersection AI), keep their kind, speed and colour variation, and are knocked about by crashes exactly as in story 006.
- [ ] The hazards of story 002 (cones, potholes, speed bumps, oil, ramps) are placed on the streets by world position and behave as before.
- [ ] The district has shortcuts worth taking (an alley, a park path, a ramp over a gap), each riskier than the street.
- [ ] `City.unity` runs with two players on split screen, the join screen, the kitchen riding the truck and the cook's cooking unchanged. There is no end condition: the run is free roam.
- [ ] The truck can reverse (added after playtest): the brake axis backs the truck up once it is stopped, gas brakes first while rolling backward, reverse is slower than forward, steering works while reversing. Values in `TruckTuning`.
- [ ] The existing straight route, `Game.unity`, `RouteTest` and `DrivingTest` scenes still work through an adapter: the older stories' behaviour and evidence are not broken.
- [ ] Every new value (grid size, block size, sidewalk slowdown, number of traffic loops and their speeds) lives in a data asset.
- [ ] Every scripted object in a scene is a prefab instance (`.claude/rules/unity-prefabs.md`); the city is placed by a builder that creates prefabs only when missing.

---

## Implementation Notes

- **The road abstraction**: replace `IRoadSurface` (one-dimensional) with a free-space surface that answers, for a world position, "is this asphalt, sidewalk or a building, and at what height". Keep the existing straight route working through an adapter that implements the new surface.
- **Collisions**: buildings are immovable bodies in the same `CrashImpulse` model the fence uses (infinite mass); reuse `CrashTuning`.
- **Hazards and traffic**: move them from "distance along the route" to world positions with the smallest change that works; keep `Hazard.Interact` behaviour. Traffic follows waypoints (no `NavMesh`).
- **Play it before moving on**: this step is done when driving and crashing in the city feels right, before any destination or timer exists.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- The destination marker, HUD arrow, deliveries, timer and win/lose: story 008.
- Switching `Game.unity` to the city and rewriting the brief's Goal: story 008.
- A minimap or full map screen, traffic lights, intersection AI, pedestrians, day and night, more than one district.
- Sound, engine pitch and further slapstick feedback (feature 7 later slice).
- Changing the cooking, the recipes or the kitchen physics.

---

## Files

- PizzaCoop/Assets/Scripts/City/ (CityTuning, CityLayout, CityLoop, CityBuilder, CityRun)
- PizzaCoop/Assets/Scripts/Route/IDriveWorld.cs, DriveRun.cs
- PizzaCoop/Assets/Scripts/Crash/CrashResolver.cs
- PizzaCoop/Assets/Scripts/Truck/IRoadSurface.cs, StraightRoadSurface.cs, TruckController.cs
- PizzaCoop/Assets/Scripts/Route/RouteBuilder.cs, TrafficCar.cs, RouteRun.cs, Hazards/*.cs
- PizzaCoop/Assets/Scripts/Players/GameRun.cs
- PizzaCoop/Assets/Editor/CitySceneBuilder.cs
- PizzaCoop/Assets/Data/CityTuning.asset
- PizzaCoop/Assets/Prefabs/City.prefab, BuildingBrick/Sand/Grey/Blue, StreetLamp, Hydrant
- PizzaCoop/Assets/Scenes/City.unity

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration + Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-007-city-free-driving/`: the city from the chase camera, a street with traffic, a crash into a building, a shortcut.
- A Visual/Feel sign-off in `production/qa/evidence/story-007-city-free-driving-evidence.md`.
- A playtest note: does driving through the city feel fun and readable at speed?

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`, `production/epics/pizza-rush-3d/story-002-route-and-obstacles.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-006-crash-chaos.md`
- Unlocks: `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md`

## Completion Notes
**Completed**: 2026-12-13 (closed with the gaps below accepted by the person)
**Criteria**: 6 of 10 passing on the person's word; the shortcuts and `City.unity` (two players, kitchen, reset) criterion untested; 2 more only on assertion
**Deviations**: Accepted gaps: no retained screenshot of a street with traffic, a crash into a building or a shortcut; no Visual/Feel sign-off (`production/qa/evidence/story-007-city-free-driving-evidence.md`); no playtest note. The existing screenshots show the join screen only and predate the reverse change (stamp CHANGED for `CityBuilder.cs`, `TruckController.cs`, `RouteBuilder.cs`). Run result: NOT VERIFIED.
**Test Evidence**: waived at qa.level minimal (images required, partly missing as above)
**Reviewed by**: self, no independent review

## Calls beyond the design
- Layout: 105 m blocks, 16 m streets, 4 m sidewalks, right-hand traffic, 8 of 10 streets with loops of 2 cars at 8–14 m/s, start on the middle north–south street (`CityTuning`, `CityLayout`) · kept 2026-12-13
- Terrain: sidewalks and parks slow like gravel, the canal slows like a park, alleys and park paths count as asphalt, 4 shortcuts, 4 m edge wall (`CityTuning`, `CityLayout.KindAt`) · kept 2026-12-13
- Scene and reverse: no driver HUD in `City.unity`; reverse by braking at standstill, 8 m/s, 6 m/s², a short backward roll after a head-on bounce (`TruckTuning`, `TruckController`) · kept 2026-12-13
