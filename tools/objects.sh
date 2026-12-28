#!/usr/bin/env bash
# tools/objects.sh nom... : construit les objets en 6 processus puis une planche de contrôle par lot (tools/work/s<i>.png)
cd "$(dirname "$0")/.."; export PYTHONUTF8=1 OMP_NUM_THREADS=3; P=tools/.venv/Scripts/python; N=6; all=("$@"); O=tools/work/obj
for i in $(seq 0 $((N-1))); do ( b=(); f=(); for ((k=i;k<${#all[@]};k+=N)); do b+=("${all[k]}"); f+=("$O/${all[k]}/${all[k]}.glb"); done
  [ ${#b[@]} -gt 0 ] && $P tools/object_build.py "${b[@]}" && bash tools/glbview.sh tools/work/s$i.png 0 0,50,90,180 "${f[@]}" ) & done; wait
