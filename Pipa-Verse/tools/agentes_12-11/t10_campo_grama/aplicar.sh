#!/bin/bash
# t10 (12/11/2026): aplica texturas + shaders + materiais (só assets, nenhuma cena). Com trava do Unity; editor fora do Play.
cd "/d/Pipa Verse/Pipa-Verse/tools"; T="/d/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama"; U="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
for k in $(seq 1 1500); do
  if mkdir .trava_unity 2>/dev/null; then echo "t10 campo grama: aplicar texturas/shader ($(date +%H:%M))" > .trava_unity/dono.txt
    x=$(timeout 80 bash rs.sh so_play.cs 50 | grep -o 'play=[^"]*'); [[ "$x" == *"play=False compilando=False"* ]] && { echo PEGUEI $(date +%H:%M:%S); break; }
    rm -f .trava_unity/dono.txt; rmdir .trava_unity; fi; sleep 2; done
mkdir -p agentes_12-11/travas; until mkdir agentes_12-11/travas/GramaLamina.shader 2>/dev/null; do sleep 10; done
r=$(timeout 80 bash rs.sh so_play.cs 50); if [[ "$r" == *"play=False"* ]]; then
  mkdir -p "$U/Cenario/ReeloCity/Texturas/ChaoNatural"; cp "$T"/texturas/ChaoN_* "$U/Cenario/ReeloCity/Texturas/ChaoNatural/"
  cp "$T/shader/ChaoNatural.shader" "$T/shader/ChaoNatural.hlsl" "$T/shader/ChaoNaturalParams.hlsl" "$U/Shaders/"
  python "$T/patch_lamina.py"
fi
timeout 200 bash rs.sh refresh.cs 180 2>&1 | grep -o '"result":"[^"]*"' ; 
sed "s#@ARG@#aplicar#" ue/rs/t10_aplicar.cs > ue/rs/t10_aplicar_tmp.cs; timeout 400 bash rs.sh t10_aplicar_tmp.cs 380 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | head -5
rmdir agentes_12-11/travas/GramaLamina.shader
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"
rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo SOLTEI $(date +%H:%M:%S)
