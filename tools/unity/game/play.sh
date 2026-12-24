#!/usr/bin/env bash
# Atalho do Play.cs: play.sh start | stop | <Entrada> [args json]. Ex.: play.sh Match '["Bomb","warehouse",5]'
H="$(cd "$(dirname "$0")" && pwd)"; U="$H/../u.sh"
case "$1" in
  start) "$U" editor set_auto_tick >/dev/null; "$U" editor.playmode set_run_in_background >/dev/null; "$U" editor.playmode start --timeout 100 2>&1 | head -3;;
  stop) "$U" editor.playmode stop --timeout 100 2>&1 | head -2; "$U" editor.playmode set_run_in_background --enabled false >/dev/null; "$U" editor set_auto_tick --enabled false >/dev/null;;
  log) "$U" console get --tail "${2:-20}" --level error 2>&1 | cut -c1-400;;
  *) "$U" script run --file ../tools/unity/game/Play.cs --entry "Play.$1" ${2:+--args "$2"} --timeout 100 2>&1 | grep -v '^diagnostics: \[\]\|^compileMs\|^executeMs\|^assemblyName';;
esac
