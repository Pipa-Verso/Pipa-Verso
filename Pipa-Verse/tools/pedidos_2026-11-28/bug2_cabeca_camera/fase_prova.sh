#!/bin/bash
# BUG2 prova no Play: Novo Jogo (sem gravar) -> quarto do Prólogo -> girar o carretel (mesmo método do E) -> mede peças visíveis perto da câmera + fotos. $1 = rótulo (depois|antes)
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-28/bug1c_digo_unity; R="bash $D/r.sh"; S=$1
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=False compilando=False"; do sleep 8; done
$R liberar.cs; $R abrir_abertura.cs; $R sem_gravar.cs; $R play_on.cs
until timeout 60 bash rs.sh so_play.cs 40 | grep -q "play=True compilando=False"; do sleep 5; done
$R fundo_on.cs; sleep 8; $R novo_jogo.cs
for i in $(seq 1 40); do o=$($R est.cs); echo "$o" | grep -q "jogoCena=Quarto tela=Jogo" && break; sleep 6; done; echo "$o" | head -1
$R leve.cs; sleep 3; $R girar_carretel.cs
for i in $(seq 1 30); do o=$($R girando.cs); echo "$o" | grep -q "girando=True" && break; sleep 1; done; echo "$o" | head -1
$R cabeca2.cs "BUG2_${S}_carretel nada 160"; sleep 20
$R girando.cs; $R parar_play.cs; sleep 5
grep -a "RESUMO\|PodeEmpinar" $D/cabeca_BUG2_${S}_carretel.txt | cut -c1-400
