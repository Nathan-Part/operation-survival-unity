#!/usr/bin/env bash
# Unity en mode batch (éditeur fermé). Usage :
#   tools/unity.sh import | test EditMode|PlayMode | run <Classe.Methode> [args...]
cd "$(dirname "$0")/.." || exit 1
U="${UNITY_EXE:-/c/Program Files/Unity/Hub/Editor/6000.5.2f1/Editor/Unity.exe}"
P="$(pwd -W 2>/dev/null || pwd)"; mkdir -p Logs/batch
case "$1" in
  import) "$U" -batchmode -quit -projectPath "$P" -logFile Logs/batch/import.log; c=$?; log=Logs/batch/import.log;;
  test) F=(); [ -n "$3" ] && F=(-testFilter "$3"); rm -f "Logs/batch/$2.xml"; "$U" -batchmode -runTests -testPlatform "$2" "${F[@]}" -projectPath "$P" -testResults "$P/Logs/batch/$2.xml" -logFile "Logs/batch/$2.log"; c=$?; log="Logs/batch/$2.log"
        grep -m1 -o '<test-run [^>]*' "Logs/batch/$2.xml" | grep -oE '(total|passed|failed|skipped|inconclusive)="[0-9]+"' | tr '\n' ' '; echo
        grep -oE '<test-case [^>]*result="(Failed|Skipped)"' "Logs/batch/$2.xml" | grep -oE 'fullname="[^"]*"|result="[A-Za-z]*"' | paste - - ;;
  run) m="$2"; shift 2; "$U" -batchmode -quit -projectPath "$P" -executeMethod "$m" "$@" -logFile Logs/batch/run.log; c=$?; log=Logs/batch/run.log;;
  *) echo "usage: import|test|run"; exit 2;;
esac
grep -E "error CS|No valid Unity|executeMethod .*(threw|could not)|^[A-Za-z]*Exception" "$log" | sort | uniq -c | head -20
echo "exit $c"; exit $c
