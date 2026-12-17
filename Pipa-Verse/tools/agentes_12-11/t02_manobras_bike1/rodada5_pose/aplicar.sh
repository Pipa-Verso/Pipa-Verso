#!/bin/bash
# t02 rodada5-pose — APLICAR no Unity as 3 poses corrigidas (pé×pedal com o tênis, Lei do Eduardo item 5). Só o coordenador roda,
# COM a trava do Unity (.trava_unity + fila). Uso: bash aplicar.sh (de qualquer pasta).   Desfazer: bash aplicar.sh desfazer
# Troca SÓ 3 arquivos de Resources (não mexe em .cs, cena, prefab nem FBX):
#   pose_pedalar_bmx.json  pose_pedalar_bmx_sprint.json  pose_bmx_bunnyhop.json
# NÃO troca pose_pedalar_sentado_bmx.json (pedalar devagar ≤ 5 m/s, sentado): ver relatorio.md — precisa decisão do Eduardo (selim).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada5_pose
RES=../PipaVerse-Unity63/Assets/PipaVerse/Resources
ARQS="pose_pedalar_bmx.json pose_pedalar_bmx_sprint.json pose_bmx_bunnyhop.json"
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada copiado"; exit 1; }
if [ "$1" = "desfazer" ]; then
  for a in $ARQS; do [ -f "$D/antes/$a" ] || { echo "sem cópia de $a em antes/"; exit 1; }; done
  for a in $ARQS; do cp "$D/antes/$a" "$RES/$a"; done; echo "devolvidas as aprovadas antigas"
else
  for a in $ARQS; do [ -f "$D/unity/$a" ] || { echo "falta $D/unity/$a"; exit 1; }; done
  # cópia do antes (só na 1ª vez: não sobrescreve a aprovada antiga com a nova)
  for a in $ARQS; do [ -f "$D/antes/$a" ] || cp "$RES/$a" "$D/antes/$a"; done
  for a in $ARQS; do cp "$D/unity/$a" "$RES/$a"; done
  for a in $ARQS; do cmp -s "$D/unity/$a" "$RES/$a" && echo "ok $a" || { echo "FALHOU cópia $a"; exit 1; }; done
fi
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'      # AssetDatabase.Refresh
for i in $(seq 1 30); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10; echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS')"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
