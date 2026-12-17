#!/bin/bash
# 30/10/2026 — NPC espera o céu livre (Rival + Missao) e o mapa de obstáculos com linha de transmissão e torres. Só fora do Play, com a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; J="$T/pipa_jogabilidade"; S="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
mkdir .trava_unity 2>/dev/null || { echo "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 1; }
echo "pipa 30/10 (pipa-verse-cc 163fd6): instalar Rival+Missao, gerar obstaculos, SEM Play" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
st=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'); echo "$st"
echo "$st" | grep -q "play=False" && echo "$st" | grep -q "compilando=False" || { echo "Unity em Play/compilando/sem resposta: nada feito"; soltar; exit 1; }
B="$J/backup_ceu_$(date +%H%M)"; W="$J/aplicar_agora"; rm -rf "$W"; mkdir -p "$B" "$W"
cp "$S/Rival.cs" "$S/Demo/Missao.cs" "$B/"; cp "$S/Rival.cs" "$S/Demo/Missao.cs" "$W/"
python "$J/reaplicar/pipa_p6_ceu.py" "$W" || { echo "patch não encaixou"; soltar; exit 1; }
antes=$(grep -c "error CS" "$LOG"); cp "$W/Rival.cs" "$S/Rival.cs"; cp "$W/Missao.cs" "$S/Demo/Missao.cs"
timeout 300 bash rs.sh pj_refresh.cs 280 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do r=$(timeout 80 bash rs.sh pj_refresh.cs 50 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && break; sleep 5; done
depois=$(grep -c "error CS" "$LOG"); echo "$r error CS: antes $antes, depois $depois"
if [ "$depois" -gt "$antes" ]; then grep "error CS" "$LOG" | tail -5; cp "$B/Rival.cs" "$S/"; cp "$B/Missao.cs" "$S/Demo/"; timeout 300 bash rs.sh pj_refresh.cs 280 >/dev/null; echo "ERRO: originais devolvidos"; soltar; exit 2; fi
cp "$T/../PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes" "$B/"
echo "gerando obstaculos:"; timeout 600 bash rs.sh pipa_obstaculos_gerar.cs 580 | grep -o '"result":"[^"]*"'
soltar; echo INSTALADO
