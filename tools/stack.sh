#!/bin/bash
# Several turntables under each other: tools/stack.sh out oak pine bush   -> build/out.jpg
cd "$(dirname "$0")/.."; o=$1; shift; a=(); for m in "$@"; do a+=(-i build/shots/m_$m.jpg); done
ffmpeg -y -loglevel error "${a[@]}" -filter_complex "vstack=inputs=$#,scale=w='min(iw,1800)':h=-1" -q:v 3 build/$o.jpg
