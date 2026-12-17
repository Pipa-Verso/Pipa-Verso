#!/bin/bash
# t02 rodada10 (13/11) — só o coordenador roda, com a trava do Unity e o editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# Pedalar.cs (patch10.py, por trecho único, em cima da rodada9): agachar do bunny hop a 30 q/s + mistura pedalar→pulo de 0,133 s;
# SolaNoChao mede a MALHA do pé (vértice mais baixo × chão) na pose parada e sobe o corpo o que faltar (≤ 2 cm). Sem JSON.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_pedalar_bmx.json
D=agentes_12-11/t02_manobras_bike1/rodada10; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes/Pedalar.cs" ] || { rmdir "$T"; echo "sem antes/"; exit 1; }
  cp "$D/antes/Pedalar.cs" "$F"
else
  cp "$F" "$D/antes/Pedalar.cs"
  PYTHONIOENCODING=utf-8 python "$D/patch10.py" "$F" || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
rmdir "$T"; grep -c "rodada10" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T" && { cp "$D/antes/Pedalar.cs" "$F"; rmdir "$T"; }; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada10 (agachar 30 q/s + entrada 0,133 s, sola parada medida na malha) $(date +%H:%M)"
