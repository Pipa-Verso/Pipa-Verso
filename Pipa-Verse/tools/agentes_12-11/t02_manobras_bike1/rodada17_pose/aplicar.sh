#!/bin/bash
# t02 rodada17-pose — APLICAR no Unity a montar BMX _TENIS1611 (perna D afastada do quadro em q7–q12 e q21–q34: calça do jogo
# fora do Frameset). Só o coordenador roda, COM a trava do Unity (.trava_unity + fila) e SÓ depois do "aprovado" do Eduardo no Blender.
# Uso: bash aplicar.sh (de qualquer pasta).   Desfazer: bash aplicar.sh desfazer
# Troca SÓ 1 arquivo de Resources (não mexe em .cs, cena, prefab nem FBX). pose_parado_bmx.json da rodada17 = a de Resources (dados
# iguais, só o nome da ação muda) → não é copiada.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada17_pose
RES=../PipaVerse-Unity63/Assets/PipaVerse/Resources
ARQS="pose_montar_bmx.json"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada copiado"; exit 1; }
mkdir -p "$D/antes"
if [ "$1" = "desfazer" ]; then
  for a in $ARQS; do [ -f "$D/antes/$a" ] || { echo "sem cópia de $a em antes/"; exit 1; }; done
  for a in $ARQS; do cp "$D/antes/$a" "$RES/$a"; done; echo "devolvidas as anteriores (rodada6)"
else
  for a in $ARQS; do [ -f "$D/unity/$a" ] || { echo "falta $D/unity/$a"; exit 1; }; done
  for a in $ARQS; do [ -f "$D/antes/$a" ] || cp "$RES/$a" "$D/antes/$a"; done
  for a in $ARQS; do cp "$D/unity/$a" "$RES/$a"; done
  for a in $ARQS; do cmp -s "$D/unity/$a" "$RES/$a" && echo "ok $a" || { echo "FALHOU cópia $a"; exit 1; }; done
fi
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'      # AssetDatabase.Refresh
for i in $(seq 1 30); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10; echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS')"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
