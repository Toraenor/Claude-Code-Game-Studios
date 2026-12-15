# Story 024: Tokyo look and rain

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Visual/Feel + Integration
> **Estimate**: L
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Does it rain all the time,** in showers, or only in some shifts?
2. **How slippery is fun?** To try in a quick test with the current map before anything is drawn.
3. **Does rain enter the kitchen** through the back window, or is it only outside?
4. **Evening with lit signs, or grey daylight?**

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Tokyo has narrow lit streets and rain, which makes the truck slide and the kitchen harder to keep in order.

**Why**: Rain changes how the driver drives without any new button, and it makes the calm that the rolling mat needs harder to get.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- On wet roads the truck has about 30 % less grip: longer braking, wider slides.
- Puddles give a short loss of grip and a splash.
- A shower is announced a few seconds before it starts (darker sky, first drops, sound).
- Look: narrow streets, paper lanterns, lit signs, vending machines, overhead wires, umbrellas for the customers.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] Tokyo is recognisable in one screenshot.
- [ ] Dry and wet driving feel clearly different, and both stay under control.
- [ ] Rain never hides hazards, the beacon or the arrow.
- [ ] Rain is a setting a shift can switch on, so any city can use it later.
- [ ] With Reduce effects on, the rain is lighter to look at but drives the same.
- [ ] The game runs as smoothly as in Naples on the same PC.

## Implementation Notes

- Grip values live in `HandlingTuning`; rain should scale them, not replace them.
- Signs in Japanese: the game font has the letters, but many characters have Hong Kong and Taiwan shapes. Draw the signs, or keep to kana, and have someone who reads Japanese check them.
- Use the theme asset from story 022.

## Out of Scope

- The kitchen and recipes (story 023).
- Snow (parked in the plan).

## Test Evidence

**Story Type**: Visual/Feel + Integration
**Required evidence**: screenshots in `production/qa/evidence/story-024-tokyo-look-and-rain/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-022-new-york-look-and-roads.md`
- Unlocks: rain as a twist for other cities
