#!/bin/bash
# t27 rodada3 — PROVA 3 (Play JÁ aberto, cidade carregada). Não entra/sai do Play. Sem correção nova.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t27_dlg.txt
grep -q 'aberto=True' /tmp/t27_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
sleep 3
bash rs.sh t27_prova3.cs 60
sleep 75
cat agentes_12-11/t27_noite/prova3_resumo.txt
grep -c CAMERA_PRESA agentes_12-11/t27_noite/prova3_resumo.txt && echo "ATENÇÃO: alguma foto com a câmera presa = inválida"
ls -la agentes_12-11/t27_noite/fotos/t27_v3_*
