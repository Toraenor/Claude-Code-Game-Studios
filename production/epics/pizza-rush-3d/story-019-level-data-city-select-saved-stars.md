# Story 019: Level data, city select and saved stars

> **Epic**: Pizza Rush 3D
> **Status**: Complete
> **Layer**: Core
> **Type**: Logic + Integration + UI
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-20

## Context

**GDD**: `design/game-brief.md` · plan: `design/expansion/expansion-directions.md`
**Requirement**: The game becomes a tour of cities, each made of shifts. The players pick a city and a shift, earn stars, and the stars are still there tomorrow.

**Why**: Every later city and shift should be new data, not new code. This story builds the shelf; stories 021 onwards fill it.

**What changes in the code** (found by reading it):
- `Game.unity` is one scene. `CityBuilder`, `DeliveryRun` and `Kitchen` each read a tuning asset fixed on their prefab, in `Awake`.
- The main menu's PLAY goes straight to the lobby. The end screen offers Retry, Change Seats and Main Menu; `SeatMemory` keeps the seats on a retry.
- Nothing is saved except settings (`GameSettings`, in PlayerPrefs).

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: ScriptableObjects, JSON and UI Toolkit. New projects on 6.7 skip the domain reload on Play: static state must be reset by hand.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

**Sequencing**: after story 018, which defines what a shift and its stars are.

---

## Acceptance Criteria

- [ ] **A shift is a data asset.** It holds a fixed id, a name, the shift length, the star numbers, the seeds, and which city, delivery and kitchen values it uses. A new shift needs no code and no new scene.
- [ ] **A city is a data asset**: a fixed id, a name, its pizza's name, an ordered list of shifts, and the stars needed to open it. One tour asset lists the cities in order. The number of shifts in a city is simply the length of its list.
- [ ] **The game scene builds what was picked.** Choosing a shift and starting loads the one `Game.unity` with that shift's values. Pressing Play in the Unity editor on `Game.unity` still works and uses the first shift.
- [ ] **City select screen**, between PLAY and the lobby: one card per city with its name, its pizza, its shifts and the stars earned in each. A locked city or shift shows a lock and what opens it, in words. It works with a keyboard, a gamepad and the mouse like the other menus, and Back returns to the main menu.
- [ ] **Unlocking.** The first shift is open. A shift opens when the one before it has at least 1 star. A city opens when the tour holds the number of stars set on it. Opening something new is announced on the end screen.
- [ ] **End screen.** Retry replays the same shift with the same seats. "Next shift" appears, and is the default choice, when the next shift is open. Change Seats and the way back to the city select stay available. A new best is marked as one.
- [ ] **Saved progress.** The best stars and the most deliveries of each shift are saved to a file in the player's data folder as soon as a shift ends, and are there after a restart. A worse result never overwrites a better one.
- [ ] **A broken save does not break the game.** A missing file starts fresh. An unreadable one is kept aside under another name, the game starts fresh, and nothing throws. Ids in the file that the game no longer knows are kept, not deleted.
- [ ] **Reset.** Settings gets "Reset progress", with a confirmation.
- [ ] **First content: Naples, 3 shifts** on the city that exists today: an easy first shift, one with more traffic and hazards, one with both and higher star numbers. The existing map is renamed, not redrawn.
- [ ] **Tests pass.** Edit-mode: unlocking rules, best-result rule, save and load, missing and damaged file, every shift in the tour has a unique id, rising star numbers and all its links. Play-mode: menu, city select, lobby, run, end, next shift.
- [ ] **Look.** Screenshots of the city select (fresh save, and with stars), the end screen with a new best, and a newly opened shift.

---

## Implementation Notes

- **Handing over the shift**: a small loader that runs before every other `Awake` gives each system its values through one method per system. The picked shift crosses the scene change in a static holder that is reset on Play, as the project skips domain reloads.
- **Save file**: JSON with a version number, written to a temporary file then swapped in, so a crash while saving cannot damage it. It sits next to nothing personal: ids, stars and counts only. Settings stay in PlayerPrefs.
- Put the file access behind a small interface so the tests never touch the real save.
- `UiNav` moves up and down a list; cards side by side need left and right too. Extend it, do not write a second one.
- Starting unlock value for later cities: one star per shift of the cities before them, so finishing a city always opens the next one. Story 032 can raise it.
- Update `design/ux/alpha-player-flow.md` with the new screen and the Next shift choice.
- The prefab rule applies: the city select is a prefab with its inputs exposed (`.claude/rules/unity-prefabs.md`).

