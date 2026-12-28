#!/bin/bash
# Several plays at once, then one contact sheet of what they saw: tools/quick.sh sheet.jpg "script" ["script" ...]   (each script's pictures in its own order)
cd "$(dirname "$0")/.."; o="$1"; shift; n=0; f=(); for s in "$@"; do n=$((n+1)); tools/play.sh "$s" $FLAGS > "build/play/$n.txt" & for w in $(echo "$s" | tr ';' '\n' | awk '$1=="shot"{print $2}'); do f+=("build/play/$w.jpg"); rm -f "build/play/$w.jpg"; done; done; wait; for ((i=1;i<=n;i++)); do cat "build/play/$i.txt"; done; tools/sheet.sh "build/play/$o" "${f[@]}"
