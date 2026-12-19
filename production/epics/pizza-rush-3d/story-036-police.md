# Story 036: Police

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Logic + Integration + Visual/Feel
> **Estimate**: M-L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-19

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Parking warden, speed chases, or both?** The warden punishes waiting; the chase punishes reckless driving. They push in opposite directions.
2. **What does being caught cost?** A ticket in points, or the truck held for a few seconds. Never the end of the shift.
3. **In every shift, or as a city's twist?** The guess: a twist of some cities.
4. **Can the cook throw things at the police (story 035)?** Fun, but it could make the chase longer instead of shorter.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Police in the city: a parking warden who fines a truck stopped too long outside a customer's zone, and patrol cars that chase a truck speeding past them.

**Why**: Split from story 034 (keep the truck moving). The warden is one more push against parking; the chase adds a cost to driving flat out, so the driver weighs speed against risk and not only against the kitchen.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM (chasing cars on the city streets; shares the steering of story 034's rival vans)
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- **Parking warden**: a truck stopped outside every customer's zone for more than about 10 s gets a warden; a short countdown shows, then a ticket costs points. Moving off cancels it.
- **Patrol cars**: they drive the streets like traffic. Passing one above a speed limit starts a chase with a siren and a HUD marker. Getting away (distance, or a few seconds out of sight) ends it; being caught holds the truck for a few seconds.
- A short stop in a customer's zone is never fined.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] The driver sees the warden's countdown and a chasing car coming, with time to react, and not only by colour.
- [ ] Being caught costs something, and the shift always goes on.
- [ ] A short stop in a customer's zone is never punished.
- [ ] Police are a setting of a shift (on, off, how strict) in its tuning asset.

## Implementation Notes

- Patrol cars start from `TrafficCar`, like story 034's rival vans; a chase reuses the same steering toward a target.
- The truck's stop and speed are already read by `DeliveryRun` (`slowSpeed`, the zone check).

## Out of Scope

- Arrest as a game over, damage to the truck.
- Online play rules for the chasers (story 015 decides who simulates them).

## Test Evidence

**Story Type**: Logic + Integration + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-036-police/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md` (points), `production/epics/pizza-rush-3d/story-034-keep-the-truck-moving.md` (chasing cars)
- Unlocks: a twist for cities (with story 019's level data)

## Calls beyond the design
- User, 2026-12-19: the police are a story of their own, split from story 034
