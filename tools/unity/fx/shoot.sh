#!/usr/bin/env bash
# Abre a cena de demonstração, entra em jogo, roda os roteiros e devolve a cena de antes. Segura a trava o tempo todo: ninguém recompila no meio.
#   tools/unity/lock.sh heavy tools/unity/fx/shoot.sh <pasta das capturas> tiers fx boom smoke weather measure alloc governor
H="$(cd "$(dirname "$0")" && pwd)"; P="$(cygpath -w "$H/../../../deadlock")"; OUT="$(cygpath -m "$1")"; shift; mkdir -p "$OUT"
u() { unity command "$@" --project-path "$P" 2>&1; }
r() { u script run --file "$(cygpath -w "$H/Demo.cs")" --entry "Demo.$1" ${2:+--args "$2"} --timeout 170 | grep -v '^diagnostics\|^compileMs\|^executeMs\|^assemblyName'; }
r Open | tee /tmp/demo-open; grep -q aberta /tmp/demo-open || exit 1
u editor.playmode start --timeout 170 | head -3
for i in $(seq 60); do s=$(r State); [[ "$s" == *PRONTO* ]] && break; sleep 2; done
for plan in "$@"; do
  echo "== $plan"; r Run "[\"$plan\",\"$OUT\"]"
  for i in $(seq 150); do sleep 2; s=$(r State); [[ "$s" == *OCUPADO* ]] || break; done; echo "$s"
done
u console get --level error --tail 12 | cut -c1-300 | head -30
u editor.playmode stop --timeout 170 | head -2
for i in $(seq 40); do s=$(r State); [[ "$s" == *FORA* ]] && break; sleep 2; done; r Close
