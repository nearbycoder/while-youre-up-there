#!/bin/bash
# Run an editor method without a window: tools/unity.sh Lab.Run -only lean      PROJ=<copy of game/> uses another copy, LOG=<file> another log.
R="$(cd "$(dirname "$0")/.." && pwd)"; P="${PROJ:-$R/game}"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/game/ProjectSettings/ProjectVersion.txt"); L="${LOG:-$R/build/logs/$1.log}"; mkdir -p "$(dirname "$L")"
"${UNITY:-/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity}" -batchmode -quit -projectPath "$P" -executeMethod "$1" -logFile "$L" "${@:2}"; X=$?
grep -aE "error CS|^LAB|^T |^BUILD|^SETUP|^PLAY|Shader error|Exception:|executeMethod" "$L" | sort -u -s -k1,1 -k2 | head -5 >/dev/null; grep -aE "error CS|^LAB|^T |^BUILD|^SETUP|^PLAY|Shader error|Exception|Aborting" "$L" | awk '!s[$0]++' | head -${MAX:-60}; echo "exit $X"; exit $X
