# Story 021: New York kitchen: the pizza burger

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. ~~Is the flip fun?~~ **Yes** (2026-12-15, prototype `PizzaCoop/Assets/Prototypes/BurgerGrill/`). The crate and the pile below were added after that and still need a playtest.
2. **Is the pizza the bun?** The idea: two small pizzas around a grilled patty, so it is still a pizza. The prototype only puts a patty on a normal pizza.
3. **Are bumps close enough?** The test city has 19. Is one ever too far away when the patties are ready?
4. **Is flipping by hand slow enough?** If the cook mostly flips by hand, the driver is not needed.
5. ~~Should the stack topple in sharp turns?~~ **No** (2026-12-15): steering never knocks anything down, only obstacles and crashes do (story 033).

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: New York serves pizza burgers. The patties cook on a grill, and the driver flips them by hitting speed bumps.

**Why**: It is the first machine where the driver cooks too: the cook needs a bump now, and only the driver can give it.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- Raw patties come from a crate, one per press, up to 4 carried as a pile.
- Grill: 4 patties at a time. One press puts the whole pile down, so they cook in step and one bump flips them all. Each side cooks in 6 s and burns at 15 s.
- Cooked patties come off together as a pile, with about 25 s to do it before they burn. Each press next to a pizza uses one.
- The pile can rest on the counter: it never burns there. An obstacle or a crash takes patties off it, in the hands or on the counter, as story 033 says. Steering never does.
- A bump throws the patties up and they land on the other side. Measured with the real truck: nothing flips up to 50 km/h, all flip between 58 and 97, 1 of 4 is lost at 108, 2 at 122, never more than half.
- A bump at the wrong moment flips them back too early.
- By hand: one patty at a time, 1.3 s, and the cook cannot move meanwhile.
- Lost patties fly out of the back window (story 033).
- Assembly on the counter: bottom pizza, filling, patty, top pizza, then box. The finished burger is a tall stack: only an obstacle or a crash topples it.
- Variants, to choose from: classic (cheese), double patty, mushroom, no sauce.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] The grill is a machine of story 020, with no shortcut into private code.
- [ ] Bumps flip, miss or throw the patties depending on speed, as measured above.
- [ ] Patties go from the crate to the grill to the pizza as described above, and a resting pile never burns.
- [ ] The pizza burger looks like a pizza and a burger at first glance.
- [ ] 3 or 4 variants can be ordered, cooked, boxed and delivered.
- [ ] The cook can always finish an order without a bump, only slower.
- [ ] The cook sees when a side is ready. Nothing on screen tells the driver: telling them is the game.
- [ ] New York has its shifts in the tour, with their star numbers.
- [ ] The prototype folder and its scene are deleted.

## Implementation Notes

- Rewrite, do not move, the prototype code. Its tuning values and its tests are the useful part.
- Prompts say only what the button does.
- The first shift can be played on the current map until story 022 gives New York its own look.

## Out of Scope

- The look of New York and its roads (story 022).
- The blackout (story 028).

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-021-new-york-kitchen-pizza-burger/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-017-expansion-brainstorm.md`, `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-020-recipe-steps-and-swappable-machines.md`, `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md`
- Unlocks: the checkpoint "is it fun to replay?", together with 022
