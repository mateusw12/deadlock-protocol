#!/bin/bash
# pv.sh <id> <views> : studio and first-person renders into $WPN_SCRATCH
cd "$(dirname "$0")"; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"
"$B" -b --factory-startup -t ${WPN_THREADS:-6} --python preview.py -- $1 $2 2>&1 | grep -E "Error|line "
exit 0
