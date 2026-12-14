#!/usr/bin/env bash
# Usage: tools/blender/build.sh <asset> [--no-preview]   (asset = file name in tools/blender/assets/, no .py)
# Blender is found via $BLENDER, else the standard Windows install, else PATH.
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
B="${BLENDER:-}"
[ -z "$B" ] && [ -x "/c/Program Files/Blender Foundation/Blender 4.2/blender.exe" ] && B="/c/Program Files/Blender Foundation/Blender 4.2/blender.exe"
[ -z "$B" ] && B="$(command -v blender || true)"
[ -z "$B" ] && { echo "Blender not found: set BLENDER=<path to blender.exe>"; exit 1; }
"$B" --background --python "$HERE/build.py" -- "$@"
