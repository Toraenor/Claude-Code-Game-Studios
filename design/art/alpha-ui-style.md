# Alpha UI Style: Pizza Rush 3D

> Owner: art-director. Date: 2026-12-14. Implements art-bible Sections 1, 3, 4, 7 for code-built UI Toolkit.
> Written without the user available. Assumptions are marked **[A]** and are cheap to revisit.
> Rule of the whole UI: *a cream paper sticker with a thick ink outline and a hard offset shadow*. Flat fills, no gradients, no soft blur.

## 1. Tokens

| Token | Hex | Use |
|---|---|---|
| `panel` | #F6E8C8 | Panel fill (bible Cream) |
| `panel-alt` | #EBD8AE | Inset rows, input wells, odd list rows |
| `ink` | #1E1A2B | Outlines, hard shadow, all text on cream |
| `shadow` | #1E1A2B at 100% | Offset duplicate element (HUD: 70%) |
| `text` | #1E1A2B | Body text on cream (contrast about 13:1) |
| `text-inverse` | #FFF6DE | Text on tomato / ink / blue fills |
| `accent` | #D8402E | Primary button, urgency edge, title lockup |
| `accent-dark` | #A82E20 | Pressed accent, accent text on cream (about 5:1) |
| `nav` | #2E9BE0 | Objectives, destination arrow, focus ring fill |
| `success` | #FFD23F | Reward, delivered, win banner (ink text on top) |
| `danger` | #B3261A | Fail text, error. Never hazard orange |
| `warning` | #FF8A1F | Hazard warning icons only (per bible), always with triangle plus ink stripe |
| `disabled-fill` | #D9CCAE | Disabled panel/button fill |
| `disabled-text` | #7A7160 | Disabled text (decorative status, not required reading) |
| `scrim` | #1E1A2B at 60% | Full-screen dim behind modals. Fail: #2A1F4A at 70% |

**Type** (1080p reference; scale with HUD-scale setting 1.0 / 1.25 / 1.5 via a root multiplier).

| Role | px | Weight | Notes |
|---|---|---|---|
| Title | 120 | Bold/Black | Lockup only, tomato with ink outline |
| H1 | 56 | Bold | Screen headings, timers, big numerals |
| Body | 30 | Bold-ish (semi) | Menu text, order lines |
| Small | 24 | Regular/Bold | Hints. Gameplay HUD minimum 24, secondary 18 (bible 7) |

