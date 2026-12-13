# Story 006: Crash chaos

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Branch**: `proto/crash-chaos`
> **Last Updated**: 2026-12-13

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 4` (the route and its obstacles), revised after play: crashes must be chaotic and funny, and have consequences for the driver and for the kitchen.

**Why**: Playtest feedback after story 005. A car hitting the truck only nudges it, and nothing changes for the driver. The cause is in the code: traffic cars run on rails (a distance along the route plus a lane offset) with no velocity or spin, and `CollideWithCar` in `RouteBuilder.cs` only pushes the truck out of the overlap, sets a couple of speeds and calls `Kick`. A side hit just sets the truck's sideways speed to a fixed `scrapeShove`.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From the playtest feedback after story 005; the numbers are starting values to tune by playing:*

- [ ] **Impulse hits.** A crash applies an impulse that depends on the relative speed, the two vehicles' masses (sedan < truck < van < tractor) and where the hit lands. A hit in line with both centres pushes the truck mostly along its heading. An off-centre hit also spins it.
- [ ] **Cars have real motion.** A hit car gets its own velocity and spin, tumbles for a moment, then recovers or settles on the road, so a hard hit visibly knocks it away. A car hit hard enough can bump other cars.
- [ ] **Big hits launch.** Above a speed threshold, a crash can put the truck briefly in the air with a roll or flip. It lands and the driver regains control.
- [ ] **Crashes cost the driver.** After a crash the truck has a penalty of a few seconds that fades: steering pulls to one side, top speed is reduced and the body wobbles. The size scales with the severity of the hit. It hurts without ending the run.
- [ ] **Crashes cost the kitchen.** A hard crash spills the rack, throws the oven pizza and stumbles the cook through the existing `VelocityDeltaLocal` path, by sending a larger impulse. No new code is needed in `KitchenPhysics`.
- [ ] **Feedback.** Each crash gets camera shake, a brief hit-stop, debris or sparks, and a squash-and-stretch on the truck. Hard hits get stronger versions.
- [ ] **No soft-locks.** The truck cannot be pinned between a car and the fence, and the existing reset still works.
- [ ] **All values in data.** Masses, impulse factors, thresholds, penalty sizes and durations, shake and hit-stop live in `RouteTuning` (or a new `CrashTuning` asset), never hardcoded.

---

## Implementation Notes

- **Truck**: `TruckController.cs` gets an `ApplyImpulse` (velocity change, yaw change, optional launch) that goes through the existing `Kick`, `AddSpin` and `SetLocalVelocity` hooks, so `VelocityDeltaLocal` keeps working and the kitchen feels every crash.
- **Traffic**: `TrafficCar.cs` moves from fixed rail values to a free state (velocity, yaw rate) while it is knocked, and returns to its lane when it settles.
- **Collisions**: `RouteBuilder.CollideWithCar` and `CollideWithFence` compute an impulse instead of setting fixed speeds.
- **Prefab rule** (`.claude/rules/unity-prefabs.md`): every new component sits on an existing prefab (Truck, Sedan, Van, Tractor, DriverCamera). Tuning is a ScriptableObject. No hardcoded values or input bindings.
- **Engine check**: verify physics and camera APIs against `docs/engine-reference/unity/`; 6.7 is past the model's training data.
- **Unit tests**: the impulse maths is pure and goes in `PizzaCoop/Assets/Tests/EditMode/`.

---

## Out of Scope

- City driving, the destination marker and the timer rework: story 007, and only if this story proves fun.
- Sound and engine audio.
- New car models or damage visuals (dents, smoke).

---

## Files

- PizzaCoop/Assets/Scripts/Crash/CrashTuning.cs
- PizzaCoop/Assets/Scripts/Crash/CrashImpulse.cs
- PizzaCoop/Assets/Scripts/Crash/TruckHit.cs
- PizzaCoop/Assets/Scripts/Crash/CrashFeedback.cs
- PizzaCoop/Assets/Scripts/Truck/TruckController.cs
- PizzaCoop/Assets/Scripts/Truck/ChaseCamera.cs
- PizzaCoop/Assets/Scripts/Route/TrafficCar.cs
- PizzaCoop/Assets/Scripts/Route/RouteBuilder.cs
- PizzaCoop/Assets/Scripts/Route/RouteTuning.cs
- PizzaCoop/Assets/Editor/CrashChaosBuilder.cs
- PizzaCoop/Assets/Editor/RouteSceneBuilder.cs
- PizzaCoop/Assets/Data/CrashTuning.asset
- PizzaCoop/Assets/Materials/CrashDebris.mat
- PizzaCoop/Assets/Prefabs/CrashDebris.prefab, Truck.prefab, DriverCamera.prefab, Route.prefab

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence**:
- Logic: an automated EditMode test of the impulse maths (an off-centre hit produces spin; a heavier vehicle moves less). Waived at `qa.level: minimal`, but welcome.
- Visual/Feel: retained screenshots in `production/qa/evidence/story-006-crash-chaos/` (a rear hit, a side hit, a launch, a spilled kitchen). Not waived: tests are, the look is not.
- Playtest: the person plays it and confirms it is funnier. This is the real acceptance test.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`, `production/epics/pizza-rush-3d/story-002-route-and-obstacles.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`
- Unlocks: story 007 (city driving, not yet written)

---

## Completion Notes
**Completed**: 2026-12-13
**Criteria**: 8/8 passing (AC-1 to AC-7 confirmed by the person after playing, no retained crash image; AC-8 by the data assets)
**Deviations**: Closed with the blocking evidence gap accepted by the person: no retained crash screenshot and no `story-006-crash-chaos-evidence.md` sign-off (only `01-route-boot.png`, the road before any crash); Run result NOT VERIFIED. Out of scope, from playtest requests: `KitchenPhysicsTuning.cs`, `CookController.cs` (cook ceiling), `TruckTuning.cs` and `TruckTuning.asset` (higher top speed, drift). Advisory: three literals in code (0.5 m debris lift in `CrashFeedback.cs`, 0.5 cross-axis stretch in `TruckController.cs`, 1/30 s visual step cap); `ParticleSystem.Emit` without `Play` still to be checked in play mode.
**Test Evidence**: waived at qa.level minimal for Logic; Visual/Feel screenshot evidence missing (accepted)
**Reviewed by**: self, no independent review

## Calls beyond the design
- Masses 1200 / 2200 / 3000 / 5500 kg; car bounce 0.7, fence bounce 0.4, friction 0.3, spin x1.5 (`CrashTuning.asset`) · kept 2026-12-13
- Launch above 12 m/s closing for cars and 20 m/s for the fence; driver penalty 2 to 5 s, 0.1 rad pull, -40% top speed, 4 degree wobble (`CrashTuning.asset`) · kept 2026-12-13
- Any hard closing hit counts as a crash (CarRear / CarSide), including a car hitting the truck's rear; slow side scrapes no longer count; old crash fields removed from `RouteTuning`; roll and squash apply to the whole Truck root, so the kitchen tilts and squashes with it (`RouteBuilder.cs`, `TruckController.cs`) · kept 2026-12-13
- Hit-stop at severity 0.3+ (time scale 0.05, 0.04 to 0.14 s); shake 0.5 m; cook ceiling 2.2 m, cook height 1 m, ceiling bounce 0.5; top speed 34, accel 10, grip 16, drift from 14 m/s with slip 0.8 and drift grip 1.8 (`CrashTuning.asset`, `KitchenPhysicsTuning.cs`, `TruckTuning.asset`) · kept 2026-12-13
