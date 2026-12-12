# Story 004: Two players, split screen

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Core
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: [set by /dev-story when implementation begins]

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 1` — Two players, split screen, each on a gamepad or the keyboard (and mouse), with a join screen

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From the brief's Feature 1, Controls and Look (camera), kept basic for this slice:*

- [ ] The screen splits side by side: the cook's view on the left, the driver's chase view on the right.
- [ ] The cook's camera is fixed to the truck's box, tilted down into it, with the upper walls and roof hidden from it (cut-away), so the whole kitchen is visible while the road swings past.
- [ ] A join screen: each device (a gamepad, or the keyboard) presses a button to take the next free seat (Driver, then Cook); one keyboard can take both seats (driver on arrows, cook on WASD + E/Q); seats can be swapped.
- [ ] With both seats filled, a start button begins a short countdown, then the run; during the countdown neither player can act.
- [ ] Each player's input drives only their own role: the driver's device never moves the cook, and the cook's never steers the truck.
- [ ] Both views render together at the 60 fps target on the dev PC.

---

## Implementation Notes

- Reference: the seats, `driverInput()` / `cookInput()` and `renderSplit()` in `prototypes/pizza-rush-2/index.html`.
- Two cameras with half-screen viewports; the roof and upper walls on a layer only the driver's camera renders.
- Check the Input System docs for 6.7 in `docs/engine-reference/unity/` before choosing how devices are paired to players.

---

## Out of Scope

- Online play (needs a server: not built yet).
- Story 005: the driver's kitchen-sway gauge and the end screen.
- Team signals (horn, shout) are feature 6, outside this slice.

---

## Files

- PizzaCoop/Assets/Scripts/Players/SeatAssignment.cs
- PizzaCoop/Assets/Scripts/Players/JoinScreen.cs
- PizzaCoop/Assets/Scripts/Cameras/SplitScreenSetup.cs
- PizzaCoop/Assets/Scenes/ (the game scene's camera setup)

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: waived at `qa.level: minimal` (advisory); a playtest note is welcome.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-001-truck-driving-handling.md`, `production/epics/pizza-rush-3d/story-003-cooking-in-the-truck-kitchen.md`
- Unlocks: `production/epics/pizza-rush-3d/story-005-kitchen-rides-truck.md`
