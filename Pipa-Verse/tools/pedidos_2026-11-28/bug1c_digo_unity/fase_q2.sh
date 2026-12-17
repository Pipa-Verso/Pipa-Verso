#!/bin/bash
# BUG1C (2º): quarto do Prólogo, um Play só: D2 (E avança a fala), E1 (trava do painel de 3 escolhas: W/E/Espaço não mexem; tecla 1 escolhe), C1 (cabeça no carretel)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"
until [ ! -e .PARAR_MEMORIA ]; do sleep 10; done
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=False compilando=False"; do sleep 8; done
$R liberar.cs; $R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; sleep 6; $R novo_jogo.cs
for i in $(seq 1 40); do o=$($R est.cs); echo "$o" | grep -q "jogoCena=Quarto tela=Jogo.*dlg=True" && break; sleep 5; done; echo "$o" | head -1; $R leve.cs
sleep 3; $R bug1c_grava.cs "D2_quarto_E_E E:3-5,E:30-32 60"; sleep 6
$R abrir_escolha.cs; sleep 1; $R bug1c_grava.cs "E1_quarto_painel_W_E_espaco_1 W:0-60,E:15-17,Space:30-32,Digit1:70-72 90"; sleep 8; $R est.cs
$R girar_carretel.cs; $R cabeca.cs "C1_quarto_girar_carretel nada 300"; sleep 25
echo "fase Q2 ok"; tail -1 vigia_maquina/vigia_maquina.log