**Font (one, shipped with the game)**
- Chiron GoRound TC ExtraBold for everything: title, headings, numerals and body. Size and colour set the roles apart. Rounded, and chosen for language coverage: all European Latin languages, Turkish, Vietnamese, Cyrillic, Simplified and Traditional Chinese, Japanese, Korean.
- Not in the font: Arabic, Hebrew, Thai, Hindi and accented Greek. Unity falls back to the player's Windows fonts for those; add a matching fallback font before translating to one of them. Chinese characters have Hong Kong / Taiwan shapes, so a Japanese or Simplified Chinese reader will find some slightly foreign.
- Never build a font from the player's installed fonts: that is what came out garbled or blank in about 1 launch in 16 (evidence: `production/qa/evidence/bug-garbled-ui-text/`).
- Source and licence: `PizzaCoop/Assets/Fonts/ChironGoRoundTC/`. Asset: `PizzaCoop/Assets/Resources/Fonts/UiFont.asset`, rebuilt with the menu PizzaRush/Bake UI Font (`UiFontBuilder.cs`), loaded by `UiTheme.FontDef()`.
- Line height is 1.16 em, set by the bake (the font's own 1.45 stretches every panel).
- Text outline: set `-unity-text-outline-width: 3px; -unity-text-outline-color: ink` on numerals and the title when the font supports it. If it does not render, fake it: stack 4 label copies offset (+-2, +-2 px) in ink under the real label (one helper `OutlinedLabel`).
- Letter-spacing +1 to +2 px on title and H1 for a chunky sign-painter feel.

## 2. Panel and button anatomy

**Panel** (build as 2 sibling elements in a wrapper: shadow then face)
- Face: `panel` fill, border 4px `ink` on all sides, radius 28px (min 25% of the height for short elements: radius = min(28, height*0.5) for pills).
- Shadow element: same size and radius, fill `ink`, positioned +8px right, +8px down (HUD pieces: +5/+5). No blur, no opacity gradient.
- Padding 24px; gap between children 16px. Dividers: 3px `ink` line with round ends, or `panel-alt` bands.
- Optional rim highlight: 3px inner top line `#FFF6DE` (child element inside, inset 6px). Skip on HUD.
- Tilt: world props lean 5-8 degrees; menus may rotate a title or ticket -2 to -3 degrees, never body text.
- Ticket (orders): panel with a perforated top edge: a row of 10px `ink` circles overlapping the top border, same colour as the scrim behind is NOT needed; use `panel-alt` dots. Hero pizza icon at left.

**Button** (same face+shadow construction, height 84px menu / 64px HUD, radius = height/2)

| State | Face | Border / shadow | Extra (non-colour cue) |
|---|---|---|---|
| Idle | `accent` (primary) or `panel` (secondary) | 4px ink, shadow +8/+8 | Label `text-inverse` on accent, ink on panel |
| Hover | Lighten 6% | same | Raise: translate -2px |
| Focus (keyboard/gamepad) | unchanged fill | Outer 6px `nav` ring spaced 4px outside the border, plus a 14px ink-outlined chevron pointer `>` left of label that bobs 6px at 2 Hz (static when reduce-effects) | Scale 1.06, shadow grows to +12/+12. Focus is readable in greyscale: size, ring, pointer |
| Pressed | `accent-dark` / `panel-alt` | Shadow collapses to +2/+2 | Face translates +6/+6 so it sits "on the page"; scale 0.97 |
| Disabled | `disabled-fill` | 3px border `disabled-text`, no shadow | Label `disabled-text` plus 3px diagonal strike icon-free: dashed border (use two 8px-dash pseudo bars) so it is not colour alone |

- Every focusable element needs a visible focus style. Tab order must be explicit; first focus on open is the primary action.
- Hit area at least 64x64 px.

## 3. Main menu composition

- **Backdrop:** the real truck parked on the street, three-quarter front view, warm low-sun rim. Slow orbit: 20 degrees arc, about 90 s per half-sweep, ease in/out, pitch 8-10 degrees, distance so the truck fills about 40% of the frame height and sits right of centre. Use the Atmosphere `Menu` preset (long peach fog, gold light, gradient sky). Idle life: truck sign gently bobbing is optional; no particles. Reduce-effects: freeze the orbit on a fixed camera angle.
- **Scrim:** none on the backdrop. Only a soft 25% ink vignette along the left edge behind the menu column so panels separate (flat linear band, no blur).
- **Title lockup (top-left, x=96, y=80):** "PIZZA" on line 1, "RUSH" on line 2 at 120px, display font. Fill `accent`, 6px `ink` outline, hard shadow +8/+8 in `ink`. "RUSH" is 1.15x larger than "PIZZA" and rotated -3 degrees. Below, a `success` pill (radius full, 4px ink border) reading "3D" or the mode tag at H1/2 size. A slice icon (triangle with 3 pepperoni dots, ink-outlined) tucked beside "RUSH". Under the lockup, small text "Drive. Cook. Deliver." at 30px `text-inverse` with an ink outline [A].
- **Menu column (left, under lockup):** one stacked list of buttons, width 520px, gap 20px: Play (primary, accent), Join / Players, Options, Quit (secondary, cream). Panel behind them is optional; prefer free-standing buttons to keep the truck visible.
- **Join screen:** same backdrop. One cream panel centred-left, 640px wide, with 2 player slots as ticket rows (icon: wheel for Driver, chef hat for Cook; label; ready tick as `success` pill with check, plus the word "READY"). Footer hint line in Small.
- **Footer:** version/credits in Small, `text-inverse` with ink outline, bottom-left.

## 4. Motion (consistent with bible Section 7 decision)

- **Bounce is for non-urgent UI only:** menus, join slots, tickets arriving, end screen. **Never** on timer, destination arrow, hazard warnings, speed readouts.
- Panel pop-in: scale 0.85 -> 1.12 -> 1.0 over 280 ms (ease-out then settle at 160 ms), opacity 0 -> 1 in first 100 ms. About 15% squash read. Stagger siblings by 60 ms.
- Panel out: scale 1.0 -> 0.9, opacity -> 0 in 140 ms, no bounce.
- Screen transition: scrim fades 0 -> 60% in 200 ms; wipe is not allowed. Max total transition 400 ms; input is accepted immediately.
- Button: hover/focus 90 ms ease-out; press 60 ms. No looping animation except the focus pointer bob.
- Ticket complete: perforation flick, tear off up-right, rotate +8 degrees, 220 ms, opacity out.
- Urgent HUD: value changes snap in 1 frame; at most a 120 ms colour/weight flash with no scale. Pressure edge pulse is the single permitted looping HUD animation: at most 2 Hz (limit 3 Hz), paired with timer-pill border thickening 4 -> 7 px.
- **Reduce effects:** disables all overshoot and scale animation (use 120 ms linear fades), the focus pointer bob, the edge pulse animation (static thick edge instead), the orbit camera, title wobble. Everything stays fully usable.
- Drive all animation from one `UiMotion` helper reading the setting so no element can forget it.

## 5. HUD styling rules

General: HUD is flatter than menus (shadow +5/+5, 70% ink). Min text 24px, keep corners rounded, 4px ink border on hero numbers, 3px elsewhere. Icons: chunky filled flat shapes, 3px ink outline (triangle = hazard, ticket = order, flag = destination). Each split half is about 960x1080; keep 32px safe margin from the half's edges. Never use more than 3 panels per half on screen.

- **Driver HUD:** timer = the biggest element: top-centre pill, 56px display numerals with outline, `panel` fill; under 15 s border goes `accent`, thickens, adds a clock icon. Destination arrow: 120px filled `nav` arrow with ink outline plus distance in 30px, near top-centre below the timer, steady (no bounce), rotates smoothly. Hazard warning: angular `warning` triangle with ink chevron stripe at screen edge side of the hazard, 96px, appears with 1-frame snap. Speed/damage: small panel bottom-right, optional.
- **Delivery HUD (cook/hand-off, flag prompts):** held-item prompt: one rounded `panel` chip bottom-centre with item icon and verb ("PLACE", "GRAB") plus the gamepad/keyboard glyph in a 3px ink circle. Beacon-blue only for destination elements. A delivered pop: `success` pill "+Delivered" 600 ms, may bounce (one-off reward, non-urgent).
- **Order board (cook half, most prominent):** a vertical stack of up to 4 tickets at left, each 360x120 with perforated top, pizza icon, ingredient chips (icon plus count, never colour alone), and a thin time bar (pill, `panel-alt` track, `accent` fill with a notch every 25%). Newest ticket pops in with bounce; near-expiry ticket gets a 4 -> 7px `accent` border and a small clock icon, not a pulse. Completed tickets tear off.
- **End screen:** full-screen scrim, one large panel (up to 900px wide) centred, H1 heading, score numerals 56px, a stat table with `panel-alt` rows, two buttons (Retry primary, Menu secondary), pop-in with bounce.
  - **Win mood:** scrim ink 50%, panel `panel` with a `success` header band, gold rim line, confetti-less: 6 flat butter-yellow stars/slices that rise and fade (skipped under reduce-effects). Backdrop lighting warm. Heading "DELIVERED!".
  - **Fail mood:** scrim #2A1F4A at 70% (cool violet), panel slightly tilted -1.5 degrees, heading in `danger` over cream with a downward chevron icon, stats unchanged in layout. No shake. Heading "BURNT TO A CRISP" or similar [A, copy is for the designer]. Retry stays the focused button so the loop is fast.
- Don't use orange outside hazard markers. Don't put green anywhere. Don't use pure black or white.

## 6. Sound style notes (UI and gameplay SFX; procedural synthesis)

1. **UI move/focus:** one soft marimba tick (sine plus a short 2nd harmonic, about 80 ms, pitch around C5-E5), very low attack click. Up/down moves nudge pitch by a major second for orientation.
2. **UI confirm / back:** confirm = two-note rising pluck (G4 to C5, Karplus-Strong, 150 ms, warm damped). Back = single lower pluck with a downward slide. Never harsh or digital beeps.
3. **Pop-in / ticket arrive:** short bubbly "bloop" (sine with a quick 200-to-400 Hz upward pitch sweep, 120 ms), echoing the overshoot bounce. Ticket tear-off: a papery noise burst with bandpass sweep, 100 ms, plus a tiny tick.
4. **Delivery chime / reward:** bright three-note marimba arpeggio (C5-E5-G5 or higher), light shimmer tail 400 ms, in the butter-yellow register. Distinct from hazard sounds (bible 4: distinct delivery chime).
5. **Truck:** tyre squeak = filtered noise with a rising-then-falling high-Q resonance (rubber chirp, 150-250 ms) on hard turns; honk = two detuned square/saw cartoon horn tones (about 330 and 392 Hz), fat, slightly flat, 250 ms, with a squeezy pitch droop at the end. Engine is a low soft putter, not a roar.
6. **Hazard / fail:** hazard proximity = a short muted woodblock double knock, rising in rate as the truck nears (not a siren). Fail = descending three-note trombone-like "wah-wah" slide (sawtooth through lowpass, 500 ms) ending on a soft thud, so the mood is slapstick rather than punishing. Win stinger = marimba flourish plus a cheerful short horn. All timbres stay warm, rounded, with minimal high-frequency content so they sit under the cel visuals.

## Implementation notes

- One `UiTheme` static class holds the tokens above (Color, Font, sizes); no hex literals elsewhere.
- Helpers: `Panel(content)`, `Button(label, kind)`, `OutlinedLabel`, `Ticket()`, each building the face+shadow pair.
- Check greyscale and deuteranopia on every screen before sign-off; focus state and every status must be readable without hue.
- Out of scope here: layout of settings screen, localisation. Font licence: `design/art/font-credits.md`.
