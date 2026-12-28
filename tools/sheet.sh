#!/bin/bash
# A contact sheet: tools/sheet.sh out.jpg a.jpg b.jpg ...  (two across)
o="$1"; shift; a=(); f=""; l=""; n=0; for i in "$@"; do a+=(-i "$i"); f+="[$n:v]scale=960:540[v$n];"; l+="$((n%2*964))_$((n/2*544))|"; n=$((n+1)); done; in=""; for ((k=0;k<n;k++)); do in+="[v$k]"; done; ffmpeg -loglevel error -y "${a[@]}" -filter_complex "$f${in}xstack=inputs=$n:layout=${l%|}:fill=black" -frames:v 1 -update 1 -q:v 3 "$o"
