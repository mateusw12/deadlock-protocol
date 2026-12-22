#!/usr/bin/env bash
# Exporta as fases, gira os céus e pré-calcula a luz. Uso: bash tools/bake.sh [amostras] [fases...]
set -e
B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.2/blender.exe}"
SPP="${1:-24}"; shift || true
LEVELS=("$@"); [ ${#LEVELS[@]} -eq 0 ] && LEVELS=(warehouse station city lab port)
mkdir -p tools/_cache public/assets/lightmaps
npx esbuild tools/export_levels.ts --bundle --platform=node --format=cjs --outfile=tools/_cache/export.cjs --log-level=error && node tools/_cache/export.cjs
"$B" -b -t 4 --python tools/blender/sky.py 2>&1 | grep -E "SKY|Error" || true
one() {
  "$B" -b -t "${T:-11}" --python tools/blender/bake.py -- "$1" "$SPP" 2>&1 | grep -E "^BAKE|Error" || true
  python -c "from PIL import Image; Image.open('tools/_cache/$1_lm.png').convert('RGB').save('public/assets/lightmaps/$1.webp', quality=92, method=4)"
}
export -f one; export B SPP T
printf '%s\n' "${LEVELS[@]}" | xargs -P 2 -I{} bash -c 'one {}'
