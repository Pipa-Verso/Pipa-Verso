#!/bin/bash
# t02 — prova8 (rodada 8, avaliador da Fase H): = prova7 + qP/saiPulo em todo quadro, sola×chão na pose parada, conferência do FIM do pulo (critério) e do TOQUE (medido).
# Rodar DEPOIS do aplicar.sh. Play JÁ aberto com a cidade, câmera em terceira pessoa (ue/rs/terceira_pessoa.cs antes);
# não entra/sai do Play, não grava .cs, não troca o save. ~25 s de jogo.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada8
echo "== modo livre + fechar diálogo"
bash rs.sh db_modo_livre.cs 50
r=$(bash rs.sh fechar_dialogo.cs 50); echo "$r"
if [[ "$r" == *"aberto=True"* ]]; then echo "ABORTADA: diálogo continua aberto"; exit 2; fi
rm -f $D/play_prova8_pronto.txt
bash rs.sh t02_prova8.cs 60
for i in $(seq 1 48); do [ -f $D/play_prova8_pronto.txt ] && break; sleep 10; done
cat $D/play_prova8_pronto.txt
grep -a "montado\|pedalando (amostra\|rápido v\|sprint v\|no ar\|-> Espaço\|!!\|-- pulo\|\[foto" $D/play_prova8.txt | head -60
echo "== POUSO: fim do clipe (critério) e toque no chão (medido)"
python $D/conferir_pouso.py $D/play_prova8.txt
ls -la $D/fotos/
