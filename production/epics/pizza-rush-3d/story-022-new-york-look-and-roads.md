# Story 022: New York look and roads

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Visual/Feel + Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **How many bumps, and where?** The grill playtest decides how far apart they can be.
2. **Day, evening or night?** The blackout (story 028) needs dark streets. Is the whole city at night, or only that shift?
3. **How different must the streets be?** The same generator with wide avenues and narrow side streets, or something new such as a bridge?
4. **How many new models are we ready to make?** That number decides the size of this story.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: New York looks and drives like its own city, with roads that suit a kitchen waiting for speed bumps.

**Why**: The second city must feel new in the first five seconds, and its streets must serve its machine.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- Wide avenues to pick up speed, short side streets, many crossings.
- Speed bumps are placed on purpose, so one is always near, not left to chance as in Naples.
- More traffic, with taxis.
- Look: brick buildings with fire escapes, water towers, steam from the street, food carts, shop signs. Everything in the Storybook Cel style.
- No real brands, logos or names of real shops.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] New York is recognisable in one screenshot and cannot be confused with Naples.
- [ ] A speed bump can be reached within about 10 s from anywhere in normal play.
- [ ] The look comes from a theme asset used by the city generator, not from a copy of the generator.
- [ ] The truck, the beacon, the arrow and the road hazards stay as readable as in Naples.
- [ ] The game runs as smoothly as in Naples on the same PC.
- [ ] The new models pass a style check against the art bible.

## Implementation Notes

- Start with the theme asset (buildings, props, traffic, colours, light) and move Naples onto it without changing it.
- Make models with the Blender pipeline in `tools/blender/` (stories 010 and 011).
- Block out the streets with grey boxes and play a shift before making any model.

## Out of Scope

- The kitchen and recipes (story 021).
- The blackout (story 028).
- Pedestrians.

## Test Evidence

**Story Type**: Visual/Feel + Integration
**Required evidence**: screenshots in `production/qa/evidence/story-022-new-york-look-and-roads/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`
- Unlocks: 024 and 026 (they reuse the theme asset), 028
