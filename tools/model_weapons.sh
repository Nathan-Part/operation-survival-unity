#!/usr/bin/env bash
# tools/model_weapons.sh nom... : modélise les armes dans Blender (3 à la fois) -> tools/work/obj/<nom>/<nom>.glb
cd "$(dirname "$0")/.."; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.1/blender.exe}"
[ $# = 0 ] && set -- raptor-x5 hornet-pdw storm-9 phantom-l115 specter-p thunderer-lmg lame-franche cyclone-mk3 breacher-mk2 jackal-45 devastator-870 eclipse-sr
one() { d="tools/work/obj/$1"; mkdir -p "$d"; "$B" -b --factory-startup -t 5 --python tools/blender_weapon.py -- "$1" "$d/$1.glb" > "$d/log.txt" 2>&1; grep -E "^ARME|Error|line [0-9]+" "$d/log.txt" | tail -4; }
for n in "$@"; do while [ "$(jobs -rp | wc -l)" -ge 3 ]; do wait -n; done; one "$n" & done; wait
