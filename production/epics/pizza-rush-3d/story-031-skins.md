# Story 031: Chef and truck skins

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: UI + Visual/Feel
> **Estimate**: S to M, plus the art
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **How many, and which?** The guess: 4 chefs and 4 trucks for a first version.
2. **How are they opened?** By total stars, by finishing a city, or both?
3. **Where are they chosen?** In the lobby, next to the seats, is the shortest way.
4. **Can shapes change,** or only colours and accessories? New shapes cost far more and must keep the same silhouette in the kitchen.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Players choose a look for the chef and for the truck, opened with stars.

**Why**: It gives the stars a use and lets a pair make the game theirs. It is cosmetic only.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: MEDIUM
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- One set per city fits the tour: each city gives a chef and a truck in its style.
- A locked skin is shown with what opens it.
- The choice is remembered.
- A skin never changes speed, size, grip or reach.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] Skins are data: a new one needs a model or material and an asset, no code.
- [ ] The chef and the truck stay easy to spot in every city and in the dark.
- [ ] Both players see both skins, in split screen and online.
- [ ] A save made before this story still loads.
- [ ] Nothing copies another game's characters.

## Implementation Notes

- The cook is animated by named parts (`CookCharacter`): a new chef must keep the same parts and names.
- Save the choice in the file from story 019.

## Out of Scope

- Buying anything with money.
- Skins for customers and traffic.

## Test Evidence

**Story Type**: UI + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-031-skins/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`
- Unlocks: None
