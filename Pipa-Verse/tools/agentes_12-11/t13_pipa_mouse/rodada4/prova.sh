#!/bin/bash
# t13 rodada 4 (13/11, opcional): Play já aberto com a cidade. Lança como o jogador (espera 4 s, linha em pulsos) e só então mexe o mouse.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
sleep 2
bash rs.sh t13_prova4.cs 60
sleep 95
cat "agentes_12-11/t13_pipa_mouse/prova4.txt"
# Esperado: "tentativa 1: pipa Voando ... altura >= 8 m" e "RESULTADO: direita +X m, esquerda -Y m → OK" (|X|,|Y| > 2 m).
# Fotos: agentes_12-11/t13_pipa_mouse/fotos/t13_r4_{1_antes_do_mouse,2_depois_mouse_direita,3_depois_mouse_esquerda}.png
