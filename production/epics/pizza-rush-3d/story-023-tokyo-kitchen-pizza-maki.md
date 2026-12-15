# Story 023: Tokyo kitchen: the pizza maki

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Visual/Feel
> **Estimate**: M to L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Is rolling before or after baking?** Before is simpler to show; after is funnier, with hot cheese.
2. **What happens to a crooked roll?** Is it ruined, worth less, or can it be fixed?
3. **How many slices may be lost** before the order no longer counts?
4. **Are straight roads easy to find** in a city of narrow streets? This must be tried before the models are made.
5. **Prototype first?** Like the grill, this machine is risky enough to test in a small scene.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Tokyo serves pizza maki: a pizza rolled up and cut into slices. Rolling needs a steady truck, and braking sends the slices rolling.

**Why**: New York asks the driver for bumps. Tokyo asks for the opposite, a straight and gentle road, so the same pair has to drive differently.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- Build the pizza flat on the rolling mat, then hold Act for about 3 s to roll it.
- While rolling, a sideways push stops the progress, and a strong one makes the roll crooked.
- Bake the roll, then cut it into 6 slices on the cutting board (built in story 020).
- Braking hard sends loose slices rolling along the counter; they stop at its edge and the cook gathers them. Only an obstacle or a crash makes them leave it (story 033).
- A slice that is lost for good flies out of the back window (story 033).
- Variants, to choose from: cheese, pepperoni, mushroom, and a long "dragon" roll.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] The mat is a machine of story 020 and the cutting board is reused.
- [ ] On a straight road a roll always works; in a hard turn it clearly does not, and the cook sees why.
- [ ] Both players feel the link: the cook asks for calm, the driver can give it.
- [ ] The cook can always finish an order, only slower.
- [ ] 3 or 4 variants can be ordered, cooked, boxed and delivered.
- [ ] Tokyo has its shifts in the tour, with their star numbers.

## Implementation Notes

- Rolling slices need a simple rolling motion in `KitchenPhysics`, which only slides things today.
- Keep the number of separate slices low, and do not simulate rice grains.
- The board slices one ingredient at a time today: cutting a whole roll into 6 pieces is a small extension.

## Out of Scope

- The look of Tokyo and the rain (story 024).

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-023-tokyo-kitchen-pizza-maki/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-020-recipe-steps-and-swappable-machines.md`, `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md`
- Unlocks: None (024 can be built before or after)
