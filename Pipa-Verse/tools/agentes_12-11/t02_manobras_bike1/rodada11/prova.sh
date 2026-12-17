#!/bin/bash
# t02 — prova11 (rodada 9): = prova8 + quadril/rodas×chão por quadro e chão sob os pés na pose parada. Rodar DEPOIS do aplicar.sh, num
# Play já aberto (ou novo) com a cidade (o JSON da pose só é lido no Play novo), câmera em terceira pessoa (ue/rs/terceira_pessoa.cs antes).
# Não entra/sai do Play, não grava .cs, não troca o save. ~25 s de jogo.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada11
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f $D/play_prova11_pronto.txt
bash rs.sh t02_prova11.cs 60
for i in $(seq 1 48); do [ -f $D/play_prova11_pronto.txt ] && break; sleep 10; done
cat $D/play_prova11_pronto.txt
grep -a "montado\|pedalando (amostra\|rápido v\|sprint v\|no ar\|-> Espaço\|!!\|-- pulo\|\[foto" $D/play_prova11.txt | head -60
echo "== DECOLAGEM, TOQUE no chão e FIM do clipe (quadro a quadro)"
python $D/conferir_pulo.py $D/play_prova11.txt
ls -la $D/fotos/
