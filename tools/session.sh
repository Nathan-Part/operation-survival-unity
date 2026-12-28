#!/usr/bin/env bash
# Accueil régénéré puis session pilotée ; résumé dans Logs/r.txt
{ [ "$1" = scene ] && bash tools/unity.sh run Game.Runtime.Editor.HomeSceneBuilder.Build; bash tools/unity.sh run Game.Runtime.Editor.AssignImportedArt.Assign
rm -f tools/work/cap/${2:-session}-*; bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PlaySession.${3:-HomeAndShop}
grep -hE "error CS" Logs/batch/*.log | sort -u | head -20; grep -hE "^SESSION.*(atteint=False|absent)|Exception:|^USS|\.uss.*(warning|error)|^SESSION-" Logs/batch/PlayMode.log | sort | uniq -c | head -30; echo FINI; } > Logs/r.txt 2>&1
