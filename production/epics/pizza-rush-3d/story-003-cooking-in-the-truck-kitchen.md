# Story 003: Cooking in the truck kitchen

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-12

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 5` — Cooking: dough, sauce, cheese, pepperoni, mushrooms; counter, oven that cooks and burns, trash, delivery rack; 6 orders across 4 recipes

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From the brief's Feature 5, Core loop and Goal & fail state, with the reference build's values:*

- [ ] The truck's box holds a kitchen: 5 ingredient bins (dough, sauce, cheese, pepperoni, mushrooms), a counter, an oven, a trash can and a 6-slot delivery rack, laid out as the reference build.
- [ ] The cook walks the kitchen (WASD or left stick) and can't walk through stations or walls; one act button does the contextual action: take from a bin, roll dough on the counter into a base, add a topping to a base on the counter (each topping once), pick up or put down a pizza, bake it, take it off the oven, box it in the rack, throw something away.
- [ ] A prompt over the cook shows what the act button will do right now.
- [ ] The oven bakes a pizza in 6 s and burns it at 13 s, with a visible progress and a clear ready / burnt state.
- [ ] Six orders are fixed at the start from 4 recipes (Margherita, Pepperoni, Funghi, Bianca), each recipe at least once, shown on an order board.
- [ ] Boxing in the rack: a raw or burnt pizza is refused; a pizza that matches an order still to do fills that order (shown as boxed); a pizza nobody ordered is refused.
- [ ] Trashing a boxed pizza puts its order back to "to do".
- [ ] The kitchen can be played with the truck standing still (no driving needed to test this loop).
- [ ] Bake and burn times and the order count live in a data asset.

---

## Implementation Notes

- Reference: `plan()`, `boxIt()` and the oven code in `prototypes/pizza-rush-2/index.html`; the kitchen layout constants (`BINS`, `OVEN`, `COUNTER`, `RACK`, `TRASH`) give positions in truck-local metres.
- Build the kitchen as a child of the truck body so story 005 can move it with the truck.
- Keep the order and recipe logic in plain C# classes, apart from MonoBehaviours, so it can be tested in Edit Mode if tests are raised later.

---

## Out of Scope

- Story 005: items sliding, bouncing, spilling and the cook stumbling from the truck's motion.
- Story 004: the cook's own split-screen camera and seat.
- Feature 7 (later slice): squash and stretch, splats, sound effects.

---

## Files

- PizzaCoop/Assets/Scripts/Kitchen/Orders.cs (recipes, order list, matching)
- PizzaCoop/Assets/Scripts/Kitchen/PizzaItem.cs (KitchenItem, OvenSlot)
- PizzaCoop/Assets/Scripts/Kitchen/KitchenTuning.cs + PizzaCoop/Assets/Data/KitchenTuning.asset
- PizzaCoop/Assets/Scripts/Kitchen/Kitchen.cs (kitchen state, act-button plan, item visuals)
- PizzaCoop/Assets/Scripts/Kitchen/KitchenStation.cs (Bin, Counter, Oven, Trash, Rack)
- PizzaCoop/Assets/Scripts/Kitchen/CookController.cs
- PizzaCoop/Assets/Scripts/UI/OrderBoard.cs
- PizzaCoop/Assets/Scripts/UI/CookPrompt.cs
- PizzaCoop/Assets/Scripts/ScreenshotOnArg.cs (modified: --scene without --screenshot)
- PizzaCoop/Assets/Input/PizzaRushControls.inputactions (modified: Cook map, Move and Act)
- PizzaCoop/Assets/Editor/KitchenSceneBuilder.cs
- PizzaCoop/Assets/Prefabs/Kitchen.prefab, Cook.prefab, KitchenIngredient.prefab, KitchenPizza.prefab, KitchenBox.prefab, KitchenTestTruck.prefab, OrderBoard.prefab, CookPrompt.prefab (generated)
- PizzaCoop/Assets/Scenes/KitchenTest.unity (generated) + PizzaCoop/ProjectSettings/EditorBuildSettings.asset (modified)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: waived at `qa.level: minimal` (advisory).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None (a stationary truck body is enough)
- Unlocks: `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`

---

## Completion Notes
**Completed**: 2026-12-12
**Criteria**: 9/9 passing (AC-2, AC-3, AC-4, AC-6 and AC-7 on the person's playtest answer; no retained image of the behaviour)
**Deviations**: Advisory: per-frame allocations in Kitchen.SyncVisuals and Kitchen.Plan, and per-item colour tinting that skips the SRP Batcher (engine check). Out of scope: ProjectSettings/GraphicsSettings.asset and QualitySettings.asset changed by batchmode Unity runs (to review before commit); generated Assets/Materials/*.mat not in `## Files`. Information: gamepad left stick is bound to both Driver/Steer and Cook/Move, so story 004 needs one device per player.
**Test Evidence**: waived at qa.level minimal
**Reviewed by**: self, no independent review

## Calls beyond the design
- Orders drawn with seed 1, so the board is the same every run (`Assets/Data/KitchenTuning.asset`, orderSeed) · kept 2026-12-12
- Act is on E, Space and gamepad South (Cook map, `Assets/Input/PizzaRushControls.inputactions`) · kept 2026-12-12
- The cook can take a box back out of the rack; its order stays boxed while carried (`Kitchen.cs`, Plan) · kept 2026-12-12
- No dropping things on the floor; a held ingredient can go back into its own bin (`Kitchen.cs`) · kept 2026-12-12
- Hint prompts ("Carry it to the counter", "Take the dough to the counter", "Put it on a pizza on the counter", "Take it to the rack or the trash") and the "The rack is full" message (`Kitchen.cs`) · kept 2026-12-12
- Oven bar fills to the bake time, then drains from ready to burnt while its colour goes green, orange, black; burnt is a full black bar (`KitchenStation.cs`, `_warningColor`) · kept 2026-12-12
- Fixed camera above and behind an open-backed test truck; placeholder models and colours (`KitchenSceneBuilder.cs`) · kept 2026-12-12
