# UX Spec: Alpha Player Flow (Boot to Retry)

Status: Draft for alpha. Author: ux-designer (decided without user input; assumptions listed in section 0).
Sources: design/game-brief.md, design/art/art-bible.md (sections 1-4, 7), existing JoinScreen, EndScreen, DriverHud, DeliveryHud, CookPrompt.
Visual style is owned by the art-director: cream panels, ink text, tomato-red accents, chunky rounded display face (art bible 4 and 7). This spec covers structure, input, states and checks only.

## 0. Assumptions

- A1. The existing Lobby/Join screen is kept as is; it gains a Back path to the Main Menu and nothing else.
- A2. At the Main Menu no seats exist yet, so ANY connected device (keyboard/mouse or any gamepad) can navigate. In Lobby, Pause, End and sub-screens, ANY joined device can navigate. Unjoined devices are ignored after the Lobby.
- A3. Whoever presses first wins; there is no lock. The last input device used drives the on-screen button glyphs (keyboard keys or gamepad face buttons).
- A4. UI Toolkit, one UIDocument per screen, a shared navigation helper. Screens are prefabs with inputs exposed in the editor (project rule).
- A5. Settings and the first-run flag stay in PlayerPrefs. Story 019 adds one save file (`progress.json` in the player's data folder): per shift id, the best stars and the most deliveries. Nothing personal.
- A6. Time budget: this is alpha. No animated transitions longer than 0.25 s, no loading screens beyond a single scene load.

## 1. Screen flow

```
Boot (logo, <=2 s, skippable)
  |
  v
Main Menu --+--> How to Play (3 cards) --> back to Main Menu
  ^         +--> Settings              --> back to Main Menu
  |         +--> Quit (desktop only; confirm not needed)
  |         |
  |         +--> Play
  |               v
  |            Slot picker (story 037)  --Back--> Main Menu
  |               |  a slot (How to Play first, the first time in that slot)
  |               v
  |            City select (story 019)  --Back--> Slot picker
  |               |  an open shift
  |               v
  |            Lobby / Join (existing)  --Back--> Main Menu
  |               |  both seats filled + Start
  |               v
  |            Countdown (3-2-1-GO)
  |               v
  |            Run (Driver HUD + Cook HUD)  <----- Resume -----+
  |               | any device presses Pause                   |
  |               v                                            |
  |            Pause --+--> Settings (overlay, back to Pause) -+
  |               |    +--> Restart  (confirm) --> Countdown
  |               |    +--> Quit to Menu (confirm) --> Main Menu
  |               v
  |            End screen (Win | Fail)
  |               +--> Next shift (default when it is open) --> Countdown of the next shift, same seats
  |               +--> Retry (default otherwise) --> Countdown, same shift, same seats and devices
  |               +--> Change Seats    --> Lobby, same shift
  +---------------+--> Cities          --> City select, same slot (Back from there: Slot picker)
```

First-run rule (story 037: per save slot): the first time a slot is picked, How to Play opens automatically between the slot picker and the city select (shown once per slot; `seenHowTo` in the slot's file, so a new pair in another slot sees it once). It stays reachable from the menu afterwards; viewing it from the menu marks no slot. An old PC-wide flag from story 019 (PlayerPrefs `pr.seenHowTo`) moves into slot 1 once.

Step accounting (kept short on purpose): Boot to Lobby is 3 inputs for a returning player (Play, Enter on the focused slot, which is the last one used on this PC, then Enter on the focused shift, which is the next one to play). Retry from End is 1 input. Nothing from the earlier flow was removed; the old "End then Join screen" return is now an explicit Change Seats option so players who want to swap roles still can.

## 2. Screens

Shared navigation (all menu screens):

| Action | Keyboard | Gamepad | Mouse |
|---|---|---|---|
| Move focus | Arrow keys or W/S (A/D for sliders and toggles) | D-pad or left stick | Hover moves focus |
| Confirm | Enter or Space | A (south) | Left click |
| Back / cancel | Esc | B (east) | Right click or Back button |
| Slider adjust | Left/Right, A/D | D-pad left/right, stick | Click or drag |

Rules: focus is always visible (thick tomato-red outline plus a pointer arrow icon, so it does not rely on colour); the first focusable item is focused when a screen opens; focus wraps at the ends; hover never steals focus from an in-progress slider drag; mouse cursor hides after 3 s of gamepad/keyboard use and returns on mouse move. Button prompts show the glyph for the last used device.

### 2.1 Boot
- Content: studio/game logo on cream, no text beyond the title.
- Input: any key/button skips. Auto-advances after 2 s.
- States: loading (logo), done. No focusable elements.

### 2.2 Main Menu
- Content: game title, buttons in order: Play, How to Play, Settings, Quit. Footer: version string and prompt glyph legend ("A / Enter: choose").
- Focus order: Play (default), How to Play, Settings, Quit. Down moves forward.
- States: default; first-run (a small "New!" ticket on How to Play while the slot used last on this PC has not seen it); Quit hidden on web/console builds.
- Esc/B on the menu does nothing (no accidental quit).

### 2.2a Slot picker (story 037)
- Purpose: several pairs of players on one PC each keep their own stars.
- Content: title "PICK A SAVE", then one card per save slot side by side (the number of slots is `slotCount` in `Assets/Data/SaveSlots.asset`, 3). A card: "SLOT n"; with progress, a star icon and "<held> / <tour total> stars", then "Furthest open shift:" and "<city> - Shift <n>: <name>" (the last open shift in tour order); without, "Empty — new game". Under it a PLAY button and, on a card with progress, a DELETE button. Footer: "Arrows / D-pad: move | Enter / A: choose | Esc / B: back".
- Focus: up/down move between a card's PLAY and DELETE, left/right go to the next card. Default focus: PLAY of the slot used last on this PC (PlayerPrefs `pr.lastSlot`, slot 1 at first). Mouse: hover focuses, click chooses, right click goes back.
- Input: PLAY picks the slot (remembered as the last one used) and opens the city select with that slot's stars (How to Play first, the first time in that slot). DELETE asks "Delete slot n? Its 4 stars and records are lost. The other slots stay." with Cancel (default) and Delete; Esc/B cancels; Delete removes only that slot's file and the card shows "Empty — new game". Esc/B on the picker returns to the Main Menu.
- Files: each slot is `progress-n.json` in the save folder (an `Editor` folder inside it in the editor). A story 019 `progress.json` with no `progress-1.json` beside it becomes slot 1 on start. A damaged slot file is kept aside as `progress-n.broken-<date>.json` and that slot shows as empty; the others load normally.
- The end screen's Next shift, Retry and Cities stay in the picked slot; the slot picker is only reached from the Main Menu.
- States: all empty; some with stars; delete confirmation.

### 2.2b City select (story 019)
- Content: title "PICK A SHIFT", the stars held on the tour ("3 / 9 stars", with a star icon), then one card per city side by side. A card: the city's name, "Pizza of the city: <pizza>", and one row per shift: "<number>. <name>" with its earned stars (filled/empty star shapes). Footer: "Arrows / D-pad: move | Enter / A: play | Esc / B: back".
- Locked: a locked shift's row is greyed, shows a padlock instead of stars, and the line under it says what opens it ("Get 1 star in Busy Afternoon to open"). A locked city's card is greyed with a padlock and "Collect 9 stars on the tour to open - you have 3"; its shifts show padlocks. Locks are a shape and words, never colour alone.
- Rules: the first shift of the first city is open from the start; a shift opens when the one before it has at least 1 star (`TourDefinition.starsToOpenNextShift`); a city opens when the tour holds its `starsToOpen` (starting value: one star per shift of the cities before it).
- Focus: up/down move within a card (wrapping, skipping locked shifts), left/right go to the nearest open shift of the next card. Default focus: the shift picked last if open, else the first open shift without a star, else the first open shift. Mouse: hover focuses, click plays, right click goes back.
- Input: Enter/A on a shift loads the lobby with that shift; Esc/B returns to the slot picker (story 037).
- States: fresh save (one open shift), with stars, locked city.

### 2.3 How to Play
- Content: 3 cards, see section 5. Page dots, Previous/Next/Done buttons.
- Focus order: Next (default), Previous, Done. On the last card, Done becomes default.
- Input: Left/Right (or D-pad, or A/D) change cards; Enter/A advances; Esc/B closes at any time.
- States: card 1, 2, 3; first-run (Done leads on to the city select); revisit (Done returns to Main Menu).

### 2.4 Settings (also used as Pause overlay)
- Content and behaviour in section 3.
- Focus order: Master volume, Music volume, SFX volume, Reduce effects, Fullscreen, Back.
- Progress is not reset here: story 037 moved deleting progress to the slot picker, one slot at a time (section 2.2a). Settings belong to the PC and stay in PlayerPrefs.
- States: default; changed values apply immediately (no Apply button); Fullscreen hidden on web/console.
- Back always returns to the screen that opened it (Main Menu or Pause).

### 2.5 Lobby / Join (existing)
- Unchanged: devices press a button to take Driver then Cook seats, keyboard may take both, seats can be swapped or left, Start begins when both seats are filled.
- Added: a Back option (Esc / B from an unjoined or joined device when the device is not in the middle of a seat action) returns to Main Menu. Back is shown as a footer prompt.
- Added: both seats show their controls summary (already present as text), plus the device glyph.
- States: no one joined; one seat filled (Start disabled, text explains why); both filled (Start prompt highlighted).

### 2.6 Countdown
- Content: centred large numerals 3, 2, 1, "GO!" over both halves (one per half is acceptable, same value). Each tick 0.8 s; GO shows 0.5 s.
- Input: none accepted except Pause (see 4) which freezes the countdown. Controls are disabled until GO so no player can drift off the line.
- Feedback: tick sound per number, a different sound on GO, numerals use the steady (non-bouncing) treatment, per art bible 7 decision, except the final GO pop, which is allowed once.
- States: counting, paused, released.

### 2.7 Run
- Driver half: timer, score and the three customer arrows (letter and distance on each) largest (existing DriverHud, DeliveryHud). Cook half: order board and held-item prompt largest (existing CookPrompt).
- Story 034: a rival van has its own arrow in the gang's purple with a "RIVAL  n m" pill; the customer a thief is after shows "A!  n m" on their pill and RIVAL! on their board row; banners "RIVAL AFTER A!", "RIVALS! DON'T PARK!", "ORDER STOLEN!"; a cold delivery's points read "+50 COLD", and the board writes COLD! for a box more than half cold. Each cue has a word, never colour alone.
- A small Pause hint ("Start / Esc: Pause") appears for the first 10 s of the first run only, then hides.
- Input: gameplay actions as in game brief. Pause actions are in section 4.
- States: normal, pressure (timer pill thickens plus tick, respecting reduce effects), paused, ended.

### 2.8 Pause
- Content in section 4. Dims both halves, centre panel spanning the seam between halves.

### 2.9 End screen
- Content in section 6.

## 3. Settings

| Setting | Control | Range / default | PlayerPrefs key | Applies |
|---|---|---|---|---|
| Master volume | slider, 10 steps | 0-100%, default 80 | `set.vol.master` | live, scales AudioMixer master |
| Music volume | slider | 0-100%, default 70 | `set.vol.music` | live |
| SFX volume | slider | 0-100%, default 80 | `set.vol.sfx` | live; plays a sample "honk" on release |
| Reduce effects | toggle | off by default | `set.reduceFx` | live |
| Fullscreen | toggle | on by default (desktop) | `set.fullscreen` | live via Screen.fullScreen |
| HUD size | 3-way choice Small, Medium, Large | Medium | `set.hudScale` | live (art bible 7 requires 3 sizes) |

Reduce effects, when on, turns off: screen shake, hit-stop, film grain and frame wobble, and the pressure edge pulse is replaced by a static edge tint (timer thickening and tick still happen). Squash and stretch on props and the cook stays on, since it is gameplay information. Vignette stays but does not animate.

Persistence: values are read in Boot before any screen shows and written when a control changes (PlayerPrefs.Save on leaving Settings and on quit). Missing key = default. Out-of-range values are clamped to defaults. A "Reset to defaults" button sits after Back's row only if there is room; it is optional for alpha.

Slider display: numeric percentage beside the bar (so value is readable without looking at bar length).

## 4. Pause

- Trigger: Esc on keyboard, Start on any gamepad. Available in Countdown and Run, not on End or Lobby. Also triggers automatically if a gamepad used by a seat disconnects (Pause with a "Controller disconnected" notice; Resume stays disabled until a device presses Confirm to re-bind).
- Ownership: the device that pressed Pause is the "owner" and its glyphs are shown. Any joined device may also navigate the menu (assumption A2), so a player who walks away does not strand the other. Pause pressed while paused acts as Resume (only owner device) ; Esc/B from any joined device also resumes.
- Time: on open, `Time.timeScale = 0`; audio effects and engine loop are paused (music ducks to 30% and keeps playing); physics, timer and cook all freeze. On resume, `timeScale` is restored to the value before pause (store it, do not assume 1). UI animations use unscaled time.
- Resume buffering: after Resume, a 3-2-1 mini countdown is NOT used; instead a 0.5 s input grace so held gas or stick is not suddenly applied from stale state (inputs are read fresh when timeScale returns).
- Buttons and focus order: Resume (default), Restart, Settings, Quit to Menu.
- Restart: opens a confirm dialog "Restart the run? Progress is lost." Buttons: Cancel (default) and Restart. Confirm resets the scene state and goes to Countdown with the same seats.
- Quit to Menu: confirm dialog "Quit to menu? This run will be lost." Buttons: Cancel (default) and Quit. Confirm sets `timeScale = 1` and loads Main Menu; seats are cleared.
- Settings: opens the Settings screen as an overlay; Back returns focus to the Settings button in Pause.
- Edge cases: two devices pressing Pause on the same frame creates one pause (first processed owns); Pause during End screen transition is ignored; a confirm dialog being open and the owner pressing Pause again closes the dialog first, then the pause on the next press.

## 5. How to Play (3 cards)

Each card: a title, one illustration (the in-world model drawn flat, per art bible 7), and at most 2 short lines (18 px minimum, see section 7). Illustrations carry icons plus words, not colour alone.

1. "Two seats, one truck": Driver steers the truck, Cook works in the back. Serve them fast for more points. Points earn the stars! (Shows both device glyph sets.)
2. "Driver: serve the customers": Follow an arrow to a customer's beacon, slow down inside the circle. A bright arrow: their pizza is in the rack. Bumps throw the kitchen about.
3. "Cook: bake and box": Dough, sauce, toppings, oven, then box it into the rack. Burned or dropped pizzas are lost. Shout to the driver when it gets wild.

Controls summary is not shown on cards (the Lobby already lists each role's controls) to avoid duplication.

## 6. End screen

Existing EndScreen is extended; Win is at least one star, Fail is none (story 018).

- Header: "Delivered!" (Win) or "Time's up!" (Fail), with an icon (flag for win, clock for fail) so it is not colour-only.
- Stars: 0-3 shown as filled/empty star icons with a count text "2 / 3 stars". Stars are awarded by the game rule in the brief (points scored, story 018); each star stands over the points it needs. A line under the stars gives the points and what the next star needed ("340 points - next star at 450"), and a line under it the deliveries and lost orders ("Pizzas delivered: 5 - orders lost: 1"). Empty stars use an outline shape so filled vs empty is not only a colour difference.
- Per-player stats, two columns labelled Driver and Cook with the device glyph:
  - Driver: crashes avoided, hardest bump count (optional), top speed or time on target (pick one, see Open question).
  - Cook: pizzas made, pizzas dropped or burned, deliveries boxed.
- Buttons and focus order: Retry (default), Change Seats, Main Menu. Retry has initial focus both on Win and on Fail, because the brief's loop is "they retry".
- After a shift of the tour (story 019): a line under the heading names it ("Naples - Shift 2: Busy Afternoon"); the result is saved the moment the shift ends; "NEW BEST!" stands by the star count when the stars beat the saved best, and "- most yet!" ends the deliveries line when the deliveries do; each city or shift the result opened is announced in a yellow ticket ("NEW SHIFT OPEN: Busy Afternoon", "NEW CITY OPEN: Rome"). Buttons: Next shift (shown, and the default, when the next shift is open; same seats, straight to its countdown), Retry (the default when there is no Next shift), Change Seats, Cities (back to the city select). Left/right walk the row and wrap. The next shift after a city's last is the next city's first.
- Input guard: End buttons ignore input for the first 0.7 s so a button mashed in the final seconds does not skip the results.
- Input: any joined device navigates; Enter/A confirms; Esc/B does nothing (no accidental exit).
- States: result reveal (stars pop in one by one, 0.25 s each; skipped by Confirm or with Reduce effects on), idle, loading.
- Bounce is allowed here (art bible 7 decision); reduce effects replaces bounce with fade.
- Existing text "Press Enter / Start to try again" is replaced by the Retry button and its glyph.

Open question for the game-designer: which driver stat is shown ("crashes avoided" exists in the brief; a second stat is optional).

## 7. Accessibility minimums

Tier: Standard (project-wide targets live in design/accessibility-requirements.md once written; this section is the per-flow minimum).

- Text size: menus and End screen 24 px body, 32 px headings at 1080p; gameplay HUD 24 px minimum, secondary text 18 px minimum (art bible 7). Values scale with the HUD size setting; menus do not scale below the Medium size.
- Contrast: ink (#1E1A2B) on cream (#F6E8C8) for all menu text (passes 4.5:1). Buttons: ink text on cream with a 3 px ink outline; focus state adds a thicker tomato-red outline (3:1 against the panel) and a pointer icon. Disabled controls use a dashed outline plus 60% opacity text and read "unavailable" via an icon.
- No colour alone: stars (shape fill), win/fail (icon and text), toggles (text "On"/"Off" plus a tick/cross icon), slider (numeric value), focus (outline and pointer), seats in Lobby (text label "Driver"/"Cook" plus icon), pressure state (timer thickening and tick, already in art bible 4).
- Colourblind backup cues: every warning pairs colour with an icon (triangle, ticket, flag) and a sound; menu states use shape and text. No new menu element uses red vs green to carry meaning (green is background only per the art bible).
- Motion and flashing: no flashing above 3 Hz anywhere; Reduce effects disables shake, hit-stop, grain, frame wobble, and bounce on menus. Countdown and End reveal respect the toggle.
- Input: every screen fully operable with keyboard only and with gamepad only (art bible 7). No hold-to-confirm; no double-click. Rebinding is out of scope for alpha and is logged as a known gap.
- Audio: the countdown and delivery chime also have visible on-screen cues; no spoken dialogue exists in the alpha, so subtitles are not needed (recorded as N/A).
- Timing: no menu has a timeout other than Boot; Pause has none.

## 8. Acceptance criteria

Checks are marked S (screenshot saved in production/qa/evidence/) or T (script or play-mode test).

Flow
- AC1 (T): Starting from Boot with no input, the Main Menu is reached within 2.5 s and the focused element is Play.
- AC2 (T): From Main Menu a scripted path Play, join two devices, Start reaches Run through Countdown with both seats kept; Esc in Lobby returns to Main Menu with seats cleared.
- AC3 (T): In a slot that has not seen it (story 037: `seenHowTo` in the slot's file), Play and the slot open How to Play, then the city select after Done, and mark the slot; a second Play in that slot goes straight to the city select.
- AC4 (S): Evidence screenshots exist for Boot, Main Menu, How to Play card 1-3, Settings, Lobby, Countdown, Pause, both confirm dialogs, End (Win and Fail).

Input
- AC5 (T): On Main Menu, Pause, End and Settings, Down/Up/Confirm/Back events from a simulated keyboard and from a simulated gamepad each reach every control and activate it (same reach test on two different gamepads).
- AC6 (T): Pause is opened by Esc (keyboard) and Start (gamepad) during Run and Countdown; ignored on End and Lobby.
- AC7 (T): With a gamepad joined as Cook and the keyboard as Driver, a gamepad press can resume a pause that the keyboard opened, and the reverse.

Pause
- AC8 (T): While paused `Time.timeScale == 0`, truck position and timer do not change over 2 s of real time; after Resume `Time.timeScale` equals the value stored on pause and the timer continues from where it stopped.
- AC9 (T): Restart confirm defaults to Cancel; Confirm returns to Countdown with timer reset and seats unchanged. Quit confirm defaults to Cancel; Confirm sets `timeScale == 1` and loads Main Menu.
- AC10 (S): Pause screenshot shows Resume focused with a visible focus outline and a pointer, and both halves dimmed.

Settings
- AC11 (T): Changing each of master, music, SFX, reduce effects, fullscreen and HUD size writes the matching PlayerPrefs key; restarting the play session restores the same values; deleting a key restores the default.
- AC12 (T): Reduce effects on: camera shake amplitude is 0, hit-stop duration is 0, grain and frame wobble components are disabled; pressure edge pulse becomes static. Off: all return.
- AC13 (T): Master at 0% makes the master mixer output at the minimum floor; at 100% it equals the SFX/music setting.

End screen
- AC22 (T, story 019): Play opens the city select (through the slot picker since story 037); an open shift loads the lobby with it; a shift's end saves its result and, when the next shift is open, Next shift is focused and starts it with the same seats; Back on the city select returns to the slot picker.
- AC23 (T, story 037): Play opens the slot picker, focused on the slot used last; a slot opens the city select with its stars; a run's stars land in the picked slot only; Delete asks first (Cancel default) and removes only that slot's file; Back returns to the Main Menu.
- AC14 (T): On both Win and Fail the focused element is Retry (Next shift after a tour shift whose next shift is open); Retry restarts with the same seats and devices (no Lobby visit); Change Seats opens Lobby; Main Menu loads Main Menu.
- AC15 (T): Confirm pressed within 0.7 s of the End screen opening does nothing.
- AC16 (S): End screenshot shows stars as filled/empty shapes with a "n / 3" text, two stat columns labelled with device glyphs, the points line and the deliveries line.
- AC17 (T): Star count shown equals the value computed by the existing star rule for the same run data (unit test below, on and above each target, in points).

Accessibility
- AC18 (S): Every screenshot in AC4 has no text below 18 px at 1080p (check by script on computed style) and no body text below 24 px on menus.
- AC19 (S): Greyscale pass of Main Menu, Pause and End screenshots: focused button, stars filled/empty and toggle state are still distinguishable.
- AC20 (T): Contrast of ink on cream, computed from the style values, is at least 4.5:1; focus outline against panel at least 3:1.
- AC21 (T): No UI animation in any screen exceeds 3 flashes per second; with Reduce effects on, no menu bounce animation runs.

## 9. Open items (for the user to veto)

1. HUD size setting is added beyond the user's list because the art bible requires 3 sizes.
2. Auto-pause on controller disconnect: assumed desirable.
3. Rebinding and subtitles are out of scope for alpha.
4. Driver stat on the End screen (see section 6).
5. Cook shout and horn have no menu role; unchanged.
