#!/bin/bash
# t15 rodada 5 — SÓ PROVA (Play JÁ aberto, cidade carregada; nada a aplicar: RecolherNoite.cs da rodada3 já está em Assets). Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools"
R=agentes_12-11/t15_npcs_noite/rodada5/prova5.txt
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
[[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash rs.sh t15_prova5.cs 60
sleep 300
for k in $(seq 1 12); do tail -1 $R 2>/dev/null | grep -q "FIM" && break; sleep 15; done
cat $R
ls -la agentes_12-11/t15_npcs_noite/rodada5/fotos/
