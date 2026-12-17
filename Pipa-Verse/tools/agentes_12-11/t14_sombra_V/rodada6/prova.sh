#!/bin/bash
# t14 rodada6 (avaliador Fase F) — igual à rodada5; a foto da sombra da PIPA agora usa o sol ATUAL (2 fotos). Play JÁ aberto.
# Fase D não rodou: o tel.sh foi chamado com a sintaxe errada (pos e coordenadas em 2 argumentos → não teleportou), o jogador ficou
# em (4; 0,16; 56,5), perto do Digo, o diálogo reabriu e a t14_prova3 abortou certo ("DIÁLOGO ATIVO"). Agora: teleporte certo
# (UM argumento) e fechar_dialogo DEPOIS do teleporte.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
cp agentes_12-11/t14_sombra_V/rodada6/t14_prova6.cs ue/rs/t14_prova6.cs   # script fica em ue/rs só para rodar
PYTHONIOENCODING=utf-8 python agentes_12-11/nevoa_altura/compilar.py "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t14_prova6.cs" || { echo "ABORTADO: t14_prova6.cs não compila"; exit 1; }
bash rs.sh db_modo_livre.cs 50
bash tel.sh "pos 771;0.3;40" | tee /tmp/t14_tel.txt     # meio do Campão (carrega o setor do Bairro_Praca)
sleep 12
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t14_dlg.txt
grep -q 'aberto=True' /tmp/t14_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh "" | tee /tmp/t14_est.txt                     # estado: tem que dizer dialogo=False e pos perto de (771; 40)
grep -q 'dialogo=True' /tmp/t14_est.txt && { echo "ABORTADO: diálogo aberto depois do teleporte"; exit 1; }
bash rs.sh t14_prova6.cs 120         # sondas + fotos; se o pipeline der timeout de 120 s a prova continua sozinha
sleep 110
cat agentes_12-11/t14_sombra_V/prova6.txt
ls -la agentes_12-11/t14_sombra_V/fotos/t14_v6_*
