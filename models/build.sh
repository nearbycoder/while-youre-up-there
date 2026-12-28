#!/bin/bash
# Compiles the workshop against a Bloodshot checkout and writes build/models/*.bsm; Unity then bakes the soft shading in and packs them (tools/model.sh does both).
#   BLOODSHOT=<checkout> models/build.sh [names]
R="$(cd "$(dirname "$0")/.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; O="$R/build/models"; [ -d "$B" ] || git clone --depth 1 https://github.com/anomalyco/bloodshot "$B"; [ -d "$B/.toolchain" ] || (cd "$B" && ./scripts/bloodshot setup)
D="$B/src/examples/studies/wyut"; mkdir -p "$D" "$O"; rsync -a --delete --include '*.blood' --exclude '*' "$R/models/" "$D/"; cd "$B" && ./scripts/bloodshot build wyut || exit 1
if [ $# -gt 0 ]; then printf "%s\n" "$@"; else ./target/wyut . list 2>&1; fi | xargs -P 8 -n 1 ./target/wyut "$O" 2>&1
