#!/bin/bash
# batch.sh ids... : full bake + slimming + previews, one after the other
cd "$(dirname "$0")"; M=../../../public/assets/models/weapons
for k in "$@"; do
  bash run.sh full $k | grep -E "TRIS|EXPORTED|rror|line"; case $k in knife|karambit) q="80 74 82 1024"; v=fp,arm_left,arm_right,l34,r34;; *) q="82 76 84"; v=fp,fpads,arm_l34,arm_r34,l34,r34;; esac
  python slim.py $M/$k.glb $q | tail -1
  bash pv.sh $k ${VIEWS:-$v}; echo "DONE $k"
done
