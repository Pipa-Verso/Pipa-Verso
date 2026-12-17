#!/bin/bash
# 19/10/2026: aplica os .cs preparados (acabamento das peças + ícones das lojas) SÓ com o Unity fora do Play; senão não copia nada.
cd "/d/Pipa Verse/Pipa-Verse"
r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"')
[[ "$r" == *"play=False compilando=False"* ]] || { echo "Unity ocupado ($r): nada copiado"; exit 1; }
U=PipaVerse-Unity63; A=$U/Assets/PipaVerse/Scripts; S=tools/manobras/unity/Scripts
for f in JogoBike JogoSkate; do cp $S/$f.cs $A/$f.cs; done
for f in InventarioRodas Inventario VitrinePrevia; do cp $S/Demo/$f.cs $A/Demo/$f.cs; done
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; wc -l < "$L" > /tmp/l0
bash tools/rs.sh compilar_manobras.cs 60 | grep -o '"result":"[^"]*"'
sleep 30
for i in $(seq 1 30); do r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r"; tail -n +$(cat /tmp/l0) "$L" | grep -E "error CS" | sort -u | head
ls -l --time-style=+%T $U/Library/ScriptAssemblies/Assembly-CSharp.dll
