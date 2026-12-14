# Story 008: The destination marker, deliveries and the timer

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration + UI + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-13

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4`, revised after play (step 2 of 2), plus the brief's Goal & fail state: a marker that shows the driver where to go, a series of delivery destinations and a hard timer that forces fast, risky driving, so the city of story 007 has a purpose.

**Why**: Playtest feedback after story 005. Free driving in a city (story 007) needs a reason to go somewhere. A beacon and an arrow tell the driver where to go, a hard timer forces fast driving and crashes, and delivering from the rack ties the driver to the cook.

**What changes in the code** (found by reading it, not guessed):
- The run ends at a finish line (`RouteRun.cs`: `Truck.Position.z >= routeLength`) and `GameRun.cs` wins on "every order boxed in the rack at the finish".
- The delivery run replaces both: destinations, a timer that gets time per delivery, and a win when all deliveries are made.
- The driver HUD (`DriverHud`, `Assets/Scripts/UI/`) gains the arrow, distance and delivery counter.

**Scope of this step**: the marker, deliveries, timer and win/lose on top of the city of story 007, and switching `Game.unity` from the straight route to the city. Updating the design record (`design/game-brief.md`) is part of closing this story.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset, never in code.*

**The destination marker**

- [ ] The run is a series of delivery destinations, one active at a time, 6 per run (one per order). Each is a spot on a street of the city, shown in the world as a tall beacon that can be seen over the buildings.
- [ ] The driver's HUD shows where to go: an arrow that always points at the active destination (at the screen edge when it is off screen) and the distance in metres. It is readable at full speed and does not hide the road.
- [ ] The next destination is previewed (dimmed arrow or small icon) so the driver can plan a route, and a delivered one is cleared with a clear visual sign (sound is out of scope).
- [ ] The cook's screen is unchanged apart from the order board showing which delivery is current.

**The timer and the deliveries**

- [ ] A hard timer runs from the start. The first destination gives the starting time; every delivery adds more time for the next one, based on the distance to it at a demanding average speed (about 14 m/s) plus a small margin. Starting values should make the trip feel tight but possible; the exact seconds are tuned by playing.
- [ ] Reaching the active destination (entering its zone while moving slower than 8 m/s) delivers one boxed pizza from the rack and starts the next destination. With no boxed pizza in the rack the zone does nothing and the HUD says so, so the cook has to keep up with the driver.
- [ ] Win: all 6 deliveries made before the timer reaches 0. Lose: the timer reaches 0 first. The end screen says which, and the run can be restarted from it.
- [ ] The timer, the next-destination distance and the delivery count are visible to the driver at all times; the cook sees the time left.

**Cross-cutting**

- [ ] `Game.unity` now plays in the city of story 007 instead of the straight route. The straight route remains available through its test scenes.
- [ ] Two players, split screen, the join screen, the cooking and the kitchen-on-truck physics all still work unchanged.
- [ ] Every new value (number of deliveries, time allowances, average speed, zone size, slow-down speed) lives in a data asset.
- [ ] Every scripted object in a scene is a prefab instance (`.claude/rules/unity-prefabs.md`); destinations and HUD pieces are prefabs and the scene builder creates them only when missing.
- [ ] With the person's yes at close, `design/game-brief.md` is updated: the Features line for the route, and Goal & fail state (a deadline per delivery, delivery from the rack).

---

## Implementation Notes

- **Win/lose**: `RouteRun.cs` (finish line) and `GameRun.cs` (all boxed at the finish) change to the delivery run described above; keep the end screen and its outcomes where they fit (`LostOrdersMissing` may no longer apply).
- **Destinations**: pick spots on streets from the city's data (story 007), spread so the trip between two is long enough to need a route choice; the choice is seeded so a run is repeatable.
- **HUD arrow**: project the destination's world position to the driver's screen; when it is behind or off screen, clamp the arrow to the screen edge. The driver camera is the chase camera in split screen, so use that camera, not the main one.
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- A minimap or full map screen (the arrow and distance are the guidance for now).
- Traffic lights, intersection AI, pedestrians, day and night, more than one district.
- Sound, engine pitch and further slapstick feedback (feature 7 later slice).
- Online play, truck upgrades, a career of districts.
- Changing the cooking, the recipes or the kitchen physics.

---

## Files

- PizzaCoop/Assets/Scripts/City/DeliveryRun.cs, DeliveryTuning.cs (new)
- PizzaCoop/Assets/Data/DeliveryTuning.asset (new)
- PizzaCoop/Assets/Scripts/UI/DeliveryHud.cs (new), EndScreen.cs, OrderBoard.cs
- PizzaCoop/Assets/Scripts/Players/GameRun.cs, JoinScreen.cs, SeatAssignment.cs
- PizzaCoop/Assets/Scripts/Kitchen/Orders.cs, Kitchen.cs
- PizzaCoop/Assets/Editor/DeliveryBuilder.cs (new), GameSceneBuilder.cs
- PizzaCoop/Assets/Prefabs/Beacon.prefab, DeliveryRun.prefab, DeliveryHud.prefab (new), JoinScreen.prefab
- PizzaCoop/Assets/Materials/BeaconBeam.mat (new)
- PizzaCoop/Assets/Scenes/Game.unity (rebuilt)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration + UI + Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-008-destination-marker-and-deliveries/`: the beacon seen over buildings, the HUD arrow and distance (on screen and at the screen edge), the timer and delivery counter, the end screen (win and lose).
- A UI and Visual/Feel sign-off in `production/qa/evidence/story-008-destination-marker-and-deliveries-evidence.md`.
- A playtest note: can you find the destination without stopping, and does the timer feel hard but fair?

**Status**: PARTIAL — `03-join-screen-retry.png` and `04-in-run.png` retained; edge arrow, delivered sign, win and lose screens, the sign-off and the playtest note were not captured (closed anyway by the person, who judged the UI good)

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-007-city-free-driving.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-12-13
**Criteria**: 11/11 passing by the person's answers; the `design/game-brief.md` update done at close
**Deviations**: OUT OF SCOPE — `SeatAssignment.cs` changed so the first device to join takes the COOK seat (the person's request; now listed under `## Files`). Evidence gaps accepted: no retained image of the edge-clamped arrow, the delivered sign, or the win and lose end screens; no Visual/Feel sign-off file; no playtest note; `DeliveryHud.cs` changed after the last capture.
**Test Evidence**: tests waived at qa.level minimal; `production/qa/evidence/story-008-destination-marker-and-deliveries/` (`03-join-screen-retry.png`, `04-in-run.png`)
**Reviewed by**: self, no independent review (engine API check by unity-specialist found no problems)

## Calls beyond the design
- Seed 11, minimum leg 160 m, zone radius 10 m, trip time = distance x 1.3 / 14 m/s + 8 s (`PizzaCoop/Assets/Data/DeliveryTuning.asset`) · kept 2026-12-13
- A delivery takes the last boxed pizza in the rack, not one matched to an order (`Kitchen.TryDeliverFromRack`) · kept 2026-12-13
- Gold 64 px arrow, pink 140 m beacon, red timer at 20 s, "SLOW DOWN!" and "NO PIZZA IN THE RACK!" messages, green "DELIVERED! +Ns" sign with flash, 9 s how-to text (`DeliveryHud.cs`, `Beacon.prefab`) · kept 2026-12-13
- First device to join takes COOK (left card), the second DRIVER (`SeatAssignment.cs`, `JoinScreen.cs`) · kept 2026-12-13

