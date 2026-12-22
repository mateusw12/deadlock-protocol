#!/bin/bash
# run.sh <mode shape|fast|full> ids...   (one Blender at a time, WPN_THREADS threads, default 6)
cd "$(dirname "$0")"; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"; m=$1; shift
for i in "$@"; do
  "$B" -b --factory-startup -t ${WPN_THREADS:-6} --python weapons.py -- $i $m 2>&1 | grep --line-buffered -E "TRIS|BAKE|EXPORT|Error|error|line|culled" | sed -u "s/^/$i: /"
done
exit 0
