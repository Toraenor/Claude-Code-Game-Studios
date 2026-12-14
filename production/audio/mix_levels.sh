#!/bin/bash
# Final loudness mix. Run after build_audio.sh. Sets each file to a target RMS (dBFS) with a -1 dBFS peak limiter.
# Hierarchy (effective, after the in-engine multipliers: music x0.6, engine 0.12-0.3):
#   gameplay events  ~ -14..-19   (crash, honk, delivery, win/fail, countdown, pickups)  <- must stand out
#   engine bed       ~ -26 top    (TruckAudio volume 0.3 on a -16 file)
#   music            ~ -28        (drive -24 file x0.6; menu -22 file x0.6 -> -26)
#   menu UI          ~ -22..-26
set -e
F=$(cat "${FFPATH_FILE:-C:/Users/Admin/AppData/Local/Temp/claude/s/001842022781/scratchpad/ffpath}")
D="${1:-/c/Users/Admin/Documents/GitHub/Claude-Code-Game-Studios/PizzaCoop/Assets/Resources/Audio}"
T=$(mktemp -d)
rms() { "$F" -nostdin -hide_banner -i "$1" -af astats=measure_overall=RMS_level:measure_perchannel=none -f null - 2>&1 | grep 'RMS level' | tail -1 | grep -oE -- '-?[0-9.]+$'; }
mixone() { # file target
  local f="$D/$1" t="$2" ext="${1##*.}" cur g codec
  cur=$(rms "$f"); g=$(python -c "print(round($t-($cur),2))")
  if python -c "import sys; sys.exit(0 if abs($g)<0.3 else 1)"; then printf "%-18s %6s dB RMS (already at target)\n" "$1" "$cur"; return 0; fi
  case $ext in wav) codec="-c:a pcm_s16le";; ogg) codec="-c:a libvorbis -q:a 5";; mp3) codec="-c:a libmp3lame -q:a 2";; esac
  "$F" -nostdin -y -hide_banner -loglevel error -i "$f" -af "volume=${g}dB,alimiter=limit=0.89:level=disabled" $codec "$T/out.$ext"
  cp "$T/out.$ext" "$f"
  printf "%-18s %6s -> %6s dB RMS (gain %s)\n" "$1" "$cur" "$(rms "$f")" "$g"
}
while read -r name target; do [ -n "$name" ] && mixone "$name" "$target"; done <<'T'
music_drive.ogg -24
music_menu.mp3 -22
engine.wav -16
sfx_Crash.wav -13
sfx_Honk.wav -14
sfx_Delivery.wav -14
sfx_Win.wav -14
sfx_Fail.wav -15
sfx_Go.wav -14
sfx_Boost.wav -16
sfx_OvenDing.wav -15
sfx_Pickup.wav -17
sfx_Splat.wav -17
sfx_Tick.wav -17
sfx_Land.wav -18
sfx_Place.wav -19
sfx_Bump.wav -19
sfx_Squeak.wav -19
sfx_Pause.wav -20
sfx_UiSelect.wav -22
sfx_UiToggle.wav -22
sfx_UiBack.wav -23
sfx_UiMove.wav -26
T
rm -rf "$T"
