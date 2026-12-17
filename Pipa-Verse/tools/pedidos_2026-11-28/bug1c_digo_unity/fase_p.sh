#!/bin/bash
# BUG1C: Prólogo na rua — grava a chegada à calçada da G131 e o reencontro; E na fala do Digo; E/Enter/Espaço nas falas seguintes (item a)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"
until [ ! -e .PARAR_MEMORIA ]; do sleep 10; done
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=False compilando=False"; do sleep 8; done
$R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; $R leve.cs
for i in $(seq 1 15); do o=$($R entrar_prologo_rua.cs); echo "$o"; echo "$o" | grep -q "jogo=True" && break; sleep 3; done
$R bug1c_grava.cs "P0_prologo_chegada nada 150"; $R fundo_on.cs; sleep 70
$R bug1c_grava.cs "P1_prologo_E E:3-5 80"; sleep 40
$R bug1c_grava.cs "P2_espaco Space:3-5 25"; sleep 15
$R bug1c_grava.cs "P3_enter Enter:3-5 25"; sleep 15
$R bug1c_grava.cs "P4_E E:3-5 25"; sleep 15
echo "fase P ok"
