#!/bin/bash
# OO: trocar_json.sh antes|novo — põe em Resources os 4 JSON do braço (antes = os antigos do BB, novo = os aprovados 06/11)
R="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources"; B="/d/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco"
[ "$1" = antes ] && O="$B/antes" || O="$B/unity_stage"
for n in pose_segurar_foto foto_na_mao_quadros pose_pegar_foto_chao pegar_foto_chao_quadros; do cp "$O/$n.json" "$R/$n.json"; cmp "$O/$n.json" "$R/$n.json" && echo "$n=$1"; done
cd "/d/Pipa Verse/Pipa-Verse/tools"; bash rs.sh oo_reimportar_json.cs 60 | tail -1 | grep -o '"result":"[^"]*"'
