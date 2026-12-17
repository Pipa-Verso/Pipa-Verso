#!/bin/bash
# t02 rodada12 (15/11) — só o coordenador roda, trava do Unity, editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# Pedalar.cs (patch12.py, 3 trechos únicos, em cima da rodada11): entrada do bunny hop — o pedivela VOLTA à horizontal se ela está
# até 162° para trás (era sempre para a frente: no pulo 1 quase 1 volta), gira a 0,75 × a cadência máx. no pulo e a mistura
# pedalar→pulo dura no mín. 0,25 s (máx. 0,40 s). Simulado (simular_entrada.py): pulo 1 11→6,1°/q, pulo 2 7→5,9°/q.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
F=../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs
D=agentes_12-11/t02_manobras_bike1/rodada12; T=agentes_12-11/travas/Pedalar.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando ($r)"; exit 1; }
mkdir "$T" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes/Pedalar.cs" ] || { rmdir "$T"; echo "sem antes/"; exit 1; }
  cp "$D/antes/Pedalar.cs" "$F"
else
  cp "$F" "$D/antes/Pedalar.cs"                                        # relê do DISCO (outro agente pode ter mudado)
  PYTHONIOENCODING=utf-8 python "$D/patch12.py" "$F" || { rmdir "$T"; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
rmdir "$T"; grep -c "rodada12" "$F"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$T" && { cp "$D/antes/Pedalar.cs" "$F"; rmdir "$T"; }; bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada12 (pedivela volta se a horizontal está atrás, 0,75×cadência, mistura mín. 0,25 s) $(date +%H:%M)"
