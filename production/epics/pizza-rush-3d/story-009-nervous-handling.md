# Story 009: Nervous handling

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-13

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 2` (driving) and `feature 3` (the kitchen rides the truck), revised after play: the truck should be nervous and fun to throw around, and how it is driven should be what the cook suffers from.

**Why**: Story 001's handling is stable but calm. The game is funniest when the driver's choices land on the cook: every flick, boost and slam is something the cook has to react to. The reference for the feel is the arcade, loose, twitchy driving of Deadline Delivery (Steam), pushed further toward nervousness and toward consequences for the kitchen.

**Sequencing**: do this after story 007. Both stories edit `TruckController.cs` and the road surface it uses; 007 replaces the one-dimensional `IRoadSurface`.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*Numbers are starting values to tune by playing. Each is in a data asset (`HandlingTuning`), never in code. The story-001 values are kept as a "Calm" profile for A/B comparison.*

- [ ] **Twitchy steering.** The truck turns in fast, with a short steering lag and a small overshoot. The body rolls on corners. Steering is sharper at low speed and still touchy at high speed. It feels like it could get away from the driver, but is never uncontrollable.
- [ ] **Handbrake flick.** A button kicks the rear out. The truck holds a drift angle and the driver can counter-steer. Releasing the button snaps the truck straight with a lateral whip. Drifting on sidewalks or oil is allowed.
- [ ] **Rush meter (risk and reward).** Drifting, near misses and clean landings fill a meter. Spending it gives an oven-turbo boost with a big acceleration kick. A crash empties part of it.
- [ ] **Weight and brake.** Slamming the brake dips the nose and throws the truck's load forward. Tapping the brake lets the driver pitch the truck into a corner.
- [ ] **The cook feels the driving.** Boost start, drift entry, the drift snap-back and brake slams each send a scaled impulse through the existing `VelocityDeltaLocal` path, each with its own factor in the tuning asset. The cook stumbles, slides and drops things more than before. Smooth driving gives the cook calm; nervous driving does not.
- [ ] **Air and landings.** Light air control: the driver can tilt in the air. A flat landing counts as clean and fills the Rush meter. A bad landing gives the story-006 crash penalty.
- [ ] **Nothing from earlier stories breaks.** Crash impulses, the penalty, oil, ramps and reset work as before. `Game.unity` and `DrivingTest` still run. Swapping to the Calm profile restores story 001's feel.
- [ ] **Data and prefabs.** Every value is in `HandlingTuning`. Input bindings are in the existing input actions asset. Scripts sit on the Truck prefab (`.claude/rules/unity-prefabs.md`).

---

## Implementation Notes

- Extend `TruckController.cs` and `TruckTuning.cs` (or move the values into a new `HandlingTuning` with a Calm and a Nervous profile). Handbrake, drift and boost go through the existing `Kick`, `AddSpin` and `SetLocalVelocity` hooks so `VelocityDeltaLocal` keeps feeding the kitchen.
- The Rush meter is a small component on the Truck prefab; the HUD shows it (`DriverHud`).
- Check Unity APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).
- Play it before moving on: this story is done when it is funny rather than frustrating for both players.

---

## Out of Scope

- A driver-to-cook warning button ("heads-up call"): considered and left out.
- Sound and engine pitch, new truck models, damage visuals.
- The cook's own inputs and recipes.
- Traffic AI changes.

---

## Files

- PizzaCoop/Assets/Scripts/Truck/HandlingTuning.cs (new), RushMeter.cs (new), TruckController.cs
- PizzaCoop/Assets/Scripts/UI/DriverHud.cs (Rush bar), Players/JoinScreen.cs (hint line)
- PizzaCoop/Assets/Scripts/Route/TrafficCar.cs, Route/Hazards/Hazard.cs (near-miss registration)
- PizzaCoop/Assets/Editor/HandlingBuilder.cs (new)
- PizzaCoop/Assets/Data/HandlingTuning.asset (new)
- PizzaCoop/Assets/Input/PizzaRushControls.inputactions (Handbrake, Boost)
- PizzaCoop/Assets/Prefabs/Truck.prefab, JoinScreen.prefab

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look is not):
- Retained screenshots in `production/qa/evidence/story-009-nervous-handling/`: a drift, a boost, the cook mid-stumble.
- A Visual/Feel sign-off in `production/qa/evidence/story-009-nervous-handling-evidence.md`.
- A playtest note: is it funny rather than frustrating for both players?

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`, `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-006-crash-chaos.md`
- Should follow: `production/epics/pizza-rush-3d/story-007-city-free-driving.md` (shared files)
- Unlocks: none

## Completion Notes
**Completed**: 2026-12-13 (closed with the gaps below accepted by the person)
**Criteria**: 8 of 8 passing on the person's word (after playtest fixes: boost start level and fill, early prop collisions, softer crashes, Rush bar moved, brake drift, drift exit)
**Deviations**: Accepted gaps: no retained screenshot of a drift, a boost or the cook stumbling (the four captures show the join screen only and predate the playtest fixes); no Visual/Feel sign-off (`production/qa/evidence/story-009-nervous-handling-evidence.md`); no playtest note. Run result: NOT VERIFIED. Out of scope: playtest fixes also touched files listed by story 007 and others (RushHud, CrashTuning, CityBuilder, CityLayout, CityTuning, RouteBuilder, ChaseCamera, TruckTuning).
**Test Evidence**: waived at qa.level minimal (images required, missing as above)
**Reviewed by**: self, no independent review

## Calls beyond the design
- Keys and boost: handbrake R-Shift / LB, boost R-Ctrl / RB; hold-to-burn, starts at Rush 0.15, drains 0.35/s, accel 32, top speed x1.5, meter starts at 0.5 (`HandlingTuning`, `PizzaRushControls.inputactions`) · kept 2026-12-13
- Drift and Rush: brake drift enters above 12 m/s steering past 0.6 at 0.35 rad, holds only while braking, grip recovers in about 0.1 s; Rush fills 0.3/s drifting, 0.25 per near miss, 0.4 per clean landing (`HandlingTuning`) · kept 2026-12-13
- Cook, crashes and UI: cook impulses boost 5 / handbrake entry 2.5 / snap-back 3.0 / slam 4.0 / brake-drift entry 1.5 m/s; crash roll only above 32 m/s, crash spin capped at 1.2 rad/s; vertical Rush bar at the left of the driver's half; Calm profile via `useCalm`; old steering fields in `TruckTuning` unused (`HandlingTuning`, `CrashTuning`, `RushBarView`) · kept 2026-12-13
