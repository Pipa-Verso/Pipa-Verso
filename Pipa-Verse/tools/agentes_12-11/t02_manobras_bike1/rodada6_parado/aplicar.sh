#!/bin/bash
# t02 rodada6-parado — APLICAR no Unity parado/montar BMX corrigidas (tênis no chão z=0, Lei do Eduardo item 5). Só o coordenador roda,
# COM a trava do Unity (.trava_unity + fila). Uso: bash aplicar.sh (de qualquer pasta).   Desfazer: bash aplicar.sh desfazer
# Troca SÓ 2 arquivos de Resources (não mexe em .cs, cena, prefab nem FBX):
#   pose_parado_bmx.json  pose_montar_bmx.json   (SÓ depois do "aprovado" do Eduardo no Blender)
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada6_parado
RES=../PipaVerse-Unity63/Assets/PipaVerse/Resources
ARQS="pose_montar_bmx.json"   # 15/11: Eduardo aprovou a MONTAR ("tá tudo aprovado"); parado já aplicada 13/11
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
