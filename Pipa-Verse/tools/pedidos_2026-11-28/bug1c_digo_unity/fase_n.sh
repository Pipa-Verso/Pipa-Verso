#!/bin/bash
# BUG1C (2º): caminho REAL do Novo Jogo até a última fala do Digo no Prólogo (Abertura -> Começar -> Cutscene1 -> Quarto -> porta -> ReeloCity)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"
until [ ! -e .PARAR_MEMORIA ]; do sleep 10; done
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=False compilando=False"; do sleep 8; done
$R liberar.cs; $R abrir_abertura.cs; $R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; sleep 8; $R novo_jogo.cs
for i in $(seq 1 40); do o=$($R est.cs); echo "$o" | grep -q "jogoCena=Quarto tela=Jogo" && break; sleep 6; done; echo "$o" | head -1
$R leve.cs; $R sair_quarto.cs
for i in $(seq 1 60); do o=$($R est.cs); echo "$o" | grep -q "jogoCena=ReeloCity.*dlg=True" && break; sleep 4; done; echo "$o" | head -1
$R leve.cs; echo "fase N pronta (fala do Digo na tela)"
