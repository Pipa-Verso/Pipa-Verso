#!/bin/bash
# t29 FASE A: tira a rabiola do planador (Planador.cs, 1 linha), fora do Play, confere compilação; desfaz sozinho se der error CS.
# Não precisa de cena nem de Play. Uso: bash "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t29_planar_rabiola/aplicar.sh"
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/t29_planar_rabiola
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
until mkdir agentes_12-11/travas/Planador.cs 2>/dev/null; do echo "trava Planador.cs ocupada"; sleep 5; done
cp ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Planador.cs $D/antes/Planador_na_hora_$(date +%H%M).cs
python $D/aplicar.py; ok=$?
rmdir agentes_12-11/travas/Planador.cs
[ $ok = 0 ] || { echo "falhou aplicar"; exit 1; }
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); tail -n +$n0 "$L" | grep "error CS" | head -10; echo "erros CS: $n"
if [ "$n" != "0" ] && tail -n +$n0 "$L" | grep "error CS" | grep -q "Planador.cs"; then
  echo "ERRO no Planador.cs: desfazendo"
  until mkdir agentes_12-11/travas/Planador.cs 2>/dev/null; do sleep 5; done
  python $D/aplicar.py desfazer; rmdir agentes_12-11/travas/Planador.cs; bash rs.sh estado.cs 120 >/dev/null; exit 1
fi
[ "$n" = "0" ] && echo "- APLICADO $(date +%H:%M) (Planador.cs: chamada AtualizarRabiola() trocada por comentário; 0 error CS)" >> $D/relatorio.md
