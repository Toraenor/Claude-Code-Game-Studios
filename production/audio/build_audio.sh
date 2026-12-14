set -e
F=$(cat ffpath); R="$PWD/dl/raw"; K=$(ls -d $PWD/dl/ki/addons/*/); O=/c/Users/Admin/Documents/GitHub/Claude-Code-Game-Studios/PizzaCoop/Assets/Resources/Audio
mkdir -p "$O" tmp; rm -f "$O"/*.wav "$O"/*.ogg "$O"/*.mp3
ff() { "$F" -y -hide_banner -loglevel error "$@"; }
# normalise a file to peak -3 dB, mono 44.1k wav ($1 in, $2 name, $3 extra filter)
norm() { local in="$1" out="$O/$2.wav" extra="${3:-anull}"
  ff -i "$in" -ac 1 -ar 44100 -af "$extra" tmp/n.wav
  local mx=$("$F" -hide_banner -i tmp/n.wav -af volumedetect -f null - 2>&1 | grep -oE 'max_volume: -?[0-9.]+' | grep -oE -- '-?[0-9.]+$')
  local g=$(python -c "print(round(-3.0-($mx),2))")
  ff -i tmp/n.wav -af "volume=${g}dB" "$out"; }
norm $K/click_003.wav sfx_UiMove
norm $K/select_002.wav sfx_UiSelect
norm $K/back_001.wav sfx_UiBack
norm $K/toggle_002.wav sfx_UiToggle
norm $K/tick_001.wav sfx_Tick
norm $K/confirmation_002.wav sfx_Pickup
norm $K/drop_002.wav sfx_Place
norm $K/drop_004.wav sfx_Splat
norm $K/bong_001.wav sfx_OvenDing
norm $K/error_001.wav sfx_Squeak
norm $K/open_001.wav sfx_Pause
norm $K/drop_001.wav sfx_Bump "asetrate=44100*0.8,aresample=44100"
norm $K/drop_003.wav sfx_Land "asetrate=44100*0.7,aresample=44100"
norm $R/qubodup-crash.ogg sfx_Crash
norm $R/bicycle-horn-1.wav sfx_Honk
norm $R/loop_1_0.wav engine
# jingles built from real samples: staggered rising confirmation chimes
jingle() { local name=$1; shift; local ins=() fl="" n=0 d
  for spec in "$@"; do f=${spec%%:*}; rest=${spec#*:}; delay=${rest%%:*}; rate=${rest#*:}
    ins+=(-i "$K/$f.wav"); fl+="[$n:a]asetrate=44100*$rate,aresample=44100,adelay=${delay}|${delay}[a$n];"; n=$((n+1)); done
  mix=""; for ((i=0;i<n;i++)); do mix+="[a$i]"; done
  ff "${ins[@]}" -filter_complex "${fl}${mix}amix=inputs=$n:normalize=0,aresample=44100" -ac 1 tmp/j.wav
  local mx=$("$F" -hide_banner -i tmp/j.wav -af volumedetect -f null - 2>&1 | grep -oE 'max_volume: -?[0-9.]+' | grep -oE -- '-?[0-9.]+$')
  ff -i tmp/j.wav -af "volume=$(python -c "print(round(-3.0-($mx),2))")dB" "$O/$name.wav"; }
jingle sfx_Delivery confirmation_003:0:1.0 confirmation_003:110:1.26 confirmation_003:220:1.5
jingle sfx_Win confirmation_001:0:1.0 confirmation_001:140:1.26 confirmation_001:280:1.5 confirmation_001:420:2.0 glass_003:420:1.0
jingle sfx_Fail error_004:0:1.0 error_004:180:0.84 error_004:360:0.7
jingle sfx_Go confirmation_004:0:1.5 confirmation_004:90:2.0
jingle sfx_Boost maximize_005:0:1.0 maximize_005:70:1.5
# music: copy as-is
cp "$R/sunny_city_bpm120_0.ogg" "$O/music_drive.ogg"
cp "$R/quaint_town_loop.mp3" "$O/music_menu.mp3"
ls -la "$O"
