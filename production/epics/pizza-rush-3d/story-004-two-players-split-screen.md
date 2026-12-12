# Story 004: Two players, split screen

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-12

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
- PizzaCoop/Assets/Scripts/Players/GameRun.cs (join, countdown, run; device pairing per action map; traffic held until the run)
- PizzaCoop/Assets/Scripts/Players/GameTuning.cs + PizzaCoop/Assets/Data/GameTuning.asset
- PizzaCoop/Assets/Scripts/Cameras/SplitScreenSetup.cs
- PizzaCoop/Assets/Scripts/Kitchen/CookController.cs (modified: ControlLocked)
- PizzaCoop/Assets/Scripts/UI/CookPrompt.cs (modified: labels placed relative to a confined root)
- PizzaCoop/Assets/Scripts/Route/RouteBuilder.cs (modified: TrafficPaused)
- PizzaCoop/Assets/Input/PizzaRushControls.inputactions (modified: Lobby map; mouse left click on Cook/Act)
- PizzaCoop/Assets/Editor/GameSceneBuilder.cs
- PizzaCoop/Assets/Prefabs/GameTruck.prefab, KitchenShell.prefab, CookCamera.prefab, SplitDriverHud.prefab, SplitOrderBoard.prefab, JoinScreen.prefab, GameRun.prefab, SplitScreenSetup.prefab (generated; GameTruck and JoinScreen hand-adjusted)
- PizzaCoop/Assets/Scenes/Game.unity (generated) + PizzaCoop/ProjectSettings/EditorBuildSettings.asset, TagManager.asset (modified: layers CutAway, CookOnly)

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

---

## Completion Notes
**Completed**: 2026-12-12
**Criteria**: 6/6 passing (AC-3 to AC-6 on the person's playtest answer; no retained image of the behaviour)
**Deviations**: Advisory: the story says the cook uses "E/Q" but Q is the shout (feature 6, out of scope), so no Q is bound; GameRun.cs and GameTuning.cs are beyond the original file list. Out of scope: ProjectSettings/GraphicsSettings.asset and QualitySettings.asset changed by batchmode Unity runs (to review before commit). Information: both cameras draw their own shadow pass.
**Test Evidence**: waived at qa.level minimal
**Reviewed by**: self, no independent review

## Calls beyond the design
- Join is Space or gamepad A (Enter only starts); Start is Enter, gamepad Start, or gamepad A once both seats are full; Swap is Tab or gamepad Y; Leave is Backspace, Escape or gamepad B (Lobby map, `Assets/Input/PizzaRushControls.inputactions`) · kept 2026-12-12
- Only the keyboard can hold both seats; a keyboard cook can also left-click to act; only a seated device can Start or Swap (`SeatAssignment.cs`, `JoinScreen.cs`) · kept 2026-12-12
- Countdown is 3 s, then GO! for 0.8 s; traffic stays frozen until GO (`GameTuning.asset`, `GameRun.cs`, `RouteBuilder.cs`) · kept 2026-12-12
- No Q bound for the cook; Q is the shout (feature 6) · kept 2026-12-12
- Join screen text copied from the prototype, with a 6 px divider (`JoinScreen.cs`) · kept 2026-12-12
- Cook camera at (0.7, 6, -4.6) tilted 57 degrees, field of view 52 (`GameTuning.asset`) · kept 2026-12-12
- Cut-away layers named CutAway (6) and CookOnly (7) (`GameSceneBuilder.cs`, `TagManager.asset`) · kept 2026-12-12
- Kitchen on a GameTruck whose box is stretched to 4.8 m, inside 0.5 m cook-only walls (`GameSceneBuilder.cs`) · kept 2026-12-12
- Order board 210 px wide in the cook's half; driver HUD progress bar 520 px in the right half (`SplitOrderBoard.prefab`, `SplitDriverHud.prefab`) · kept 2026-12-12
- Placeholder colours and models · kept 2026-12-12
