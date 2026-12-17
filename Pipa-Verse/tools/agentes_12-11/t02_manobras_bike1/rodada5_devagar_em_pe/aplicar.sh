#!/bin/bash
# t02 (13/11, Eduardo escolheu "b"): pedalar devagar usa a pose EM PÉ corrigida (pose_pedalar_bmx), não a sentada (selim baixo da BMX
# deixa joelho >140° e pé dentro do pedal com o tênis). Edição mínima: Pedalar.cs:38 DEVAGAR. Desfazer: bash aplicar.sh desfazer
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; D=agentes_12-11/t02_manobras_bike1/rodada5_devagar_em_pe; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then cp "$D/antes/Pedalar.cs" "$F"; else
  [ -f "$D/antes/Pedalar.cs" ] || cp "$F" "$D/antes/Pedalar.cs"
  grep -q 'const string DEVAGAR = "pose_pedalar_sentado_bmx"' "$F" || { echo "linha 38 mudou: NAO apliquei"; rmdir "$T"; exit 1; }
  sed -i 's#const string DEVAGAR = "pose_pedalar_sentado_bmx",#const string DEVAGAR = "pose_pedalar_bmx" /* t02 13/11 (Eduardo "b"): devagar também em pé — sentado não cabe na lei com o tênis */,#' "$F"
fi
rmdir "$T"; grep -n "const string DEVAGAR" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5; cp "$D/antes/Pedalar.cs" "$F"; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
echo "APLICADO t02 devagar em pé $(date +%H:%M)"
