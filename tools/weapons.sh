#!/usr/bin/env bash
# tools/weapons.sh nom... : construit en 6 processus + planches tools/work/s<i>.png
cd "$(dirname "$0")/.."; export PYTHONUTF8=1 OMP_NUM_THREADS=3; N=6; all=("$@"); O=tools/work/obj
for i in $(seq 0 $((N-1))); do ( b=(); f=(); for ((k=i;k<${#all[@]};k+=N)); do b+=("${all[k]}"); f+=("$O/${all[k]}/${all[k]}.glb"); done
  [ ${#b[@]} -gt 0 ] && tools/.venv/Scripts/python tools/weapon_build.py "${b[@]}" && bash tools/glbview.sh tools/work/s$i.png 0 90,45,0,-90 "${f[@]}" ) & done; wait
tools/.venv/Scripts/python tools/montage.py
