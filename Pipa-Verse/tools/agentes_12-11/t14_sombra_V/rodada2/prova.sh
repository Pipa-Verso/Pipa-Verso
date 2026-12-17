#!/bin/bash
# t14 rodada2 — PROVA 2 / identificação (Play JÁ aberto, cidade carregada). Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t14_dlg.txt
grep -q 'aberto=True' /tmp/t14_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh pos "830.7;0.3;451"      # Campão (setor do Bairro_Parque carregado), chão seco
sleep 10
bash rs.sh t14_prova2.cs 120         # sondas síncronas (pode levar ~20–60 s) + fotos em seguida
sleep 70
cat agentes_12-11/t14_sombra_V/prova2.txt
ls -la agentes_12-11/t14_sombra_V/fotos/
