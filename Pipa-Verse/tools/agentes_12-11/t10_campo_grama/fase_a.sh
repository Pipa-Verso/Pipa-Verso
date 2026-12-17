#!/bin/bash
# t10 FASE A (método novo 15:55): na vez da fila, só aplica (texturas + shaders + materiais; nenhuma cena), confere e solta. Sem Play.
cd "/d/Pipa Verse/Pipa-Verse/tools"; T="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama"; U="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
FILA="agentes_12-11/fila_trava.txt"; grep -qx t10 "$FILA" || echo t10 >> "$FILA"
while true; do
  if [ "$(head -1 "$FILA" | tr -d '\r ')" = "t10" ] && mkdir .trava_unity 2>/dev/null; then
    sed -i '1d' "$FILA"; echo "t10 campo grama: FASE A aplicar assets ($(date +%H:%M), <=5 min)" > .trava_unity/dono.txt; break; fi
  sleep 3; done
for j in $(seq 1 30); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && break; sleep 5; done
echo "PEGUEI $(date +%H:%M:%S) $x"
if [[ "$x" == *"play=False compilando=False"* ]]; then
  mkdir -p agentes_12-11/travas; until mkdir agentes_12-11/travas/GramaLamina.shader 2>/dev/null; do sleep 5; done
  mkdir -p "$U/Cenario/ReeloCity/Texturas/ChaoNatural"; cp "$T"/texturas/ChaoN_* "$U/Cenario/ReeloCity/Texturas/ChaoNatural/"
  cp "$T/shader/ChaoNatural.shader" "$T/shader/ChaoNatural.hlsl" "$T/shader/ChaoNaturalParams.hlsl" "$U/Shaders/"
  python "$T/patch_lamina.py"
  timeout 200 bash rs.sh refresh.cs 180 2>&1 | grep -o '"result":"[^"]*"'
  sed "s#@ARG@#aplicar#" ue/rs/t10_aplicar.cs > ue/rs/t10_aplicar_tmp.cs
  timeout 300 bash rs.sh t10_aplicar_tmp.cs 280 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -5
  rmdir agentes_12-11/travas/GramaLamina.shader
  for j in $(seq 1 20); do x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"compilando=False"* ]] && break; sleep 5; done; echo "$x"
  echo "error CS no log: $(grep -c 'error CS' "$LOCALAPPDATA/Unity/Editor/Editor.log")"
  echo "APLICADO $(date +%H:%M)" >> "$T/relatorio.md"
fi
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S)
git -C "/d/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings
