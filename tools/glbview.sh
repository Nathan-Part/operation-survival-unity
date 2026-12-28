#!/usr/bin/env bash
# tools/glbview.sh sortie.png ortho(0=auto) angles fichiers.glb... : planche de contrôle PBR
cd "$(dirname "$0")/.."; o=$1; n=$(echo "$3" | tr ',' '\n' | wc -l)
"${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.1/blender.exe}" -b --factory-startup --python tools/blender_glbview.py -- "$@" > "$o.log" 2>&1 || tail -5 "$o.log"
tools/.venv/Scripts/python tools/sheet.py "$o" $n 420 $(ls "$o".*.png | sort -V); rm -f "$o".*.png
