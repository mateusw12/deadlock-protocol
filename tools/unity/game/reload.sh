#!/usr/bin/env bash
# Confere com o dotnet, recompila no Editor e espera ficar pronto. Fora do Play Mode.
H="$(cd "$(dirname "$0")" && pwd)"; U="$H/ed.sh"
"$H/../check.sh" Game Audio,Render,Art,Characters,UI 2>&1 | grep -E "error" | sort -u | cut -c1-260 | grep . && exit 1
# Recarregar o código com o jogo rodando apaga o estado e enche o Console de NullReferenceException.
s=$("$H/play.sh" State); [[ "$s" == *quadro* ]] && { echo "em jogo: saia do Play Mode antes de recompilar"; exit 1; }
"$U" script recompile >/dev/null 2>&1; for i in $(seq 25); do sleep 3; s=$("$U" script recompile_status 2>&1 | head -4 | tr '\n' ' '); [[ "$s" =~ status:\ (completed|up_to_date|failed) ]] && break; done; echo "$s" | cut -c1-200
