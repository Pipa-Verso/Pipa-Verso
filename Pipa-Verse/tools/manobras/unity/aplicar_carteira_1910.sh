#!/bin/bash
# 19/10/2026: carteira inicial 2000/300 + nível das peças na pipa empinada + lixa mais clara. SÓ com o Unity fora do Play.
cd "/d/Pipa Verse/Pipa-Verse"
r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"')
[[ "$r" == *"play=False compilando=False"* ]] || { echo "Unity ocupado ($r): nada copiado"; exit 1; }
U=PipaVerse-Unity63; A=$U/Assets/PipaVerse/Scripts; S=tools/manobras/unity/Scripts
for f in JogoBike JogoSkate Pipa JogoEquipamento; do cp $A/$f.cs $U/Backups/${f}_antes_carteira_1910.cs; cp $S/$f.cs $A/$f.cs; done
cp $A/Demo/EstadoDemo.cs $U/Backups/EstadoDemo_antes_carteira_1910.cs; cp $S/Demo/EstadoDemo.cs $A/Demo/EstadoDemo.cs
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; wc -l < "$L" > /tmp/l0
bash tools/rs.sh compilar_manobras.cs 60 | grep -o '"result":"[^"]*"'
sleep 30
for i in $(seq 1 30); do r=$(bash tools/rs.sh estado_play_manobras.cs 60 2>&1 | grep -o '"result":"[^"]*"'); [[ "$r" == *"compilando=False"* ]] && break; done
echo "$r"; tail -n +$(cat /tmp/l0) "$L" | grep -E "error CS" | sort -u | head
bash tools/rs.sh teste_carteira_nova.cs 60 2>&1 | grep -oE '"result":"[^"]*"|error CS[^"]*'
