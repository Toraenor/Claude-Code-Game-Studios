# Story 005: The kitchen rides the truck + win/lose

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-12

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 3` — A kitchen that rides the truck: real inertia from braking, steering, bumps, jumps and crashes on the cook, ingredients and pizzas (plus the brief's Goal & fail state)

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From the brief's Hooks, Feature 3, Challenge and Goal & fail state, with the reference build's values:*

- [ ] Each physics step, the truck's change of velocity in its own frame (story 001) is applied, reversed and scaled by inertia 1.3, to the cook, loose ingredients and pizzas: braking throws them forward, accelerating backward, turning right throws them left.
- [ ] Gentle driving leaves things in place: an item resting on the counter stays put below a 6 m/s² push and slides above it (floor: 8 m/s²), with sliding friction slowing it.
- [ ] Vertical jolts (potholes, speed bumps, ramp landings) bounce items (rebound 0.6) under floaty kitchen gravity (14 m/s²); a pizza that touches the floor is ruined.
- [ ] The cook shrugs off pushes below 9 m/s², stumbles above 45 m/s² (loses control briefly), and drops what they hold above 70 m/s² or on a vertical jolt above 5 m/s.
- [ ] A big crash or landing throws a baking pizza off the oven and knocks a box out of the delivery rack; that order shows as "on the floor" until the box is put back.
- [ ] A topping added to a pizza sliding faster than 0.6 m/s misses.
- [ ] The driver's HUD shows a kitchen-sway gauge: what the cook is feeling now, and whether it's past the counter's grip.
- [ ] Win: crossing the finish before the deadline with all 6 orders boxed in the rack. Lose: crossing with orders missing, or the deadline running out. An end screen says which, and the run can be restarted.
- [ ] Every inertia, grip, jolt and threshold value lives in a data asset.

---

## Implementation Notes

- Reference: `kitchenStep()`, `spillRack()`, `ejectOven()` and `finish()` in `prototypes/pizza-rush-2/index.html`.
- Simulate the kitchen in the truck's local frame (not with world-space rigidbodies riding a moving truck), as the reference does: it keeps the motion readable and tunable.
- Check physics APIs against `docs/engine-reference/unity/` (6.7 is past the model's training data).

---

## Out of Scope

- Feature 7 (later slice): squash and stretch, splats, screen shake, sound and engine pitch.
- Feature 6: horn and shout signals. Feature 8: per-player stats and stars on the end screen.

---

## Files

- PizzaCoop/Assets/Scripts/Kitchen/KitchenPhysics.cs
- PizzaCoop/Assets/Scripts/Kitchen/KitchenPhysicsTuning.cs
- PizzaCoop/Assets/Data/KitchenPhysicsTuning.asset
- PizzaCoop/Assets/Scripts/UI/KitchenSwayGauge.cs
- PizzaCoop/Assets/Scripts/UI/EndScreen.cs
- PizzaCoop/Assets/Scripts/Kitchen/Kitchen.cs
- PizzaCoop/Assets/Scripts/Kitchen/CookController.cs
- PizzaCoop/Assets/Scripts/Kitchen/Orders.cs
- PizzaCoop/Assets/Scripts/Players/GameRun.cs
- PizzaCoop/Assets/Scripts/UI/OrderBoard.cs
- PizzaCoop/Assets/Editor/KitchenSceneBuilder.cs
- PizzaCoop/Assets/Editor/GameSceneBuilder.cs
- PizzaCoop/Assets/Prefabs/Kitchen.prefab
- PizzaCoop/Assets/Prefabs/KitchenSwayGauge.prefab
- PizzaCoop/Assets/Prefabs/EndScreen.prefab
- PizzaCoop/Assets/Scenes/Game.unity

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: waived at `qa.level: minimal` (advisory); a playtest note is welcome.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`, `production/epics/pizza-rush-3d/story-002-route-and-obstacles.md`, `production/epics/pizza-rush-3d/story-003-cooking-in-the-truck-kitchen.md`, `production/epics/pizza-rush-3d/story-004-two-players-split-screen.md`
- Unlocks: None (completes the first slice)

---

## Completion Notes
**Completed**: 2026-12-12
**Criteria**: 9/9 passing (AC-1 to AC-8 confirmed by the person after playing; AC-9 by the data asset)
**Deviations**: Win/lose is in `GameRun.cs`, not a new `Game/RunState.cs`; four numeric tolerances are named constants in `KitchenPhysics.cs`; engine-check nits left open (`Kitchen.Physics` hides `UnityEngine.Physics`; `KitchenSceneBuilder` resaves `Kitchen.prefab` every run; `EndScreen.Show` null risk if disabled in Awake; gauge restyles every frame; item visuals not interpolated)
**Test Evidence**: waived at qa.level minimal; screenshots in `production/qa/evidence/story-005-kitchen-rides-truck/`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Win needs every box standing in the rack; timeout always loses; win/lose in `GameRun.cs` · kept 2026-12-12
- Loose items replace the counter list, any can be picked up, no Drop action; ruined pizzas removed and not counted; topping also misses above 0.03 m (`Kitchen.cs`, `KitchenPhysics.cs`) · kept 2026-12-12
- Cook values: stumble 0.6 s, slide 6, bounce 0.2, rebound 0.35 above 1.2 m/s, half of an above-grip push; acts only when grounded and not stumbling; locked at run end; seed 1; jolt thresholds per 0.02 s step (`KitchenPhysicsTuning.asset`, `CookController.cs`) · kept 2026-12-12
- Messages "A box fell out!", "It flew off the oven!", "Pizza on the floor!", "Whoa-oa!", "Whoa!", "Missed! It was sliding"; ON THE FLOOR in red (`OrderBoard.cs`); sway gauge prefab full at 45, grip mark 6, green/amber/red, 360x20 px 64 px up (`KitchenSwayGauge.cs`) · kept 2026-12-12
- End screen titles, reasons and hint; restart on lobby Start after 1.5 s back to the join screen; spilled items land on the side the tuning's velocity sign gives (`EndScreen.cs`, `KitchenPhysics.cs`) · kept 2026-12-12
