#!/bin/bash
# ciclo.sh: sai do Play, recompila, entra no Play, vai para a exploração e espera o avatar Genies
cd "$(dirname "$0")"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"
bash ue.sh "$PWD/ue/c/stop.cs" 30 >/dev/null; sleep 4
n0=$(wc -l < "$L")
bash ue.sh "$PWD/ue/c/refresh.cs" 60 >/dev/null
for i in $(seq 1 60); do sleep 4; if tail -n +$n0 "$L" | grep -q "error CS\|Domain Reload Profiling\|Reloading assemblies"; then break; fi; done
E=$(tail -n +$n0 "$L" | grep "error CS" | sort -u); if [ -n "$E" ]; then echo "$E"; echo COMPILACAO_FALHOU; exit 1; fi
sleep 5
bash ue.sh "$PWD/ue/c/play.cs" 30 >/dev/null; sleep 25
# espera o avatar Genies carregar no menu ANTES de ir para a exploração: pedir a exploração no meio da carga cancela a carga
# (centenas de "Failed to load asset ... OperationCanceled" no log) e trava a thread principal
for i in $(seq 1 20); do r=$(bash ue.sh "$PWD/ue/c/estado.cs" 30 | tail -1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "avatar=True" && break; sleep 6; done
bash ue.sh "$PWD/ue/c/inicio.cs" 30 >/dev/null
for i in $(seq 1 20); do sleep 6; r=$(bash ue.sh "$PWD/ue/c/estado.cs" 30 | tail -1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "avatar=True" && { echo "$r"; exit 0; }; done
echo "AVATAR_NAO_CARREGOU $r"; exit 1
