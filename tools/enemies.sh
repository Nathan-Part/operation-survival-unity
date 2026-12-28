#!/usr/bin/env bash
# tools/enemies.sh type... : construit (5 en parallèle) puis planche d'aperçu animée tools/work/<type>/prev.png
cd "$(dirname "$0")/.."; export PYTHONUTF8=1 OMP_NUM_THREADS=4 OPENBLAS_NUM_THREADS=4
one(){ tools/.venv/Scripts/python tools/enemy_build.py $1 > tools/work/$1/build.log 2>&1; grep -E "recouv|Mo$|Error" tools/work/$1/build.log | tr '\n' ' '; echo; tools/.venv/Scripts/python tools/preview.py tools/work/$1/enemie-$1.glb tools/work/$1/prev.png > tools/work/$1/prev.log 2>&1 || tail -2 tools/work/$1/prev.log; }
export -f one; echo "$@" | tr ' ' '\n' | xargs -P 5 -I{} bash -c 'one {}'
