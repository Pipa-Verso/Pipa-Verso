#!/bin/bash
# t02 rodada9 (13/11) — só o coordenador roda, com a trava do Unity e o editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# 1) Pedalar.cs por trecho único (patch9.py; não toca na linha 640 da rodada8):
#    TOQUE do bunny hop sem pular quadro (clipe não anda no toque; q30,5→q33 a 30 q/s = ritmo do clipe aprovado), DECOLAGEM (pop) a 30 q/s
#    (era 75), POSE PARADA com a sola no chão de verdade embaixo dos pés (sobe o corpo ≤ 2 cm, antes do IK das mãos).
# 2) Resources/pose_pedalar_bmx.json: pé ESQ +0,55 mm (Blender, pedalar_bmx_PEDAL1311; só LeftUpLeg/LeftLeg mudam no JSON).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_pedalar_bmx.json
D=agentes_12-11/t02_manobras_bike1/rodada9; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes/Pedalar.cs" ] && [ -f "$D/antes/pose_pedalar_bmx.json" ] || { rmdir "$T"; echo "sem antes/"; exit 1; }
  cp "$D/antes/Pedalar.cs" "$F"; cp "$D/antes/pose_pedalar_bmx.json" "$J"
else
  cp "$F" "$D/antes/Pedalar.cs"; cp "$J" "$D/antes/pose_pedalar_bmx.json"
  PYTHONIOENCODING=utf-8 python "$D/patch9.py" "$F" || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
  cp "$D/unity/pose_pedalar_bmx.json" "$J" && cmp "$D/unity/pose_pedalar_bmx.json" "$J" || { cp "$D/antes/Pedalar.cs" "$F"; cp "$D/antes/pose_pedalar_bmx.json" "$J"; rmdir "$T"; echo "NAO: JSON não copiou"; exit 1; }
fi
rmdir "$T"; grep -c "rodada9" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T" && { cp "$D/antes/Pedalar.cs" "$F"; cp "$D/antes/pose_pedalar_bmx.json" "$J"; rmdir "$T"; }; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada9 (toque/decolagem do bunny hop, sola no chão parado, pé esq pedalar +0,55 mm) $(date +%H:%M)"
