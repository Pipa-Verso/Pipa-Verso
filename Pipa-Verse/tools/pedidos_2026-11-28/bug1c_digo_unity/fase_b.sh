#!/bin/bash
# BUG1C fase B: Play -> cidade -> 1.1 no marcador -> grava a chegada do Digo -> E na fala dele (grava 80 quadros)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"; S=${1:-antes}
$R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; $R leve.cs
for i in $(seq 1 15); do o=$($R db_entrar_cidade.cs); echo "$o" | grep -q "jogo=True" && break; sleep 8; done
$R fundo_on.cs; $R leve.cs; sleep 15
$R m11_ini.cs; sleep 15; $R liberar_play.cs
$R bug1c_grava.cs "B1_${S}_chegada nada 60"; $R m11_comecar.cs; sleep 40
$R bug1c_grava.cs "B2_${S}_E_fala_digo E 80"; sleep 50
echo "fase B ok"
