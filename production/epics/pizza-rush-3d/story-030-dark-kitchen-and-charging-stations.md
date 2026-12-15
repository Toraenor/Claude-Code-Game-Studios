# Story 030: Dark kitchen and charging stations

> **Epic**: Pizza Rush 3D
> **Status**: Draft
> **Layer**: Feature
> **Type**: Integration + Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

**This is a draft.** The idea is recorded, but it is not ready to build. Answer the questions below with the person, update the rules and the checklist, then set the status to Ready.

## Questions to answer first

1. **Online only, or also in split screen?** On one screen the cook can read the driver's half almost for free. That is why this waits for online.
2. **What does the driver see of the kitchen?** The guess is a small camera view on the dashboard.
3. **Can a driver watch the road and the kitchen at once,** or is it too much?
4. **How dark?** Fully black, or a small circle of light around the cook?

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: The kitchen's light runs on a battery. When it is empty the cook works in the dark and the driver guides them, until the truck drives through a charging station.

**Why**: It mirrors the blackout: this time the driver is the one who sees.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

## First idea of the rules

*Guesses, to change once the questions are answered. Numbers will live in data assets.*

- The battery lasts about 60 s and shows on both screens.
- The light fades and flickers before it goes out.
- In the dark the cook sees only a small circle around them; the glow of the oven still shows.
- Charging stations are lanes on the road: drive through slowly for about 5 s, or fast for a small charge.
- While the kitchen is dark the driver's screen shows a small view of it.

## Acceptance Criteria

*Provisional: they become final when the story becomes Ready.*

- [ ] A pair that talks can still finish a pizza in the dark, slowly.
- [ ] The driver can guide without stopping the truck, though not easily.
- [ ] A charging station can be planned for: the pair sees it coming.
- [ ] It is playable for someone who sees poorly in the dark (a brighter option exists).
- [ ] It is a setting a shift can switch on.

## Implementation Notes

- Online, each machine shows only its own seat (story 015), so the driver's view of the kitchen must be drawn from the shared state.
- A third camera costs performance: draw it small and less often.

## Out of Scope

- The city blackout (story 028).
- Electric-truck rules such as running out of power and stopping.

## Test Evidence

**Story Type**: Integration + Visual/Feel
**Required evidence**: screenshots in `production/qa/evidence/story-030-dark-kitchen-and-charging-stations/` and a playtest note. The full list is set when the story becomes Ready.

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-015-online-coop-foundation.md`, `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`
- Unlocks: a special shift for pairs who play online
