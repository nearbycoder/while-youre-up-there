#!/bin/bash
# tools/lab.sh [names] [-trace]: the physics lab, one Unity process, everything in a couple of seconds once it is up.
R="$(cd "$(dirname "$0")/.." && pwd)"; export PROJ="$("$R/tools/twin.sh" lab)" LOG="$R/build/logs/lab.log"; if [ $# -gt 0 ]; then "$R/tools/unity.sh" Lab.Run -only "$@"; else "$R/tools/unity.sh" Lab.Run; fi | grep -v "Importing\|TryEnsure" | cut -c1-${W:-230}
