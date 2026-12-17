#!/bin/bash
# NN (06/11/2026): uma medição completa no editor principal (cópia do II_medir.sh do agente II, método do HH: cidade aditiva,
# fila ligada): ativação da cidade (Editor.log + maior quadro no Profiler), contagens, colisão das frentes, andar pelo trajeto
# fixo (NN_rota.txt) medindo CPU/render/batches, e fotos em Play com a câmera do jogo. Uso: NN_medir.sh <rotulo>.
# Precisa da trava tools/.trava_unity (dono "NN malhas"). O save é copiado antes e conferido com cmp no fim.
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; D=agentes_2026-11-06/NN_malhas; M=$D/medicoes; mkdir -p $M
SV="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p $D/save_$1; cp -p "$SV/jogador.json" "$SV/jogador.json.bak" $D/save_$1/ 2>/dev/null
grep -q "NN malhas" .trava_unity/dono.txt || { echo "SEM A TRAVA"; exit 1; }
echo "$1" > $D/rotulo.txt; echo "$1" > $D/andar_arg.txt
bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'
bash rs.sh HH_ab.cs 30 | grep -o '"result":"[^"]*"'
bash rs.sh sem_gravar.cs 30 | grep -o '"result":"[^"]*"'
n0=$(wc -l < "$L"); bash ue.sh c/menuleve/play_abertura.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do sleep 4; tail -n +$n0 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done
bash rs.sh fundo_on.cs 30 | grep -o '"result":"[^"]*"'
sleep 6; bash rs.sh FF_prof_on.cs 30 | grep -o '"result":"[^"]*"'; n0=$(wc -l < "$L"); bash ue.sh c/menuleve/continuar.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 60); do sleep 4; tail -n +$n0 "$L" | grep -q "\[Ativacao\] FIM" && break; done
sleep 3; bash rs.sh NN_prof_fisica.cs 280 | grep -o '"result":"[^"]*"' | cut -c1-300
tail -n +$n0 "$L" | grep "\[Ativacao\]\|\[MenuLeve\]\|\[CortePorTamanho\]\|Exception\|error CS\|PlantasInstanciadas" > $M/editor_$1.txt
bash rs.sh fundo_on.cs 30 | grep -o '"result":"[^"]*"'
sleep 8; bash rs.sh NN_conferir.cs 90 | grep -o '"result":"[^"]*"' | cut -c1-600
if [ ! -f $D/frentes_boxes.txt ]; then echo gravar > $D/colisao_arg.txt; else echo "conferir $1" > $D/colisao_arg.txt; fi
bash rs.sh NN_colisao.cs 60 | grep -o '"result":"[^"]*"'
echo "andar $1" > $D/colisao_arg.txt; bash rs.sh NN_colisao.cs 60 | grep -o '"result":"[^"]*"'; sleep 20; cat $M/colisao_andar_$1.txt
# andar pelo trajeto (2 vezes)
for v in 1 2; do
  echo "${1}_$v" > $D/andar_arg.txt; rm -f $M/andar_${1}_$v.txt
  bash rs.sh NN_andar.cs 30 | grep -o '"result":"[^"]*"' | cut -c1-300
  for i in $(seq 1 120); do sleep 5; [ -f $M/andar_${1}_$v.txt ] && break; done
  tail -1 $M/andar_${1}_$v.txt | cut -c1-400
done
while read -r nome x y z ang pit; do
  [ -z "$nome" ] && continue; [[ "$nome" == \#* ]] && continue
  echo "$1_$nome $x $y $z $ang $pit" > $D/foto_arg.txt
  bash rs.sh NN_foto.cs 30 | grep -o '"result":"[^"]*"'; sleep 7
done < $D/foto_lista.txt
sleep 2
bash ue.sh c/stop.cs 30 | grep -o '"result":"[^"]*"'
sleep 5; tail -n +$n0 "$L" | grep -c "Exception" | sed 's/^/excecoes desde o Continuar: /'
grep "integrada:\|FIM" $M/editor_$1.txt | head -4
cmp "$SV/jogador.json" $D/save_$1/jogador.json && echo "SAVE IGUAL ($1)" || echo "SAVE DIFERENTE ($1)"
