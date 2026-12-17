#!/bin/bash
# 19/10/2026: baú aprovado → Unity (glb + texturas + VitrinePrevia) SÓ com o Unity fora do Play; senão não copia nada.
cd "/d/Pipa Verse/Pipa-Verse"
r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"')
[[ "$r" == *"play=False compilando=False"* ]] || { echo "Unity ocupado ($r): nada copiado"; exit 1; }
U=PipaVerse-Unity63; D=$U/Assets/PipaVerse/Lojas/Bau
mkdir -p $D/tex && cp tools/loja/bau/unity/Bau_Loja.glb $D/ && cp tools/loja/bau/unity/tex/*.jpg $D/tex/
cp $U/Assets/PipaVerse/Scripts/Demo/VitrinePrevia.cs $U/Backups/VitrinePrevia_antes_bau_loja_1910.cs
cp tools/manobras/unity/Scripts/Demo/VitrinePrevia.cs $U/Assets/PipaVerse/Scripts/Demo/VitrinePrevia.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; wc -l < "$L" > /tmp/l0
bash tools/rs.sh compilar_manobras.cs 60 | grep -o '"result":"[^"]*"'
sleep 30
for i in $(seq 1 30); do r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r"; tail -n +$(cat /tmp/l0) "$L" | grep -E "error CS" | sort -u | head
bash tools/rs.sh montar_bau_loja.cs 300 2>&1 | grep -oE '"result":"[^"]*"|error CS[^"]*'
