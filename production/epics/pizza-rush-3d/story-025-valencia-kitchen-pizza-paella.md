# Story 025: Valencia kitchen: the pizza paella

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Visual/Feel
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **What makes it a pizza?** The guess is a crust that takes a ladle of paella from the pan. Is there a funnier way?
2. **One pan for several orders?** It is new and shared, but spilling it costs much more.
3. **Is a good rhythm of turns fun to drive,** or only tiring? This needs a small prototype, like the grill.
4. **Can the cook stir by hand** as a slow fallback? Every other machine has one.
5. **What stops the driver from swerving all the time?** Turns no longer spill the pan (story 033), so stirring too much costs nothing by itself. Is the risk of hitting something enough, or does too much stirring need its own price, such as mushy rice?

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Valencia serves pizza paella: rice cooked in one giant pan, stirred by the truck's turns, then served on a pizza crust.

**Why**: The driver stirs the pan. Too calm and it burns. Swerving stirs it, but the wilder the driving, the easier it is to hit something, and that spills it: the pair looks for a rhythm instead of one right moment.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- The pan stands in the middle of the kitchen and holds 4 servings.
- The rice cooks in about 40 s if it is stirred. Turns stir it, in either direction.
- About 8 s without a turn and the bottom starts to burn.
- A hard turn makes the rice slosh, but never spills it. Only an obstacle or a crash does, as story 033 says: 25 to 50 % of the servings (1 or 2 of 4) fly out of the back window.
- Stirring by hand works, slowly, and keeps the cook at the pan.
- Variants, to choose from: seafood, chicken, vegetable, "everything".

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] The pan is a machine of story 020.
- [ ] The cook can read the state of the pan at a glance: needs stirring, good, burnt.
- [ ] Normal city driving stirs the rice about half of the time it needs; the rest takes talking.
- [ ] Turning never spills rice. One hit never costs more than half of the pan.
- [ ] 3 or 4 variants can be ordered, cooked, boxed and delivered.
- [ ] Valencia has its shifts in the tour, with their star numbers.

## Implementation Notes

- The pan fills the middle of the floor: check that the cook can still walk around it and that the camera sees everything.
- Use the sideways push that `KitchenPhysics` already computes. Show the rice as one moving surface, not grains.

## Out of Scope

- The look of Valencia and the fireworks (story 026).

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-025-valencia-kitchen-pizza-paella/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-020-recipe-steps-and-swappable-machines.md`, `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md`
- Unlocks: None (026 can be built before or after)
