#!/bin/bash
# t17_andar — prova3 (rodada 3). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t17_prova3.cs 60
for i in $(seq 1 40); do grep -q "^fim:" agentes_12-11/t17_andar/rodada3/prova3_resumo.txt 2>/dev/null && break; sleep 10; done
cat agentes_12-11/t17_andar/rodada3/prova3_resumo.txt
python agentes_12-11/t17_andar/rodada3/analisa_pe.py
