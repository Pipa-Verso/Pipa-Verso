#!/bin/bash
# 19/11/2026 (T19): compila, entra no Play da cidade (por setores, Continuar sem gravar, mundo livre) e roda o teste do Shift
# no skate duas vezes: "antigo" (Shift = W, como estava) e "novo". Precisa da trava do Unity (quem chama pega e solta).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t19tmp_$1.cs"; rs "t19tmp_$1.cs" "${3:-60}"; }
echo "== $(date +%T)"
if [ "$1" != "semplay" ]; then
rs so_play.cs 20
rs compilar_skate.cs 120; sleep 20
for i in $(seq 1 30); do r=$(rs so_play.cs 20); echo "$r" | grep -q "compilando=False" && break; sleep 5; done; echo "compilou: $r"
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
fi
rs db_modo_livre.cs 40; sleep 3
arg t19_teste_shift "antigo antigo" 60; sleep 30
rs db_modo_livre.cs 40; sleep 3
arg t19_teste_shift "novo novo" 60; sleep 30
rs db_modo_livre.cs 40; sleep 3
arg t19_teste_shift "novo2 novo" 60; sleep 30
cat "$T/pedidos_2026-11-19/t19_shift_skate/medidas/antigo_log.txt"; echo; cat "$T/pedidos_2026-11-19/t19_shift_skate/medidas/novo_log.txt"; echo; cat "$T/pedidos_2026-11-19/t19_shift_skate/medidas/novo2_log.txt"
echo "== fim $(date +%T)"
