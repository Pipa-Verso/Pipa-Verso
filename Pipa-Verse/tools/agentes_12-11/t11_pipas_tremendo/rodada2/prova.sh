#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
sleep 45
bash rs.sh t11_prova2.cs 60
sleep 100
cat "agentes_12-11/t11_pipas_tremendo/prova2.txt"
