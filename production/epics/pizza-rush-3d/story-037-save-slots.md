# Story 037: Save slots

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic + Integration + UI
> **Estimate**: S-M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: Three save slots, so different pairs of players on one PC each keep their own stars.

**Why**: This is a couch co-op game: one PC often has several pairs of players. With one save, a new pair either plays on someone else's stars or wipes them. Story 019 left slots out of scope.

**What changes in the code** (found by reading it):
- Story 019 saves one file, `progress.json`, in `Application.persistentDataPath` (an `Editor` folder inside it when in the editor), through `SavedProgress` in `Scripts/Tour/ProgressFile.cs`. The file access already sits behind `IProgressFile`, and `ProgressFile` takes a path.
- "Reset progress" is in the main menu's settings (`SettingsPanel`), with a confirmation.
- Settings (volume, reduce effects, fullscreen) and "seen the how-to" are in PlayerPrefs (`Core/GameSettings.cs`).

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: the same as story 019: JSON files, UI Toolkit, statics reset on Play because domain reload is skipped.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after story 019, which makes the save file and the city select.

---

## Acceptance Criteria

- [ ] **Three slots, three files.** Each slot is its own file, `progress-1.json` to `progress-3.json`, in the same folder as today's save (the `Editor` folder when in the editor). The number of slots is a value in a data asset, not a literal in the code.
- [ ] **Slot picker**, between PLAY and the city select: one card per slot showing its stars out of the tour's total and its furthest open shift, or "Empty — new game". Picking a slot opens the city select with that slot's stars. It works with keyboard, gamepad and mouse like the other menus; Back returns to the main menu.
- [ ] **The last slot used is the default focus** and is remembered on this PC.
- [ ] **Deleting a slot** from its card, with a confirmation whose default is CANCEL. Only that slot's file is removed. "Reset progress" leaves the settings panel, so there is one way to delete, in one place.
- [ ] **An existing save is kept.** On start, a `progress.json` from story 019 with no `progress-1.json` beside it becomes slot 1. Nothing is lost.
- [ ] **A broken slot does not break the others.** A damaged file is kept aside as in story 019 (`progress-N.broken-<date>.json`), that slot shows as empty, and the other slots load normally.
- [ ] **What belongs to the players moves into the slot; what belongs to the PC stays.** "Seen the how-to" moves into the slot, so a new pair sees it once. Volume, reduce effects, fullscreen and the last slot used stay in PlayerPrefs.
- [ ] **Tests pass.** Edit-mode: each slot reads and writes only its own file, delete removes only one, the old save becomes slot 1 and only once, a damaged slot leaves the others readable, "seen the how-to" is per slot. Play-mode: menu → slot picker → city select → run → end, and the stars land in the picked slot.
- [ ] **Look.** Screenshots of the slot picker (all empty; one slot with stars and two empty), and of the delete confirmation.

---

## Implementation Notes

- `SavedProgress` gets the slot to use; `ProgressFile` already takes a path, so a slot is a file name. Keep `IProgressFile` so tests never touch the real files.
- The picked slot crosses the scene change like `ShiftChoice`: a static holder reset on Play.
- `NEXT SHIFT`, `RETRY` and `CITIES` on the end screen stay in the slot that was picked; the slot picker is only reached from the main menu.
- Reuse `UiNav` and the city select's card style (`UiParts`); do not write a second menu system.
- The slot picker is a prefab with its inputs exposed (`.claude/rules/unity-prefabs.md`).
- Steam Cloud needs no code: when the Steam story sets up Auto-Cloud, its rule syncs `progress-?.json` in the save folder (not `progress-*.json`, which would also sync the set-aside `progress-N.broken-<date>.json` files) and leaves the `Editor` folder out.
- Update `design/ux/alpha-player-flow.md` with the slot picker.

---

## Out of Scope

- Named profiles (typing a name with a gamepad needs an on-screen keyboard).
- Steam Cloud setup itself (the Steam story).
- Copying a slot, or more than 3 slots by default.
- Moving PC settings out of PlayerPrefs.

