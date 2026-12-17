#!/bin/bash
# t01: com a trava já pega. Aplica a lateral fechada, entra no Play, prints antes (malha original na memória) e depois, sai, solta.
cd "D:/Pipa Verse/Pipa-Verse/tools"
P=agentes_12-11/t01_rampa
q(){ timeout 150 bash rs.sh "$1" ${2:-60} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|Error:.*' | head -2; }
echo "== aplicar $(date +%H:%M:%S)"; bash $P/aplicar.sh || { echo FALHOU_APLICAR; exit 1; }
for i in $(seq 1 40); do r=$(q estado.cs); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; echo "$r"
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"
echo "== play $(date +%H:%M:%S)"; bash $P/play_ini.sh
foto(){ sed "s#@ARG@#$1#g" ue/rs/cap_tela.cs > ue/rs/cap_t01.cs; q cap_t01.cs; sleep 2; cp historia/cap2/missao/fotos/$1.png $P/fotos/ 2>/dev/null; }
for alvo in "vila;L;+" "vila;O;-" "laje;L;+" "centro;O;+"; do
  n=$(echo "$alvo" | tr ';+-' '_pm')
  sed "s#@ARG@#$alvo#" ue/rs/t01_cam.cs > ue/rs/t01_cam_x.cs
  sed "s#@ARG@#antes#" ue/rs/t01_troca.cs > ue/rs/t01_troca_x.cs; q t01_troca_x.cs
  q t01_cam_x.cs; sleep 6; q t01_cam_x.cs; sleep 2; foto t01_antes_$n
  sed "s#@ARG@#depois#" ue/rs/t01_troca.cs > ue/rs/t01_troca_x.cs; q t01_troca_x.cs
  q t01_cam_x.cs; sleep 2; foto t01_depois_$n
done
q camera_prender.cs
echo "== fim $(date +%H:%M:%S)"; bash $P/play_fim.sh
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo TRAVA_SOLTA $(date +%H:%M:%S)
