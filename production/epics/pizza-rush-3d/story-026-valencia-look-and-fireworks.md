# Story 026: Valencia look and fireworks

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Visual/Feel + Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Do fireworks fall in every shift,** or only in the big last one?
2. **How hard is a hit?** Like a small crash, or like a bump?
3. **Is day or night better** for reading the shadows? Fireworks want night, shadows want light.
4. **Are roundabouts worth building?** They suit the pan, but the generator does not make them.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Valencia is in the middle of its fireworks festival: shells fall on the streets, and a shadow on the ground warns where.

**Why**: It is the meteor shower idea, made to fit the city: a big, loud last chapter that forces the turns the pan needs.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- A shadow or ring appears on the road about 1.5 s before a shell lands, over a circle of about 4 m.
- A hit shakes the truck and the kitchen; a near miss only scares.
- Shells never fall where the truck cannot avoid them, and never on a delivery zone during a hand-over.
- Look: orange trees, tiled fronts, balconies with flags, festival lights, giant papier-mâché figures of our own design.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] Valencia is recognisable in one screenshot.
- [ ] Every hit could have been avoided by a driver who was looking.
- [ ] Falling fireworks are a setting a shift can switch on.
- [ ] The flashes are safe: no fast full-screen flashing, and Reduce effects removes flashes while keeping the warnings.
- [ ] The warning does not rely on colour or sound alone.
- [ ] The game runs as smoothly as in Naples on the same PC.

## Implementation Notes

- A hit can reuse the crash response (`CrashImpulse`, `CrashResolver`) with its own strength.
- Use the theme asset from story 022.
- Check the flashing against the usual photosensitivity limit (no more than 3 flashes a second).

## Out of Scope

- The kitchen and recipes (story 025).
- Falling things in other cities.

## Test Evidence

**Story Type**: Visual/Feel + Integration
**Required evidence**: screenshots in `production/qa/evidence/story-026-valencia-look-and-fireworks/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-022-new-york-look-and-roads.md`
- Unlocks: 032