---

## Files

- PizzaCoop/Assets/Scripts/Menu/SlotPickerScreen.cs (new); MainMenuScreen.cs, SettingsPanel.cs
- PizzaCoop/Assets/Scripts/Tour/SaveSlotSettings.cs (new); ProgressFile.cs, TourProgress.cs
- PizzaCoop/Assets/Scripts/Core/GameSettings.cs
- PizzaCoop/Assets/Editor/AlphaBuilder.cs
- PizzaCoop/Assets/Data/SaveSlots.asset, PizzaCoop/Assets/Prefabs/SlotPicker.prefab (new, built by AlphaBuilder); Scenes/MainMenu.unity (rebuilt)
- PizzaCoop/Assets/Tests/EditMode/SaveSlotTests.cs (new); GameSettingsTests.cs, ProgressTests.cs
- PizzaCoop/Assets/Tests/PlayMode/TourFlowTests.cs, FlowTests.cs, RunFixture.cs
- design/ux/alpha-player-flow.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Integration + UI
**Required evidence**: the tests above, and the screenshots in `production/qa/evidence/story-037-save-slots/`. One manual check, noted there: in a build, earn a star in slot 2, close it, open it, the star is in slot 2 and not in slot 1.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-019-level-data-city-select-saved-stars.md`
- Unlocks: Steam Cloud syncing every slot (with story 016)

## Calls beyond the design
- User, 2026-12-20: three save slots, as a story of its own after story 019
- User, 2026-12-20: delete lives on the slot card, and Reset progress leaves settings
- User, 2026-12-20: "seen the how-to" moves into the slot
- User, 2026-12-20: the last slot used is remembered per PC
- Slot count in `Data/SaveSlots.asset` (1 to 9, default 3), not on the Tour asset (`Scripts/Tour/SaveSlotSettings.cs`) · kept 2026-12-20
- The old `progress.json` is moved, not copied, into slot 1, only when slot 1 is empty; the old PlayerPrefs how-to flag marks slot 1 as seen (`Scripts/Tour/ProgressFile.cs`, `Scripts/Core/GameSettings.cs`) · kept 2026-12-20
- The how-to is marked seen only by the first-run showing after picking a slot, not by HOW TO PLAY from the menu; the NEW! badge follows the last-used slot (`Scripts/Menu/MainMenuScreen.cs`) · kept 2026-12-20
- Back on the city select returns to the slot picker; switching slot clears the last picked shift (`Scripts/Menu/MainMenuScreen.cs`, `SlotPickerScreen.cs`) · kept 2026-12-20
- "Empty" means no shift results and has no DELETE; DELETE is a button under PLAY with no key of its own; focus returns to that slot's PLAY after delete or cancel; furthest open shift is the last open shift in tour order (`Scripts/Menu/SlotPickerScreen.cs`) · kept 2026-12-20
- Texts: PICK A SAVE, SLOT n, "n / 9 stars", "Furthest open shift:", "Empty — new game", "Delete slot n? Its N stars and records are lost. The other slots stay." (`Scripts/Menu/SlotPickerScreen.cs`) · kept 2026-12-20
- A save made while a slot's file cannot be read is held back, then merged into the file once it reads again (`Scripts/Tour/ProgressFile.cs`) · kept 2026-12-20
- The game scene started on its own uses the last slot used, default slot 1 (`Scripts/Tour/ProgressFile.cs`) · kept 2026-12-20

## Completion Notes
**Completed**: 2026-12-20
**Criteria**: 9/9 passing (none deferred)
**Deviations**: None
**Test Evidence**: edit-mode 140/140, play-mode 47 passed with 5 screenshot tests skipped; pictures in `production/qa/evidence/story-037-save-slots/` (01 to 03); restart check and picker inputs passed by the user.
**Reviewed by**: self, no independent review (unity-specialist and unity-ui-specialist engine checks done in /dev-story)
