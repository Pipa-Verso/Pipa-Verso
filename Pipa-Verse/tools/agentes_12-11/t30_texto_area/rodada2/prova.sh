#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
sleep 2
bash rs.sh t30_prova2.cs 60
sleep 45
cat "agentes_12-11/t30_texto_area/prova2_resumo.txt"
