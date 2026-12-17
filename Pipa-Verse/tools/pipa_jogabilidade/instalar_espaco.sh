#!/bin/bash
# 30/10/2026 — EspacoPipas usa os postes/fios do ObstaculosPipa. Só fora do Play, com a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; J="$T/pipa_jogabilidade"; S="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
mkdir .trava_unity 2>/dev/null || { echo "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 1; }
echo "pipa 30/10 (pipa-verse-cc 163fd6): instalar EspacoPipas.cs, SEM Play" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
st=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'); echo "$st"
echo "$st" | grep -q "play=False" && echo "$st" | grep -q "compilando=False" || { echo "Unity em Play/compilando/sem resposta: nada feito"; soltar; exit 1; }
B="$J/backup_espaco_$(date +%H%M)"; mkdir -p "$B"; cp "$S/EspacoPipas.cs" "$B/"
W="$J/aplicar_agora"; mkdir -p "$W"; cp "$S/EspacoPipas.cs" "$W/"
python "$J/reaplicar/pipa_p4_espaco.py" "$W/EspacoPipas.cs" || { echo "patch não encaixou"; soltar; exit 1; }
antes=$(grep -c "error CS" "$LOG"); cp "$W/EspacoPipas.cs" "$S/EspacoPipas.cs"
timeout 300 bash rs.sh pj_refresh.cs 280 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do r=$(timeout 80 bash rs.sh pj_refresh.cs 50 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && break; sleep 5; done
depois=$(grep -c "error CS" "$LOG"); echo "$r error CS: antes $antes, depois $depois"
if [ "$depois" -gt "$antes" ]; then grep "error CS" "$LOG" | tail -5; cp "$B/EspacoPipas.cs" "$S/"; timeout 300 bash rs.sh pj_refresh.cs 280 >/dev/null; echo "ERRO: original devolvido"; soltar; exit 2; fi
soltar; echo INSTALADO
