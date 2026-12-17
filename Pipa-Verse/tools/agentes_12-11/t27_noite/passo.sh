#!/bin/bash
# uso: passo.sh hora H | topo N | cam "y;p;d" | cap nome | diag | pos "x;y;z"
cd "D:/Pipa Verse/Pipa-Verse/tools"
case "$1" in
 hora) sed "s#@ARG@#$2#g" ue/rs/t27_hora_modelo.cs > ue/rs/t27_hora.cs; timeout 80 bash rs.sh t27_hora.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -2;;
 topo) sed "s#@ARG@#$2#g" ue/rs/t27_topo.cs > ue/rs/t27_topo_x.cs; timeout 80 bash rs.sh t27_topo_x.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -2;;
 cam) sed "s#@ARG@#$2#g" ue/rs/t27_cam_modelo.cs > ue/rs/t27_cam.cs; timeout 80 bash rs.sh t27_cam.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -2;;
 cap) sed "s#@ARG@#t27_$2#g" ue/rs/cap_tela.cs > ue/rs/cap_t27.cs; timeout 80 bash rs.sh cap_t27.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -2; sleep 3; cp historia/cap2/missao/fotos/t27_$2.png agentes_12-11/t27_noite/fotos/ && echo copiado;;
 diag) timeout 100 bash rs.sh t27_diag.cs 80 | grep -o 'rror[^"]*' | head -2; ls -t agentes_12-11/t27_noite/diag_*.txt | head -1;;
 teste) sed "s#@ARG@#$2#g" ue/rs/t27_teste_modelo.cs > ue/rs/t27_teste.cs; timeout 80 bash rs.sh t27_teste.cs 60 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -2;;
 pos) bash tel.sh "pos $2";;
 *) timeout 100 bash rs.sh "$1" 80 | grep -o '"result":"[^"]*"\|rror[^"]*' | head -3;;
esac
