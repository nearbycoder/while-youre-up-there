#!/bin/bash
# Builds models, bakes them and photographs each from all sides: tools/model.sh doug car        pictures in build/shots/m_<name>.jpg
#   ZOOM="doug:head" adds close-ups of one node; RES=1400; VIEWS="180,10 90,10" (yaw,pitch)
R="$(cd "$(dirname "$0")/.." && pwd)"; if [ -z "$NOBUILD" ]; then "$R/models/build.sh" "$@" || exit 1; fi; "$R/tools/unity.sh" Bake.Turn -names "$(echo "$@" | tr ' ' ',')" ${ZOOM:+-zoom "$ZOOM"} ${VIEWS:+-views "$VIEWS"} ${RES:+-res "$RES"} ${MOOD:+-mood $MOOD} ${TURN:+-turn $TURN} ${LIST:+-list 1}
