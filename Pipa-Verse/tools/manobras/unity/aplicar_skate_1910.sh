#!/bin/bash
# 19/10/2026: shape do skate dividido (estampa/lixa/trucks) + vitrine virada pela lixa. SÓ com o Unity fora do Play.
cd "/d/Pipa Verse/Pipa-Verse"
r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"')
[[ "$r" == *"play=False compilando=False"* ]] || { echo "Unity ocupado ($r): nada copiado"; exit 1; }
U=PipaVerse-Unity63; A=$U/Assets/PipaVerse/Scripts; S=tools/manobras/unity/Scripts
cp $A/JogoSkate.cs $U/Backups/JogoSkate_antes_dividir_1910.cs; cp $A/Demo/VitrinePrevia.cs $U/Backups/VitrinePrevia_antes_orientar_1910.cs
cp $S/JogoSkate.cs $A/JogoSkate.cs; cp $S/Demo/VitrinePrevia.cs $A/Demo/VitrinePrevia.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; wc -l < "$L" > /tmp/l0
bash tools/rs.sh compilar_manobras.cs 60 | grep -o '"result":"[^"]*"'
sleep 30
for i in $(seq 1 30); do r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r"; tail -n +$(cat /tmp/l0) "$L" | grep -E "error CS" | sort -u | head
