#!/usr/bin/env bash
# Confere sem abrir o Editor.
#   check.sh core                compila as regras
#   check.sh test [filtro]       compila e roda os testes das regras (filtro do dotnet test, ex.: Economy)
#   check.sh UI [Outra,Pasta]    compila Assets/Deadlock/UI contra as DLLs do Unity, junto com as pastas citadas
cd "$(dirname "$0")"; export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 MSBUILDDISABLENODEREUSE=1
F=(-v q -nologo -clp:NoSummary -nodeReuse:false)
case "$1" in
  core) ./lock.sh build dotnet build core/Core.csproj "${F[@]}";;
  test) ./lock.sh build dotnet build tests/Core.Tests.csproj "${F[@]}" || exit 1
        dotnet test tests/Core.Tests.csproj --no-build --nologo ${2:+--filter "FullyQualifiedName~$2"} ;;
  *) ./lock.sh build dotnet build engine/Engine.csproj "${F[@]}" -p:Part="$1" ${2:+-p:With="${2//,/%2C}"};;
esac