---

## Out of Scope

- New cities, machines or looks (stories 020 to 026).
- A 3D or drawn world map; the cards are enough for now.
- Several save slots, cloud saves, achievements.
- Skins as rewards (story 031).

---

## Files

- PizzaCoop/Assets/Scripts/Tour/ (new): CityDefinition.cs, ProgressFile.cs, ShiftChoice.cs, ShiftDefinition.cs, ShiftLoader.cs, TourDefinition.cs, TourProgress.cs, TourRules.cs
- PizzaCoop/Assets/Scripts/Menu/CitySelectScreen.cs (new); MainMenuScreen.cs, MenuInput.cs, SettingsPanel.cs, UiNav.cs, UiParts.cs
- PizzaCoop/Assets/Scripts/UI/EndScreen.cs; City/CityBuilder.cs, City/DeliveryRun.cs, Kitchen/Kitchen.cs, Players/GameRun.cs
- PizzaCoop/Assets/Editor/TourBuilder.cs (new); AlphaBuilder.cs, GameSceneBuilder.cs
- PizzaCoop/Assets/Data/Tour/ (new, built by TourBuilder): Tour, Naples, Naples1-3, Naples2City, Naples3City, Naples2Delivery, Naples3Delivery
- PizzaCoop/Assets/Prefabs/CitySelect.prefab, ShiftLoader.prefab (new); Scenes/Game.unity, Scenes/MainMenu.unity (rebuilt)
- PizzaCoop/Assets/Tests/EditMode/ProgressTests.cs, TourDataTests.cs (new); UiNavTests.cs
- PizzaCoop/Assets/Tests/PlayMode/TourFlowTests.cs (new); FlowTests.cs, RunFixture.cs
- design/ux/alpha-player-flow.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic + Integration + UI
**Required evidence**: the tests above, and the screenshots in `production/qa/evidence/story-019-level-data-city-select-saved-stars/`. One manual check, noted there: earn a star in a build, close it, open it, the star is still shown.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-018-timed-shift-and-stars.md`
- Unlocks: 021 to 026 (each city fills a city asset), 031, 032

## Calls beyond the design
- 3 shifts in Naples for now; the final number per city is open and costs no code to change · 2026-12-15
- One game scene for every city, filled from data · 2026-12-15
- The current map becomes Naples as it is · 2026-12-15
- Naples shifts: 1 = today's game; 2 = more hazards and traffic, seed 23, stars 300/450/600; 3 = hazards 0.8, 4 alley hazards, stars 350/525/700, seed 37. Shift 3's "both" is traffic plus hazards, not the rival gang (`Data/Tour/`) · kept 2026-12-20
- Shifts 2 and 3 use copies of the base tuning, so later edits to the base do not reach them (`Editor/TourBuilder.cs`) · kept 2026-12-20
- Save is `progress.json` in the data folder (an `Editor` subfolder in the editor); a damaged file is kept as `progress.broken-<date>.json` (`Scripts/Tour/ProgressFile.cs`) · kept 2026-12-20
- NEW BEST! on more stars, "most yet!" on more deliveries, and NEW SHIFT / NEW CITY OPEN pills (`Scripts/UI/EndScreen.cs`) · kept 2026-12-20
- After a city's last shift, NEXT SHIFT goes to the next city's first shift; end-screen buttons are NEXT SHIFT / RETRY / CHANGE SEATS / CITIES · kept 2026-12-20
- City select: title "PICK A SHIFT", locks read "Get 1 star in ... to open", no BACK button (Esc, B or right click), default focus on the shift picked last (`Scripts/Menu/CitySelectScreen.cs`) · kept 2026-12-20
- Reset progress only in the main-menu settings, CANCEL as the default (`Scripts/Menu/SettingsPanel.cs`) · kept 2026-12-20

## Completion Notes
**Completed**: 2026-12-20
**Criteria**: 12/12 passing (none deferred)
**Deviations**: Advisory: a shift's length, star numbers and seeds are read through its linked delivery, kitchen and city assets, not fields on the shift. Accepted by the user.
**Test Evidence**: edit-mode 129/129, play-mode 45 passed with 4 screenshot tests skipped; pictures in `production/qa/evidence/story-019-level-data-city-select-saved-stars/` (01 to 04); restart check passed by the user.
**Reviewed by**: self, no independent review (unity-specialist engine check done in /dev-story)
