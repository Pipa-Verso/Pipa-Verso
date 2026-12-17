#!/bin/bash
# t14 rodada3 — PROVA 3 no Campão CERTO (Praça do Vento, Poste_praca_* de globo). Play JÁ aberto. Não entra/sai do Play.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
bash rs.sh db_modo_livre.cs 50
bash rs.sh fechar_dialogo.cs 50 | tee /tmp/t14_dlg.txt
grep -q 'aberto=True' /tmp/t14_dlg.txt && { echo "ABORTADO: diálogo continua aberto"; exit 1; }
bash tel.sh pos "771;0.3;40"         # meio do Campão (carrega o setor do Bairro_Praca), chão seco
sleep 12
bash rs.sh t14_prova3.cs 120         # sondas (mais leves que a prova2) + fotos em seguida; se o pipeline der timeout, a prova continua
sleep 90
cat agentes_12-11/t14_sombra_V/prova3.txt
ls -la agentes_12-11/t14_sombra_V/fotos/t14_v3_*
