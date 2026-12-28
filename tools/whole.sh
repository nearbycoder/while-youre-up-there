#!/bin/bash
# The robot climbs the whole mountain without anything being put back, in four stretches at once.  -> LAB lines
R="$(cd "$(dirname "$0")/.." && pwd)"; i=0; for s in "0 16" "17 33" "34 50" "51 99"; do set -- $s; i=$((i+1)); (PROJ="$("$R/tools/twin.sh" whole$i)" LOG="$R/build/logs/whole$i.log" MAX=90 "$R/tools/unity.sh" Course.Whole -from $1 -to $2 > "$R/build/logs/whole$i.txt" 2>&1) & done; wait; cat "$R"/build/logs/whole?.txt | grep -E "FAIL|CHAIN|WHOLE|error CS"
