#!/bin/bash
# Builds the player that tools/play.sh drives.
R="$(cd "$(dirname "$0")/.." && pwd)"; export PROJ="$("$R/tools/twin.sh" dev)" LOG="$R/build/logs/dev.log" WYUT_OUT="$R/build/out"; "$R/tools/unity.sh" Build.Dev
