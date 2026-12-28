#!/bin/bash
# Pictures of the mountain without opening a window: tools/shot.sh name=x,y,z,yaw,pitch[,fov[,evening 0..1[,clock]]] ...  -> build/shots/name.jpg
R="$(cd "$(dirname "$0")/.." && pwd)"; export PROJ="$("$R/tools/twin.sh" shot)" LOG="$R/build/logs/shot.log"; "$R/tools/unity.sh" Shot.Place -out "$R/build/shots" -views "$*" ${PHONE:+-phone 1} | grep -v "shot /"
