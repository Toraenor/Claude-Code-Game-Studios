# Story 032: Difficulty and star balancing

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Polish
> **Type**: Design + Config/Data
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **What is a complete game?** The target for a first playthrough and for one sitting is still open (story 017).
2. **How many shifts per city?** The plan assumes 4, so 16 in all.
3. **How hard is the third star meant to be?**
4. **Is there a gentler mode** for families or new players, such as a longer clock?
5. **Who can test?** It needs at least 3 pairs, some of whom have never played.

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Every shift of every city gets the right length, star numbers and difficulty, based on people playing.

**Why**: Until now every number is a guess. This pass makes the tour rise steadily and the third star worth chasing.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- Pattern inside a city: shift 1 introduces the machine and the twist, shift 2 adds pressure, shift 3 brings back a twist from an earlier city, shift 4 is the big event.
- Targets to aim for: most new pairs get 1 star on the first try; 3 stars take several tries.
- A city opens once the one before it is finished with 1 star per shift (the starting rule of story 019).

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] Every shift was played by at least 3 pairs, and their results are written down.
- [ ] No shift is clearly easier than the one before it, unless it starts a new city.
- [ ] Every third star was earned by someone.
- [ ] A pair that earns only 1 star per shift can still see every city.
- [ ] The measured time for a first playthrough is compared with the target.
- [ ] Only data assets change; a problem that needs new rules becomes its own story.

## Implementation Notes

- Write each shift's result (deliveries, stars, crashes, food lost) to a local file during tests, so nobody has to take notes. It stays on the PC.
- Use one sheet for all shifts, so the rise from shift to shift can be seen.

## Out of Scope

- New machines, twists or cities.
- Online leaderboards.

## Test Evidence

**Story Type**: Design + Config/Data
**Required evidence**: screenshots in `production/qa/evidence/story-032-difficulty-and-star-balancing/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md`, `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`, `production/epics/pizza-rush-3d/story-021-new-york-kitchen-pizza-burger.md`, `production/epics/pizza-rush-3d/story-022-new-york-look-and-roads.md`, `production/epics/pizza-rush-3d/story-023-tokyo-kitchen-pizza-maki.md`, `production/epics/pizza-rush-3d/story-024-tokyo-look-and-rain.md`, `production/epics/pizza-rush-3d/story-025-valencia-kitchen-pizza-paella.md`, `production/epics/pizza-rush-3d/story-026-valencia-look-and-fireworks.md`
- Unlocks: the release
