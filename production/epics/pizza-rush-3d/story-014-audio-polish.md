# Story 014: Audio polish — better files, fewer useless sounds, a proper mix

> **Epic**: Pizza Rush 3D
> **Status**: Ready
> **Layer**: Presentation
> **Type**: Visual/Feel
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-15

## Context

**GDD**: `design/game-brief.md`
**Requirement**: `Brief MVP feature 7` — Slapstick feedback (sound half), and the alpha's "polished game" goal

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.7.0f1 | **Risk**: LOW
**Engine Notes**: Sounds are CC0 files in `PizzaCoop/Assets/Resources/Audio/`, loaded by `SfxBank` (the code synth `SfxSynth` is only the fallback). Built and levelled by `production/audio/build_audio.sh` then `mix_levels.sh`; sources in `design/audio/credits.md`.

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Why this story exists

The first real-audio pass (Kenney UI sounds, qubodup crash, bicycle horn, domasx2 engine loop, MintoDog "Sunny City", neonarkade "Quaint Town") was chosen **by file name and description, never by ear**, and levelled by measurement only. It replaced a synth the person found "horrible", but nobody has judged it yet. This story is the listening pass: audition, replace what is weak, cut what is not used, and tune the mix in the running game.

## Acceptance Criteria

- [ ] **Audition every sound in the game** (play-through of menu, lobby, route, city, kitchen, end screen) and list each as keep / replace / cut in `design/audio/audition-notes.md`, with one line of why. Done by ear, in the build, with the person.
- [ ] **Better files for weak actions.** Every sound marked "replace" gets a better CC0 (or otherwise free-to-use, licence recorded) source. Candidates the first pass flagged as probably weak:
  - **Engine loop**: 0.67 s, pitch-shifted 0.7 to 2.1 — may buzz or loop audibly; find a longer, cleaner loop (or a pair crossfaded by speed).
  - **Honk**: a toy bicycle horn — check it suits a truck, find a funnier or fuller horn if not.
  - **Crash**: one 0.6 s impact for every crash severity — consider a light, medium and heavy variant.
  - **Win / Fail / Go / Boost / Delivery**: stacked-and-pitched UI chimes, not authored jingles — find real stingers or short fanfares.
  - **Bump / Land**: the same drop sample pitched down — find real thuds.
  - **Music**: no Italian flavour was available as CC0; look again (tarantella, accordion, mandolin) and check the loop points of both tracks. Consider a separate end-screen or final-lap track ("Sunny City — climax" is already downloaded).
- [ ] **Cut or wire the unused sounds.** `Honk`, `Place`, `OvenDing` and `Boost` have no call site in code. For each, either wire it to its action (a honk button for the driver, the oven ready, placing a topping, Rush boost) or delete the enum value, its file and its synth. Dead sounds are not shipped.
- [ ] **Remove the dead synth if the fallback is no longer wanted.** If every sound has a file, decide whether `SfxSynth.cs`, the `tools/audio/AudioLab` tool and the Warmup render task stay as a fallback or go (the person decides; record it).
- [ ] **Mix by ear in the game.** Starting from `mix_levels.sh` (gameplay events about -14 dB RMS, engine -16, drive music -24, menu music -22), adjust until, in a real run: crashes, deliveries and countdown cut through the engine and music; the engine never masks a crash; music never fights UI feedback; nothing clips with both players' sounds at once. Final targets are written in `mix_levels.sh` and nothing else needs hand edits.
- [ ] **Two-player check.** Both seats' sounds are audible together (the voice pool is 10): no important sound is stolen by a burst of minor ones (e.g. splats). Raise the pool or give the pool priorities if it is.
- [ ] **Variation.** Repeated sounds (pickup, splat, bump, UI move) do not sound machine-gunned: several variants or pitch variation per sound.
- [ ] **Settings.** The Music and SFX sliders in Settings, at their defaults, give the intended mix; at 0 they silence their group; at max nothing distorts.
- [ ] **Credits stay true.** `design/audio/credits.md` lists the source and licence of every shipped file, with no gaps after replacements. Anything not CC0 (e.g. CC-BY) has its attribution shown (credits screen or readme).
- [ ] **Loudness report.** After the final mix, the measured RMS and peak of every file is recorded in `design/audio/mix-report.md`; no peak above -1 dBFS.

---

## Implementation Notes

- Free sources already checked: Kenney (kenney.nl blocks scripts, use the GitHub mirrors), OpenGameArt (licence is shown on each page; the file URLs are in the page HTML), Freesound needs a login, so not scriptable.
- Keep the tooling: `build_audio.sh` builds files from raw downloads (kept in the scratchpad, so re-download from `credits.md`), `mix_levels.sh` applies the loudness table. The portable ffmpeg comes from `pip install imageio-ffmpeg`.
- The in-engine multipliers matter for the mix: music source x0.6 (`AudioDirector`), engine volume 0.12 (idle) to 0.3 (top speed) in `TruckAudio`, crash 1.0, land 0.7, pickup 0.7. Prefer changing these in the prefabs to rebalance live; keep the file levels consistent.
- Music is large (about 4.4 MB for two tracks); watch the build size if more are added (Vorbis quality in `mix_levels.sh`).
- A shared-state trap, already fixed once: do not disable the shared Menu input actions from a screen's `OnDisable`.

---

## Out of Scope

- Voice lines, the cook's grunts and yells, a "shout" feature.
- Adaptive or layered music, music that follows speed or the timer.
- 3D positional audio, doppler, reverb zones, a mixer asset with snapshots (unless the person asks).
- A new original soundtrack (commissioned or composed).

---

## Files

*Written*:
- PizzaCoop/Assets/Resources/Audio/ (23 files), PizzaCoop/Assets/Scripts/Audio/SfxBank.cs (loads files first, synth fallback)
- production/audio/build_audio.sh, production/audio/mix_levels.sh, design/audio/credits.md

*To come*: design/audio/audition-notes.md, design/audio/mix-report.md, replacement files, call-site wiring or deletion of Honk / Place / OvenDing / Boost.

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Visual/Feel
**Required evidence** (at `qa.level: minimal` tests are waived, the look and sound are not):
- `design/audio/audition-notes.md` with the person's keep / replace / cut verdicts.
- `design/audio/mix-report.md` (measured levels) and a playtest note: does the mix read in a real two-player run?
- Existing EditMode and PlayMode suites still pass (the flow tests use the audio director).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/pizza-rush-3d/story-008-destination-marker-and-deliveries.md`, `production/epics/pizza-rush-3d/story-006-crash-chaos.md`
- Unlocks: None

## Calls beyond the design
- First-pass sources and the loudness targets in `mix_levels.sh` were chosen without listening · pending the audition above · 2026-12-15
