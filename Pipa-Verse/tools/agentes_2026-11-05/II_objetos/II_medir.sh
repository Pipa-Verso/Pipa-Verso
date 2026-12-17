#!/bin/bash
# II (05/11/2026): uma medição da ativação no editor pelo método do HH (cidade aditiva, fila ligada) + contagem + fotos em Play.
# Uso: II_medir.sh <rotulo>   (rotulo = antes | depois ...). Precisa da trava tools/.trava_unity (dono "II objetos").
cd "D:/Pipa Verse/Pipa-Verse/tools"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"; D=agentes_2026-11-05/II_objetos; M=$D/medicoes; mkdir -p $M
echo "$1" > $D/rotulo.txt
bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'
bash rs.sh HH_ab.cs 30 | grep -o '"result":"[^"]*"'
bash rs.sh sem_gravar.cs 30 | grep -o '"result":"[^"]*"'
n0=$(wc -l < "$L"); bash ue.sh c/menuleve/play_abertura.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do sleep 4; tail -n +$n0 "$L" | grep -q "\[MenuLeve\] menu inicial" && break; done
bash rs.sh fundo_on.cs 30 | grep -o '"result":"[^"]*"'
sleep 6; bash rs.sh FF_prof_on.cs 30 | grep -o '"result":"[^"]*"'; n0=$(wc -l < "$L"); bash ue.sh c/menuleve/continuar.cs 30 | grep -o '"result":"[^"]*"'
for i in $(seq 1 45); do sleep 4; tail -n +$n0 "$L" | grep -q "\[Ativacao\] FIM" && break; done
sleep 3; bash rs.sh II_prof_fisica.cs 280 | grep -o '"result":"[^"]*"' | cut -c1-400
tail -n +$n0 "$L" | grep "\[Ativacao\]\|\[MenuLeve\]\|\[CortePorTamanho\]\|Exception\|error CS\|RenderMeshInstanced\|PlantasInstanciadas" > $M/editor_$1.txt
bash rs.sh fundo_on.cs 30 | grep -o '"result":"[^"]*"'
sleep 8; bash rs.sh II_conferir.cs 90 | grep -o '"result":"[^"]*"'
if [ "$1" = antes ]; then echo gravar > $D/colisao_arg.txt; else echo "conferir $1" > $D/colisao_arg.txt; fi
bash rs.sh II_colisao.cs 60 | grep -o '"result":"[^"]*"'
echo "andar $1" > $D/colisao_arg.txt; bash rs.sh II_colisao.cs 60 | grep -o '"result":"[^"]*"'; sleep 20; cat $M/colisao_andar_$1.txt
while read -r nome x y z ang pit; do
  [ -z "$nome" ] && continue; [[ "$nome" == \#* ]] && continue
  echo "$1_$nome $x $y $z $ang $pit" > $D/foto_arg.txt
  bash rs.sh II_foto.cs 30 | grep -o '"result":"[^"]*"'; sleep 6
done < $D/foto_lista.txt
sleep 2; n1=$(wc -l < "$L")
bash ue.sh c/stop.cs 30 | grep -o '"result":"[^"]*"'
sleep 5; tail -n +$n0 "$L" | grep -c "Exception" | sed 's/^/excecoes desde o Continuar: /'
grep "integrada:\|quadro longo\|FIM\|Exception" $M/editor_$1.txt | head -8
