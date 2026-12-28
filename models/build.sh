#!/bin/bash
# Compiles the workshop against a Bloodshot checkout and writes game/Assets/Resources/Models/*.bsm.   BLOODSHOT=<checkout> models/build.sh [names]
R="$(cd "$(dirname "$0")/.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; [ -d "$B" ] || git clone --depth 1 https://github.com/anomalyco/bloodshot "$B"; [ -d "$B/.toolchain" ] || (cd "$B" && ./scripts/bloodshot setup)
D="$B/src/examples/studies/wyut"; mkdir -p "$D" "$R/game/Assets/Resources/Models"; rsync -a --delete --include '*.blood' --exclude '*' "$R/models/" "$D/"; cd "$B" && ./scripts/bloodshot build wyut && { if [ $# -gt 0 ]; then printf "%s\n" "$@"; else ./target/wyut . list 2>&1; fi; } | xargs -P 8 -n 1 ./target/wyut "$R/game/Assets/Resources/Models" 2>&1
