# Story 028: Blackout with the cook's map

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Integration + UI + Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **How long does it last?** One or two blackouts of 20 to 30 s in a shift, or the whole shift?
2. **Is peeking fine?** In split screen the driver can look at the map. The guess is yes: a driver who looks away crashes.
3. **Can the cook still cook meanwhile?** Is the map always on their screen, or held in the hands instead of food?
4. **Does the map turn with the truck,** or keep north up, which is harder and funnier?

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: The power goes out in the city. The driver loses the arrow and the beacon, and the cook gets a map with the truck's live position and has to guide them.

**Why**: For once the cook tells the driver where to go. It makes the pair talk, which is what the game is about.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- A flicker and a sound announce it; then street lights, windows and signs go dark.
- The driver keeps the headlights, the speed and the clock. The arrow, the distance and the beacon are gone.
- The cook's map shows the streets, the truck as an arrow that moves live, and the destination.
- When the power comes back, everything returns at once.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] A pair that talks finds the customer in time; a silent one gets lost.
- [ ] The driver sees far enough to avoid hazards at a sensible speed.
- [ ] The map matches the streets exactly and can be read at split-screen size.
- [ ] It does not hide what the cook needs, or it can be put away.
- [ ] The blackout is a setting a shift can switch on and place in time.
- [ ] It works in split screen, and later online, where nobody can peek.

## Implementation Notes

- `CityLayout` knows every street: draw the map from it instead of a picture.
- The dark look can be an atmosphere preset (`AtmospherePreset`) that is blended in.

## Out of Scope

- A map outside of blackouts.
- The kitchen going dark (story 030).

## Test Evidence

**Story Type**: Integration + UI + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-028-blackout-with-the-cooks-map/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-022-new-york-look-and-roads.md`
- Unlocks: None (030 uses the same idea the other way round)
