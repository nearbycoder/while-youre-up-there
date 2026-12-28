#!/bin/bash
# trailer/sheets.sh out.jpg name...: the contact sheets of these shots under each other, in the order given
cd "$(dirname "$0")/../build/pre"; O=$1; shift; I=(); for n in "$@"; do I+=(-i "$n.jpg"); done; ffmpeg -y -v error "${I[@]}" -filter_complex "vstack=inputs=$#" -q:v 3 -frames:v 1 "$O"
