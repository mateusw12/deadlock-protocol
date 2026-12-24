#!/usr/bin/env bash
# Fala com o Editor: pela trava, ou direto se quem chama já a segura (HELD=1, dentro de lock.sh heavy).
H="$(cd "$(dirname "$0")" && pwd)"
if [ -n "$HELD" ]; then unity command "$@" --project-path "$(cygpath -w "$H/../../../deadlock")"; else "$H/../u.sh" "$@"; fi
