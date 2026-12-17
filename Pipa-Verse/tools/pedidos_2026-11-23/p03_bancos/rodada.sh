#!/bin/bash
# 23/11/2026 (P03): entra no Play da cidade (por setores, sem gravar, mundo livre) e roda a sonda dos bancos.
# Precisa da trava do Unity (quem chama pega e solta). Uso: rodada.sh <pasta> <modo> <alvo> [semplay]
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; EV="$R/production/qa/evidence/pedidos_2026-11-23/p03_bancos/$1"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
echo "== $(date +%T) rodada $1 $2 $3"
if [ "$4" != "semplay" ]; then
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
fi
rs db_modo_livre.cs 40; sleep 2
sed -e "s#@PASTA@#$1#g" -e "s#@MODO@#$2#g" -e "s#@ALVO@#$3#g" "$RS/p03_sonda.cs" > "$RS/p03tmp_sonda.cs"; rs p03tmp_sonda.cs 60
for i in $(seq 1 90); do [ -f "$EV/pronto.txt" ] && break; sleep 10; done
cat "$EV/sonda.txt"
echo "== fim $(date +%T)"
