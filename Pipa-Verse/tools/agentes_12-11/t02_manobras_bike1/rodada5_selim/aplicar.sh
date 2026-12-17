#!/bin/bash
# t02 rodada5-selim — APLICAR no Unity o selim novo das 4 BMX + a pose pedalar SENTADO refeita (com o tênis).
# NÃO RODAR antes do Eduardo aprovar o bike_genies_selim_APROVAR_2026-11-13.blend E decidir o que fazer com as outras ações
# (o selim 5,5 cm mais alto entra 20–43 mm no corpo no sprint, bunny hop e 18 manobras aprovadas — ver relatorio.md).
# Só o coordenador roda, COM a trava do Unity (.trava_unity + fila). Uso: bash aplicar.sh   |  Desfazer: bash aplicar.sh desfazer
# Troca: Resources/pose_pedalar_sentado_bmx.json  +  Seat/Iron Bar nos 4 prefabs Objetos/BMX/BMX_<cor>.prefab (script t02_selim_aplicar.cs,
# rodado pelo rs.sh — nenhum .cs vai para Assets). Não mexe em cena (sem override de Seat/Iron Bar nas cenas), FBX nem .cs do jogo.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_12-11/t02_manobras_bike1/rodada5_selim
A=../PipaVerse-Unity63/Assets/PipaVerse
JS=Resources/pose_pedalar_sentado_bmx.json
PREF="Objetos/BMX/BMX_Azul.prefab Objetos/BMX/BMX_Vermelha.prefab Objetos/BMX/BMX_Lilas.prefab Objetos/BMX/BMX_Preta.prefab"
[ -d .trava_unity ] || { echo "NAO: pegue a trava do Unity antes (.trava_unity)"; exit 1; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False compilando=False"* ]] || { echo "NAO: editor em Play/compilando — nada feito"; exit 1; }
mkdir -p "$D/antes/unity/Objetos/BMX" "$D/antes/unity/Resources"
if [ "$1" = "desfazer" ]; then
  for f in $JS $PREF; do [ -f "$D/antes/unity/$f" ] || { echo "sem cópia de $f"; exit 1; }; done
  for f in $JS $PREF; do cp "$D/antes/unity/$f" "$A/$f"; done; echo "devolvidos: pose sentada antiga + 4 prefabs antigos"
else
  [ -f "$D/unity/pose_pedalar_sentado_bmx.json" ] || { echo "falta unity/pose_pedalar_sentado_bmx.json"; exit 1; }
  # cópia do antes (só na 1ª vez)
  for f in $JS $PREF; do [ -f "$D/antes/unity/$f" ] || cp "$A/$f" "$D/antes/unity/$f"; done
  cp "$D/unity/pose_pedalar_sentado_bmx.json" "$A/$JS"
  cmp -s "$D/unity/pose_pedalar_sentado_bmx.json" "$A/$JS" && echo "ok $JS" || { echo "FALHOU cópia $JS"; exit 1; }
  cp "$D/t02_selim_aplicar.cs" ue/rs/t02_selim_aplicar.cs
  bash rs.sh t02_selim_aplicar.cs 120
  for f in $PREF; do grep -q "y: 0.8052865" "$A/$f" && echo "ok selim novo em $f" || echo "FALHOU $f"; done
fi
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'      # AssetDatabase.Refresh
for i in $(seq 1 30); do s=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); echo "$s"; [[ "$s" == "compilando=False" ]] && break; sleep 4; done
tail -n +$n0 "$L" | grep "error CS" | head -10; echo "erros CS: $(tail -n +$n0 "$L" | grep -c 'error CS')"
git -C .. status --short PipaVerse-Unity63/ProjectSettings
