#!/bin/bash
# T29 29/10: entra no Play de teste (trava, save copiado, sem gravar, Prólogo pulado, sol, 3ª pessoa) e põe o jogador no Centro
cd "D:/Pipa Verse/Pipa-Verse/tools"
mkdir .trava_unity || { echo TRAVA_OCUPADA; cat .trava_unity/dono.txt; exit 1; }
echo "T29 carros (teste Play) $(date +%H:%M)" > .trava_unity/dono.txt
bash rs.sh so_play.cs 40 | grep -q "play=False compilando=False" || { echo "NAO_ESTA_FORA_DO_PLAY"; rm -f .trava_unity/dono.txt; rmdir .trava_unity; exit 1; }
SV="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B=agentes_21-10/T29_carros/save_bk_29-10; cp "$SV/jogador.json" "$SV/jogador.json.bak" $B/ && echo SAVE_COPIADO
for s in sem_gravar.cs play_on.cs; do bash rs.sh $s 120 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; done
for i in $(seq 1 30); do bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False" && break; sleep 5; done; sleep 8
for s in fundo_on.cs continuar_sem_gravar.cs fundo_on.cs; do bash rs.sh $s 60 | grep -o '"result":"[^"]*"\|"error":"[^"]*"'; sleep 4; done
for i in 1 2 3 4 5 6; do r=$(bash rs.sh inicio_rs.cs 40 | grep -o '"result":"[^"]*"'); echo $r; echo "$r" | grep -q "no jogo" && break; sleep 5; done
sleep 3; bash rs.sh t29m_prep.cs 40 | grep -o '"result":"[^"]*"'; bash rs.sh t29m_sair_quarto.cs 40 | grep -o '"result":"[^"]*"'; sleep 8
bash rs.sh t29m_prep.cs 40 | grep -o '"result":"[^"]*"'; bash rs.sh sol_volta.cs 40 | grep -o '"result":"[^"]*"'; bash rs.sh t29v_3p.cs 40 | grep -o '"result":"[^"]*"'
bash tel.sh "pos 480;0.5;250"; sleep 2; bash t29v.sh ini | grep -o '"result":"[^"]*"'
