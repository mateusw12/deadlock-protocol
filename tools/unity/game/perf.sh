#!/usr/bin/env bash
# Atalho do Perf.cs: perf.sh <Entrada> [args json]. perf.sh vram mostra a memória de vídeo dedicada do Editor inteiro, em MB.
H="$(cd "$(dirname "$0")" && pwd)"
[ "$1" = vram ] && exec powershell -NoProfile -Command '$p=(Get-Process Unity | sort PrivateMemorySize64 -Descending)[0].Id; $s=(Get-Counter "\GPU Process Memory(pid_${p}_*)\Dedicated Usage").CounterSamples; "Editor {0}: {1:N0} MB dedicados" -f $p, (($s | measure CookedValue -Sum).Sum/1MB)'
"$H/ed.sh" script run --file ../tools/unity/game/Perf.cs --entry "Perf.$1" ${2:+--args "$2"} --timeout 100 2>&1 | grep -v '^diagnostics: \[\]\|^compileMs\|^executeMs\|^assemblyName'
