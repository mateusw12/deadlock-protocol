#!/usr/bin/env bash
# Um de cada vez: lock.sh <nome> <comando...>. Nomes: build (dotnet), heavy (Blender e Editor: importar, recompilar, capturar, jogar).
# A máquina tem 16 GB; dois trabalhos pesados juntos derrubam o Editor.
# Quem espera usa só comandos internos do bash: neste computador cada processo encerrado fica preso na memória do Windows até reiniciar.
D="${TMPDIR:-/tmp}/deadlock-lock-$1"; V="DEADLOCK_LOCK_$1"; shift
# Quem chama j� segura esta trava (o pid herdado ainda � o dono): roda direto, sen�o esperaria por si mesmo.
if [ -n "${!V}" ]; then O=; { read -r O < "$D/pid"; } 2>/dev/null; [ "$O" = "${!V}" ] && exec "$@"; fi
alive() { local a c=; while IFS= read -r -d '' a; do c+="$a "; done < "/proc/$1/cmdline"; [[ "$c" == *lock.sh* ]]; }
for ((i=0;;i++)); do
  if [ ! -d "$D" ] && mkdir "$D" 2>/dev/null; then echo $$ > "$D/pid"; break; fi
  P=; { read -r P < "$D/pid"; } 2>/dev/null
  if [ -n "$P" ] && alive "$P" 2>/dev/null && [ $i -lt 900 ]; then [ -n "$NAP_PID" ] || coproc NAP { read -r _; }; read -rt 1 -u "${NAP[0]}"; continue; fi
  # Dono morto: pid que não existe, pid reaproveitado por outro programa ou trava sem pid há mais de 10 s (queda, computador reiniciado).
  if [ -n "$P" ]; then tr '\0' ' ' < "/proc/$P/cmdline" 2>/dev/null | grep -q 'lock\.sh' || { rm -f "$D/pid"; rmdir "$D" 2>/dev/null; continue; }
  elif [ $(($(date +%s) - $(stat -c %Y "$D" 2>/dev/null || date +%s))) -gt 10 ]; then rmdir "$D" 2>/dev/null; continue; fi
  [ $i -ge 900 ] && { echo "lock.sh: espera de 15 min esgotada (pid $P)" >&2; exit 75; }
  sleep 1
done; [ -n "$NAP_PID" ] && { eval "exec ${NAP[1]}>&- ${NAP[0]}<&-"; } 2>/dev/null
trap 'rm -f "$D/pid"; rmdir "$D" 2>/dev/null' EXIT INT TERM
export "$V=$$"
"$@"
