#!/bin/bash
# cen29_aplicar.sh <script_com_SaveScene.cs> <timeout> <pasta_backup> <saida.txt> : trava + so_play + cópia da cena + roda + solta
cd "D:/Pipa Verse/Pipa-Verse/tools"
for i in $(seq 1 600); do mkdir .trava_unity 2>/dev/null && break; python -c "import time;time.sleep(2)"; done
[ -d .trava_unity ] || { echo "sem trava"; exit 1; }
echo "cenário (agente 29/10) gravando $1 $(date +%H:%M)" > .trava_unity/dono.txt
solta(){ rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r=$(timeout 60 bash rs.sh so_play.cs 40 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'); case "$r" in *play=False*compilando=False*) ;; *) echo "NAO GRAVEI: $r"; solta; exit 1;; esac
mkdir -p "$3"; C=../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity; cp "$C" "$3/ReeloCity_antes_$(date +%d-%m_%H%M).unity"
bash cen29_r.sh "$1" "$2" "$4" | cut -c1-2500
echo "blocos !u!115: $(grep -c -- '--- !u!115' $C)"
solta; echo "trava solta $(date +%H:%M)"
