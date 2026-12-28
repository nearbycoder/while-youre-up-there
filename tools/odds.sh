#!/bin/bash
# tools/odds.sh [clumsiness 1] [tries 12]: somebody clumsy on the whole mountain, four at a time, and what it adds up to.
R="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$R/build/odds"; rm -f "$R"/build/odds/*.txt; for i in 1 2 3 4; do (P="$("$R/tools/twin.sh" whole$i)"; PROJ="$P" LOG="$R/build/logs/odds$i.log" MAX=200 "$R/tools/unity.sh" Course.Clumsy -from $(((i-1)*16)) -to $((i*16-1)) -clumsy ${1:-1} -tries ${2:-12} > "$R/build/odds/$i.txt") & done; wait; grep -h "error\|xception" "$R"/build/odds/*.txt | head; python3 "$R/tools/odds.py" "$R"/build/odds/*.txt
