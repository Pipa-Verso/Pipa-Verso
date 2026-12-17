#!/bin/bash
# O12G — UMA troca na cena (só com a trava passada pelo coordenador; editor fora do Play).
# 93_mega recuado até a escada do Terraco_07 + LOD1 velho no cache dos setores (117 e os outros 8 encolhidos).
set -e
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; O="$T/agentes_2026-11-12/o12g"
[ -f "$T/.trava_unity/dono.txt" ] || { echo "SEM TRAVA"; exit 1; }
D="$O/../o12g_antes/2026-11-13_final"; mkdir -p "$D"
cp -p "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity.meta" "$D/"
md5sum "$D/ReeloCity.unity"
# 1) .glb novos do 93 para o Assets
cp "$O/exportar/LP_93_mega_moduler_apartment_building.glb" "$O/exportar/LP_93_mega_moduler_apartment_building_LOD1.glb" "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/"
cd "$T"
# 2) refaz as 9 raízes encolhidas (reimporta os .glb; 93 no centro novo 417,149 / 361,014)
bash rs.sh o12g_div_predios.cs 600 | grep -o '"result":"[^"]*"\|"errorDetails":"[^\]*'
# 3) tira do cache dos setores as malhas velhas desses .glb (LOD0 e LOD1)
bash rs.sh o12g_limpar_cache_setor.cs 300 | grep -o '"result":"[^"]*"\|"errorDetails":"[^\]*'
# 4) confere: prédios x tudo e os 19 postes (lista tem de vir vazia)
bash rs.sh o12g_div_conferir.cs 400 | grep -o '"result":"[^"]*"'; cat "$O/div_conferir.txt"
bash rs.sh o12g_div_bracos.cs 400 | grep -o '"result":"[^"]*"'
# 5) NavMesh do Centro, gravar, medir, compilar
bash rs.sh o12g_nav_Centro2.cs 900 | grep -o '"result":"[^"]*"'
bash rs.sh o12g_gravar_medir.cs 900 | grep -o '"result":"[^"]*"'
md5sum "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
python "C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/compilar.py" | head -3
echo "Depois: gerar os setores de novo (cache das malhas desses prédios foi apagado)."
