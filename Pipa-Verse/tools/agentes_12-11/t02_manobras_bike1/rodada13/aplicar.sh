#!/bin/bash
# t02 rodada13 (15/11) — só o coordenador roda, trava do Unity, editor FORA do Play. Desfazer: bash aplicar.sh desfazer
# patch13.py (em cima da rodada12): Pedalar.cs — na mistura pedalar→pulo o pedalar vai no referencial da BIKE (que arfa até 20° e
# sobe no pop), não do chão (mão×manopla 125→26 mm no pulo A da prova12). Jogador.cs — sobrecarga PoseCenaTransicao(..., origemAnterior,
# rotAnterior) (método novo, nada existente muda).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts; FP=$S/Pedalar.cs; FJ=$S/Jogador.cs
D=agentes_12-11/t02_manobras_bike1/rodada13; TP=agentes_12-11/travas/Pedalar.cs; TJ=agentes_12-11/travas/Jogador.cs
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando ($r)"; exit 1; }
mkdir "$TP" || { echo "NAO: Pedalar.cs com trava de outro"; exit 1; }
mkdir "$TJ" || { rmdir "$TP"; echo "NAO: Jogador.cs com trava de outro"; exit 1; }
soltar() { rmdir "$TP" "$TJ" 2>/dev/null; }
if [ "$1" = "desfazer" ]; then
  [ -f "$D/antes/Pedalar.cs" ] && [ -f "$D/antes/Jogador.cs" ] || { soltar; echo "sem antes/"; exit 1; }
  cp "$D/antes/Pedalar.cs" "$FP"; cp "$D/antes/Jogador.cs" "$FJ"
else
  cp "$FP" "$D/antes/Pedalar.cs"; cp "$FJ" "$D/antes/Jogador.cs"        # relê do DISCO (outro agente pode ter mudado)
  PYTHONIOENCODING=utf-8 python "$D/patch13.py" "$FP" "$FJ" || { soltar; echo "NAO apliquei (trecho mudou)"; exit 1; }
fi
soltar; echo "rodada13: Pedalar $(grep -c rodada13 "$FP") | Jogador $(grep -c rodada13 "$FJ")"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh refresh.cs 120 > /dev/null
for i in $(seq 1 40); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [[ "$s" == "compilando=False" ]] && break; sleep 5; done
n=$(tail -n +$n0 "$L" | grep -c 'error CS'); echo "erros CS: $n"
if [ "$n" -gt 0 ] && [ "$1" != "desfazer" ]; then tail -n +$n0 "$L" | grep 'error CS' | head -5
  mkdir "$TP" && mkdir "$TJ" && { cp "$D/antes/Pedalar.cs" "$FP"; cp "$D/antes/Jogador.cs" "$FJ"; soltar; }
  bash rs.sh refresh.cs 120 > /dev/null; echo "DESFEITO"; exit 1; fi
git -C .. status --short PipaVerse-Unity63/ProjectSettings
echo "APLICADO t02 rodada13 (pedalar da mistura preso à bike no pulo) $(date +%H:%M)"
