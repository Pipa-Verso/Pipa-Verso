#!/bin/bash
# t03_re_bike — prova2 (rodada 2). Play JÁ aberto com a cidade carregada; não entra/sai do Play, não grava .cs, não troca o save.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
bash rs.sh t03_prova2.cs 60
# ~50 s de jogo com relógio 1/60 (≈ 4 min de relógio a ~13 fps)
for i in $(seq 1 60); do grep -q "FIM\|INVÁLIDA\|ERRO" agentes_12-11/t03_re_bike/rodada2/prova2_estado.txt 2>/dev/null && break; sleep 10; done
cat agentes_12-11/t03_re_bike/rodada2/prova2_estado.txt
cd "D:/Pipa Verse/Pipa-Verse" && python tools/agentes_12-11/t03_re_bike/curvas.py "Arrancada+freio+ré (W):A2_antes:A2_depois" "Shift + freio de 11 m/s:B2_antes:B2_depois"
cat tools/agentes_12-11/t03_re_bike/medidas.txt 2>/dev/null
