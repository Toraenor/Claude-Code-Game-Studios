# Story 027: Sliding equipment

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Visual/Feel
> **Estimate**: S to M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Which machines slide?** The guess: bins and the counter, never the oven.
2. **In which shifts?** A whole city, or a twist that comes back here and there?
3. **What does it do to the cook?** Pushed aside, knocked over, or only blocked?
4. ~~Does the food on top travel with it?~~ **Yes** (2026-12-15): steering never makes food fall, so it has to.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Some kitchen equipment stands on rails and slides from one side to the other in sharp turns.

**Why**: It can be a nuisance, or a tool: the driver can swerve on purpose to bring a machine to the cook.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- A sliding machine has a rail with two stops and locks at each end.
- A turn stronger than its grip sends it to the other side; gentle driving never moves it.
- It gives a visible wobble just before it lets go.
- It pushes the cook out of its way without hurting them.
- Food standing on it rides along and never falls off, however hard the stop. Only an obstacle or a crash knocks it loose (story 033).

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] Any machine of story 020 can be put on a rail, by data, without code for each one.
- [ ] Nothing needed for an order can end up out of reach.
- [ ] Sliding across never makes the food on top fall.
- [ ] The cook is never trapped or pushed through a wall.
- [ ] A driver can send a machine across on purpose, reliably, after a little practice.
- [ ] Rails are visible, so the cook knows what may move.

## Implementation Notes

- `Kitchen.PushOut` and `KitchenPhysics` read each station's footprint when they need it, so moving stations may mostly work already. Check items resting on top.
- A quick version with one sliding bin is enough to answer whether it is fun.

## Out of Scope

- Machines rolling freely, or falling out of the truck.

## Test Evidence

**Story Type**: Logic + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-027-sliding-equipment/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-020-recipe-steps-and-swappable-machines.md`, `production/epics/pizza-rush-3d/story-033-lost-food-out-of-the-back-window.md`
- Unlocks: a twist any city can use
