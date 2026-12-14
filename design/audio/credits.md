# Audio credits

All shipped audio is CC0 / public domain (no attribution required; credited here anyway). Files live in
`PizzaCoop/Assets/Resources/Audio/`; `SfxBank` loads them by name and falls back to the code synth (`SfxSynth`) if one is missing.
The processing (mono, 44.1 kHz, pitch shifts, chime stacking for jingles) is `production/audio/build_audio.sh`; the loudness mix (per-category RMS targets, -1 dBFS limiter) is `production/audio/mix_levels.sh`, run after it.

| Game sound | Source | Author | Licence |
|---|---|---|---|
| UI move/select/back/toggle, tick, pickup, place, splat, oven ding, squeak, pause, bump, land (pitched down), Delivery/Win/Fail/Go/Boost jingles (stacked, pitched) | [Kenney Interface Sounds](https://kenney.nl/assets/interface-sounds) (mirror: github.com/Calinou/kenney-interface-sounds) | Kenney | CC0 |
| Crash | [Crash Collision](https://opengameart.org/content/crash-collision) | qubodup | CC0 |
| Honk | [Bicycle horn](https://opengameart.org/content/bicycle-horn) | AntumDeluge | CC0 |
| Engine loop | [Racing car engine sound loops](https://opengameart.org/content/racing-car-engine-sound-loops) (loop_1) | domasx2 | CC0 |
| Drive music | [Sunny City](https://opengameart.org/content/sunny-city) (bpm120) | MintoDog | CC0 |
| Menu music | [Quaint Town](https://opengameart.org/node/31877) (looping version) | neonarkade | CC0 |

Picked by name/description, not by ear: re-audition and swap any file by dropping a same-named one into the folder.
