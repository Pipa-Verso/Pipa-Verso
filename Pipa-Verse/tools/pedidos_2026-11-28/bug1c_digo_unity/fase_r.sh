#!/bin/bash
# BUG1C: Play -> cidade -> 1.1 (digo_perto) parado + E; de novo andando (W) + E; de novo com Espaço logo após o E. $1 = rótulo (b18|depois)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"; S=$1
$R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; $R leve.cs
for i in $(seq 1 15); do o=$($R db_entrar_cidade.cs); echo "$o" | grep -q "jogo=True" && break; sleep 8; done
$R fundo_on.cs; sleep 25; $R liberar_play.cs
$R m11_reset.cs; sleep 6; $R bug1c_grava.cs "R1_${S}_parado_E E:3-5 60"; sleep 40
$R m11_reset.cs; sleep 6; $R bug1c_grava.cs "R2_${S}_andar_E W:0-50,E:12-14 70"; sleep 45
$R m11_reset.cs; sleep 6; $R bug1c_grava.cs "R3_${S}_E_espaco W:0-50,E:12-14,Space:16-18 70"; sleep 45
echo "fase $S ok"
