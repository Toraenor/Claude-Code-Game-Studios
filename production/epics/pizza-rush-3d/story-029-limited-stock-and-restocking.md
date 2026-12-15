# Story 029: Limited stock and restocking

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Integration + UI
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **In which shifts?** Everywhere would slow the game down; the guess is late shifts only.
2. **Who chooses what to buy?** The cook knows what is missing, the driver knows the way.
3. **Is unloading fun,** or only one more chore for the cook?
4. **Can a shift be lost for lack of food?** It should never be stuck.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Ingredient bins can run out. The pair must stop at a supplier on the way and load crates.

**Why**: It adds a decision they share: make the detour now, or squeeze in one more delivery?

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- Each bin shows how many portions are left; a nearly empty bin is obvious.
- Suppliers stand at fixed places with their own marker, different from a customer's.
- Stop in the zone for about 3 s and a crate for each missing ingredient lands in the kitchen.
- The cook carries each crate to its bin. Crates slide and can block the way.
- Food that is lost or burnt costs stock too, so bad driving has a price.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] A shift with stock has at least one real "now or later" choice.
- [ ] A pair can always recover from empty bins.
- [ ] The stock can be read without opening anything.
- [ ] The driver can tell a supplier from a customer at a glance, not only by colour.
- [ ] Stock is a setting of a shift; without it, bins are endless as today.

## Implementation Notes

- The zone check of `DeliveryRun` (slow down and stop) can be shared with suppliers.
- A crate is a new kind of loose item in `KitchenPhysics`.

## Out of Scope

- Money, prices, upgrades.
- Choosing suppliers for quality.

## Test Evidence

**Story Type**: Logic + Integration + UI
**Required evidence**: screenshots in `production/qa/evidence/story-029-limited-stock-and-restocking/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md`, `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-020-recipe-steps-and-swappable-machines.md`
- Unlocks: a twist for late shifts
