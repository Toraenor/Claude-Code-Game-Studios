# Story 035: The cook throws things at chasers

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Integration + Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-19

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **What can be thrown?** Anything loose in the kitchen, or only ruined food (burnt pizzas, food from the floor)?
2. **Does a throw cost the kitchen something?** Throwing good ingredients means another trip to the bins; throwing a boxed pizza should probably be refused.
3. **How does the cook aim?** Straight out of the window (the driver lines the chaser up), or a short aim with the stick?
4. **What does a hit do?** Slow the chaser, spin it out, or send it home for a while.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: When a chaser follows the truck (a rival van from story 034, the police of story 036 if it applies there), the cook can take something to the back window and throw it at the chaser.

**Why**: Story 034 gives the driver a threat on the road. Without this, the cook only hears about it. Throwing gives the cook a part in the chase, and it needs the driver's help to line the chaser up: one more reason to talk.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- A chaser behind the truck shows in the cook's view, through the back window, and is named on the cook's prompt ("Van behind!").
- Standing at the back window holding something, the cook's act button throws it out ("Throw it!").
- Burnt or ruined food is free ammunition; good ingredients cost a trip to the bins; boxed pizzas cannot be thrown.
- A hit slows or spins the chaser for a few seconds. A miss lands on the road like lost food (story 033).

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] The cook can throw something out of the back window at a chaser, and a hit visibly slows it.
- [ ] The cook sees that a chaser is behind, without asking the driver.
- [ ] Throwing is a short trip to the back window, never a reason to stop cooking for long.
- [ ] A boxed pizza is never thrown by mistake.

## Implementation Notes

- Throwing reuses the back-window exit of story 033 (`LostFood`, `KitchenPhysicsTuning.windowCentre`), with a new "Throw" action in `Kitchen.Plan` when the cook stands at the window holding something.
- The chaser's position behind the truck decides a hit: a cone behind the window, no physics needed.

## Out of Scope

- Throwing at customers, traffic or the police (see story 036).
- Weapons or upgrades.

## Test Evidence

**Story Type**: Logic + Integration + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-035-cook-throws-at-chasers/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-034-keep-the-truck-moving.md` (the chasers), `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md` (the back window)
- Unlocks: nothing yet

## Calls beyond the design
- User, 2026-12-19: the cook throws things out of the back window at chasers; split from story 034 into its own story
