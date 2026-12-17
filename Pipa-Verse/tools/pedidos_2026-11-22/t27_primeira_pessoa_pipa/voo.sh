#!/bin/bash
# 23/11/2026 (T27): entra no Play por setores (cidade pelo Continuar, sem gravar), fecha o diálogo, leva à Praça do Vento e roda o
# piloto t27pp_voo (dentro do editor). Uso: bash voo.sh <nome> [jaemplay] — precisa da trava do Unity.
N="$1"; R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-22/t27_primeira_pessoa_pipa"
E="$R/production/qa/evidence/pedidos_2026-11-22/t27_primeira_pessoa_pipa"; FOT="$T/historia/cap2/missao/fotos"; mkdir -p "$E"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$2#g" "$RS/$1.cs" > "$RS/t27pptmp_$1.cs"; rs "t27pptmp_$1.cs" "${3:-60}"; }
echo "== $N $(date +%T)"
if [ "$2" != "jaemplay" ]; then
  rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
  rs fundo_on.cs 30; sleep 3
  for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
  sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30
fi
for i in 1 2 3 4 5; do r=$(rs db_modo_livre.cs 40); echo "$r"; echo "$r" | grep -q "antes.*dialogo=False" && break; sleep 4; done
arg t27pp_tp "${TP:-771 40}" 30; sleep 5
rs db_modo_livre.cs 40
rm -f "$W/medidas/$N.txt"; arg t27pp_voo "$N" 30; arg t27pp_braco "90 braco_$N" 30
for i in $(seq 1 70); do sleep 4; [ -f "$W/medidas/$N.txt" ] && break; done
sleep 2; head -1 "$W/medidas/$N.txt"; grep FOTO "$W/medidas/$N.txt"
for f in "$FOT"/t27pp_${N}_*.png; do cp "$f" "$E/$(basename "$f" | sed 's/^t27pp_//')"; done
cp "$W/medidas/$N.txt" "$E/$N.txt"; sleep 30; head -1 "$W/medidas/braco_$N.txt"; cp "$W/medidas/braco_$N.txt" "$E/" 2>/dev/null
echo "== fim $N $(date +%T)"
