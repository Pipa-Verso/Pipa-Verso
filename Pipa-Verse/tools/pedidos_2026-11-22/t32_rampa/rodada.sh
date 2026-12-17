#!/bin/bash
# 22/11/2026 (T32): entra no Play da cidade (por setores, Continuar sem gravar, mundo livre) e roda os testes da rampa.
# Uso: rodada.sh <prefixo> "<teste1>" "<teste2>" ...   cada teste = "veiculo rampa modo valor" (ver tools/ue/rs/t32_rampa_teste.cs)
# Precisa da trava do Unity (quem chama pega e solta). Opcional: SEMPLAY=1 (já está no Play da cidade).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; M="$T/pedidos_2026-11-22/t32_rampa/medidas"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
PRE="$1"; shift
echo "== $(date +%T) $PRE"
if [ -z "$SEMPLAY" ]; then
for i in $(seq 1 30); do r=$(rs so_play.cs 20); echo "$r" | grep -q "compilando=False" && break; sleep 5; done; echo "editor: $r"
rs sem_gravar.cs 30
rs play_on.cs 30; sleep 25
for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
rs fundo_on.cs 30; sleep 3
for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
fi
k=0
for teste in "$@"; do
  k=$((k+1)); nome="${PRE}_$(echo $teste | tr ' .' '_p')"
  rs db_modo_livre.cs 40; sleep 2
  sed "s#@ARG@#$nome $teste#g" "$RS/t32_rampa_teste.cs" > "$RS/t32tmp_teste.cs"
  echo "-- $nome: $(rs t32tmp_teste.cs 60)"
  for i in $(seq 1 12); do sleep 5; [ -f "$M/${nome}_log.txt" ] && break; done
  grep -E "RESUMO|colisor|perfil|chão plano|fim:" "$M/${nome}_log.txt" 2>/dev/null | head -12
done
echo "== fim $(date +%T)"
