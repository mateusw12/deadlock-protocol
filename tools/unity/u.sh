#!/usr/bin/env bash
# Fala com o Editor aberto em unity/, um por vez. Ex.: u.sh console status | u.sh script run --file AgentScripts/X.cs --entry X.Y
H="$(cd "$(dirname "$0")" && pwd)"; P="$(cygpath -w "$H/../../unity")"
"$H/lock.sh" heavy unity command "$@" --project-path "$P"
