#!/bin/bash
# 23/11/2026 (P01): entra no Play da cidade (por setores, Continuar sem gravar, mundo livre) e roda o pente fino da pista.
# Uso: rodada.sh <prefixo> "<teste1>" "<teste2>" ...   teste = "veic obj eixo sinal lat modo valor cam" (ver tools/ue/rs/p01_pista_teste.cs)
# Precisa da trava do Unity (quem chama pega e solta). SEMPLAY=1 = já está no Play da cidade.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; M="$T/pedidos_2026-11-23/p01_skate_rampa/medidas"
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
# 24/11 (P01): o Play nasce na Vila (pesada). Vai direto para a pista da Praça, Play leve (nível 0, sem multidão/trânsito) e espera
# as células da Vila saírem antes de medir.
for i in $(seq 1 12); do r=$(rs p01_ir_pista.cs 40); echo "pista: $r"; echo "$r" | grep -q "vila=fora" && break; sleep 8; done
# 24/11 21:40 (P05: o Play agora vem por setores): espera a cena Perto_13_1 (a pista) carregar e confere peças, malha e colisores
for i in $(seq 1 20); do r=$(rs p01_ir_pista.cs 40); echo "$r" | grep -q "Perto_13_1" && break; sleep 5; done; echo "setor: $r"
r=$(rs p01_confere_pista.cs 40); echo "pista do setor: $r"; echo "$r" | grep -q "semColisor=0" || { echo "PISTA INCOMPLETA no setor — parei"; exit 6; }
sleep 3
for teste in "$@"; do
  nome="${PRE}_$(echo $teste | awk '{print $1"_"$2"_"$3$4"_"$6"_"$7"_"$8}' | sed 's/Skate_//; s/\./p/g')"
  # retomada: caso já medido (log com "fim: ok") não roda de novo
  if grep -q "^fim: ok" "$M/${nome}_log.txt" 2>/dev/null; then echo "-- $nome: já medido, pulei"; continue; fi
  [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: parei em $nome"; exit 2; }
  rm -f "$M/${nome}_log.txt" "$M/${nome}_quadros.csv"; rs db_modo_livre.cs 40; sleep 2
  sed "s#@ARG@#$nome $teste#g" "$RS/p01_pista_teste.cs" > "$RS/p01tmp_teste.cs"
  echo "-- $nome: $(rs p01tmp_teste.cs 60)"
  for i in $(seq 1 14); do sleep 5; [ -f "$M/${nome}_log.txt" ] && break; done
  grep -E "RESUMO|perfil|CAIU|TRAVOU|fim:" "$M/${nome}_log.txt" 2>/dev/null | cut -c1-900
done
echo "== fim $(date +%T)"
