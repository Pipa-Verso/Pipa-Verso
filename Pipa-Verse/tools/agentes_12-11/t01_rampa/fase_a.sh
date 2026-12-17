#!/bin/bash
# t01 FASE A: espera a vez na fila, pega a trava, aplica a lateral fechada (sem Play), confere compilação, solta.
cd "D:/Pipa Verse/Pipa-Verse/tools"; F=agentes_12-11/fila_trava.txt; P=agentes_12-11/t01_rampa
while true; do if [ "$(head -1 $F | tr -d '\r ')" = "t01" ] && mkdir .trava_unity 2>/dev/null; then echo "t01 rampa $(date) (FASE A aplicar <=5 min)" > .trava_unity/dono.txt; sed -i '1d' $F; break; fi; sleep 3; done
echo "PEGUEI $(date +%H:%M:%S)"
bash $P/aplicar.sh; ok=$?
for i in $(seq 1 40); do r=$(timeout 70 bash rs.sh estado.cs 50 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; echo "$r"
tail -c 2000000 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep "error CS" | tail -3
git -C "D:/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo "TRAVA_SOLTA $(date +%H:%M:%S) aplicar_ok=$ok"
