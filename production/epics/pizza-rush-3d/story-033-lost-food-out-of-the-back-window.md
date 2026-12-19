# Story 033: What gets knocked loose, and lost food out of the back window

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Visual/Feel + Integration
> **Estimate**: S to M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement** (changed by the user on 2026-12-15):
- Turning, drifting and braking never knock anything down. Only obstacles and crashes do.
- A hit knocks loose 25 to 50 % of everything in the kitchen, never all of it.
- Ingredients that are knocked loose fly out of the back window and tumble on the road, right in front of the driver's camera. Boxed pizzas stay in the truck. Pizzas stay too for now: to decide after playing.

**Why**: A full turn at 25 km/h already emptied the counter, so normal driving was punished. Now the cook loses food only when the driver really hits something, and the driver sees it: food tumbling past their camera is funny, and it tells them what it cost.

**The rules**
- "Everything" is each thing on the counter or another surface, in the cook's hands, in the oven and in the rack. Each patty of a pile counts as one. Things already on the floor do not count.
- The share grows with the hit: 25 % at the threshold, 50 % for the hardest. With a single thing in the kitchen, the share is the chance that it goes.
- An obstacle counts from an upward jolt of 2.2 m/s: a pothole from about 55 km/h, a speed bump from about 70. Cones, oil and kerbs never reach it. Every crash counts. One hit counts once per 1.2 s.
- Things on the counter still slide about in turns and a topping can still miss a sliding pizza, but they stop at the edge.
- The cook still stumbles in strong turns, without dropping what they hold.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: transforms and one shared material property block; no physics bodies.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: can start now.

---

## Acceptance Criteria

*Numbers are starting values from the prototype. Each is in a data asset, never in code.*

- [x] **Steering is free.** Turns, handbrake drifts and braking up to 94 km/h knock nothing off the counter, out of the hands, the oven or the rack.
- [x] **A hit knocks 25 to 50 % loose**, once per hit.
- [x] **Ingredients go out of the window**, through the opening, never through a wall. Outside they grow to 2.5 times their size and tumble on the road for 3 s.
- [x] **Boxes stay.** They land on the floor and can be put back in the rack. Pizzas land on the floor and are ruined, as before.
- [x] **It is only a show.** Lost food touches nothing and cannot be picked up.
- [x] **Thrown in the trash is not lost food.** Nothing flies out when the cook uses the trash.
- [x] **One way in for every machine:** `KitchenPhysics.Lose`. The burger grill already uses it.
- [x] **No pile-up.** At most 6 pieces are outside at once; the oldest goes first.
- [x] **Sound.** A splat when it lands on the road. Heard by the user, 2026-12-20.
- [x] **Pause, restart and the end of the run** leave nothing hanging in the air.
- [x] **Playtest.** Does the driver notice? Does 25 to 50 % feel fair? Should pizzas go out of the window too?

---

## Implementation Notes

- The opening is in `KitchenPhysicsTuning` (window centre and half size). A test checks it against the truck model.
- Inside the truck the piece moves in the kitchen's space; once through the window it switches to the world, keeping about 85 % of the truck's speed so it falls behind the truck and not onto the camera.
- The kitchen draws lost food like any other item, so it keeps its colours.
- With Reduce effects on, the food still flies out (it is information) but spins less.
- If story 020 is done first, hang the call on its machine contract.

---

## Out of Scope

- Losing boxes or the cook out of the window.
- Food that other cars drive over, stains on the road, customers reacting.
- A count of lost food on the driver's HUD.

---

## Files

- PizzaCoop/Assets/Scripts/Kitchen/LostFood.cs (new); KitchenPhysics.cs, KitchenPhysicsTuning.cs, Kitchen.cs, CookController.cs
- PizzaCoop/Assets/Data/KitchenPhysicsTuning.asset
- PizzaCoop/Assets/Tests/PlayMode/KitchenKnockTests.cs (new)
- PizzaCoop/Assets/Prototypes/BurgerGrill/ (uses it instead of its own copy)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel + Integration
**Required evidence**: the tests above, the screenshots in `production/qa/evidence/story-033-lost-food-out-of-the-back-window/`, and a playtest note: did the driver notice, and did it make them drive differently?

**Status**: tests pass (8 new play-mode tests), screenshots taken in the burger test scene. Playtest by the user, 2026-12-20: the driver notices, 25 to 50 % feels fair, pizzas stay in the truck.

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`, `production/epics/pizza-rush-3d/story-010-real-models.md` (complete)
- Unlocks: the lost food of 021, 023 and 025

## Calls beyond the design
- The threshold of 2.2 m/s is mine: it keeps a careful speed-bump flip (58 to 70 km/h) free · to tune by playing · 2026-12-15
- Timings and sizes start from the grill prototype's values · to tune by playing · 2026-12-15

- Every call above kept by the user · 2026-12-20

## Completion Notes
**Completed**: 2026-12-20
**Criteria**: 11/11 passing (sound and feel confirmed by the user's play, 2026-12-20)
**Deviations**: advisory: the playtest has no written numbers, only the user's yes
**Test Evidence**: production/qa/evidence/story-033-lost-food-out-of-the-back-window/ (2 pictures) and its sign-off production/qa/evidence/story-033-lost-food-out-of-the-back-window-evidence.md; KitchenKnockTests (waived at qa.level minimal, written anyway)
**Reviewed by**: self, no independent review
