#!/bin/bash
# t02 rodada11 (13/11) — só o coordenador roda, trava do Unity, editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# Pedalar.cs (patch11.py, trechos únicos, em cima da rodada10): na entrada do bunny hop o pedivela vai à horizontal na cadência máx.
# do pedalar (11,5 rad/s; era 41) e a mistura pedalar→pulo dura o caminho do pedivela (0,133–0,55 s).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs; J=../PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_pedalar_bmx.json
D=agentes_12-11/t02_manobras_bike1/rodada11; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes/Pedalar.cs" ] || { rmdir "$T"; echo "sem antes/"; exit 1; }
  cp "$D/antes/Pedalar.cs" "$F"
else
  cp "$F" "$D/antes/Pedalar.cs"
  PYTHONIOENCODING=utf-8 python "$D/patch11.py" "$F" || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
rmdir "$T"; grep -c "rodada11" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T" && { cp "$D/antes/Pedalar.cs" "$F"; rmdir "$T"; }; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada11 (pedivela à horizontal na cadência máx. + mistura do tamanho do caminho) $(date +%H:%M)"
