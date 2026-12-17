#!/bin/bash
# t35_cerca — prova 3 (rodada 3, 13/11). Play JÁ aberto com a cidade carregada (Play NOVO se houve aplicar.sh); não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADO: a fala do Digo continua aberta"; exit 1; fi
bash rs.sh t35_prova3.cs 60
sleep 75
cat "agentes_12-11/t35_cerca/prova3.txt"
