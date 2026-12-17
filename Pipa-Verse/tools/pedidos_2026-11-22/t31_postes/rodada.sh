#!/bin/bash
# T31 (22/11/2026): um Play por setores (save de teste, sem gravar) e o censo dos postes (t31_censo.cs) nos pontos dados.
# Uso: bash rodada.sh <rotulo> <raio> "<x,z|x,z|...>" [mais scripts: "arquivo.cs;ARG" ...]
# Pré-requisito: trava do Unity com o T31 (quem chama pega e solta).
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=pedidos_2026-11-22/t31_postes; ROT=$1; RAIO=$2; PTS=$3; shift 3; L=$D/rodada_$ROT.log
S="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir -p $D/save; cp "$S/jogador.json" $D/save/; [ -f "$S/jogador.json.bak" ] && cp "$S/jogador.json.bak" $D/save/
echo "$(date +%T) save antes: $(md5sum "$S/jogador.json")" >> $L
r(){ timeout $(( ${2:-60} + 40 )) bash rs.sh $1 ${2:-60} 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | cut -c1-3000; }
fim(){ echo "$(date +%T) saindo do Play" >> $L; r parar_play.cs 120 >> $L; sleep 15
  cp $D/save/jogador.json "$S/jogador.json"; [ -f $D/save/jogador.json.bak ] && cp $D/save/jogador.json.bak "$S/jogador.json.bak"
  cmp "$S/jogador.json" $D/save/jogador.json && echo "save devolvido (cmp ok): $(md5sum "$S/jogador.json")" >> $L
  r com_gravar.cs >> $L; echo "=== FIM $(date +%T)" >> $L; }
espera(){ local and=$1 n=$2; for k in $(seq 1 $n); do sleep 15
  x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[A-Za-z]*'); [[ "$x" == "play=True" ]] || { echo "$(date +%T) PLAY CAIU ($x)" >> $L; return 1; }
  grep -q "^fim" "$and" 2>/dev/null && return 0; done; return 1; }
echo "$(date +%T) entrando no Play ($ROT)" >> $L
r sem_gravar.cs >> $L; r play_on.cs 120 >> $L; sleep 30; r fundo_on.cs >> $L; r continuar_sem_gravar.cs >> $L; r fundo_on.cs >> $L
for k in $(seq 1 90); do x=$(r db_entrar_cidade.cs 50); echo "$(date +%T) $x" >> $L; [[ "$x" == *"jogo=True"* ]] && break; sleep 20; done
[[ "$x" == *"jogo=True"* ]] || { echo "CIDADE NÃO CARREGOU" >> $L; fim; exit 1; }
sleep 90; r db_modo_livre.cs >> $L; r fechar_dialogo.cs >> $L
if [ -n "$PTS" ]; then
  rm -f $D/andamento_$ROT.txt
  sed "s#@ARG@#$ROT;$RAIO;$PTS#g" $D/t31_censo.cs > ue/rs/t31tmp_censo.cs
  echo "$(date +%T) $(r t31tmp_censo.cs 60)" >> $L
  N=$(echo "$PTS" | tr '|' '\n' | wc -l); espera $D/andamento_$ROT.txt $(( N * 4 + 8 )); cat $D/andamento_$ROT.txt >> $L
fi
for extra in "$@"; do
  f=${extra%%;*}; a=${extra#*;}; b=$(basename $f .cs)
  sed "s#@ARG@#$a#g" $f > ue/rs/t31tmp_$b.cs; rm -f $D/andamento_$b.txt
  echo "$(date +%T) $b: $(r t31tmp_$b.cs 60)" >> $L
  espera $D/andamento_$b.txt 80; cat $D/andamento_$b.txt >> $L
done
fim
