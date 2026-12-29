#!/usr/bin/env bash
# Um de cada vez: lock.sh <nome> <comando...>. Nomes: build (dotnet), heavy (Blender e Editor: importar, recompilar, capturar, jogar).
# A máquina tem 16 GB; dois trabalhos pesados juntos derrubam o Editor.
D="${TMPDIR:-/tmp}/deadlock-lock-$1"; shift
for ((i=0;;i++)); do
  if mkdir "$D" 2>/dev/null; then echo $$ > "$D/pid"; break; fi
  P=$(cat "$D/pid" 2>/dev/null)
  # Dono morto: pid que não existe, pid reaproveitado por outro programa ou trava sem pid há mais de 10 s (queda, computador reiniciado).
  if [ -n "$P" ]; then tr '\0' ' ' < "/proc/$P/cmdline" 2>/dev/null | grep -q 'lock\.sh' || { rm -f "$D/pid"; rmdir "$D" 2>/dev/null; continue; }
  elif [ $(($(date +%s) - $(stat -c %Y "$D" 2>/dev/null || date +%s))) -gt 10 ]; then rmdir "$D" 2>/dev/null; continue; fi
  [ $i -ge 900 ] && { echo "lock.sh: espera de 15 min esgotada (pid $P)" >&2; exit 75; }
  sleep 1
done
trap 'rm -f "$D/pid"; rmdir "$D" 2>/dev/null' EXIT INT TERM
"$@"
