#!/bin/bash
# 19/10/2026: carretel vazio aprovado + correções da vitrine (armação, cabresto, trucks, rótulo dos botões, baú mais claro).
# SÓ com o Unity fora do Play; senão não copia nada.
cd "/d/Pipa Verse/Pipa-Verse"
r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"')
[[ "$r" == *"play=False compilando=False"* ]] || { echo "Unity ocupado ($r): nada copiado"; exit 1; }
U=PipaVerse-Unity63; A=$U/Assets/PipaVerse/Scripts/Demo; S=tools/manobras/unity/Scripts/Demo
mkdir -p $U/Assets/PipaVerse/Resources/Lojas && cp tools/loja/bau/unity/Carretel_Vazio.glb $U/Assets/PipaVerse/Resources/Lojas/
for f in VitrinePrevia Inventario; do cp $A/$f.cs $U/Backups/${f}_antes_carretel_1910.cs; cp $S/$f.cs $A/$f.cs; done
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; wc -l < "$L" > /tmp/l0
bash tools/rs.sh compilar_manobras.cs 60 | grep -o '"result":"[^"]*"'
sleep 30
for i in $(seq 1 30); do r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r"; tail -n +$(cat /tmp/l0) "$L" | grep -E "error CS" | sort -u | head
bash tools/rs.sh montar_bau_loja.cs 300 2>&1 | grep -oE '"result":"[^"]*"|error CS[^"]*'
