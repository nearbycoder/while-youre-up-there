#!/bin/bash
# tools/course.sh [region or step,...] [-trace]: the robot tries the course, each step on its own.
R="$(cd "$(dirname "$0")/.." && pwd)"; export PROJ="$("$R/tools/twin.sh" course)" LOG="$R/build/logs/course.log"; if [ $# -gt 0 ]; then "$R/tools/unity.sh" Course.Run -only "$@"; else MAX=120 "$R/tools/unity.sh" Course.Run; fi | grep -v "Importing\|TryEnsure" | cut -c1-${W:-420}
