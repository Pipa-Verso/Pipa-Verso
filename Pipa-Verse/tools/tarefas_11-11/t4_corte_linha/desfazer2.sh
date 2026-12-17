#!/bin/bash
# 11/11/2026 tarefa 4b: volta a versão de antes do instalar2 (fica a tarefa 4 da primeira instalação)
T="D:/Pipa Verse/Pipa-Verse/tools/tarefas_11-11/t4_corte_linha"; A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
B="$T/antes2_instalar"; [ -f "$B/Missao.cs" ] || B="$T/antes2"
cp "$B/CombateLinha.cs" "$A/Scripts/CombateLinha.cs"; cp "$B/Missao.cs" "$A/Scripts/Demo/Missao.cs"; cp "$B/JogoCapitulo2Desafio.cs" "$A/Scripts/JogoCapitulo2Desafio.cs"
cp "$B/AjustesCorteLinha.cs" "$A/Scripts/AjustesCorteLinha.cs"; cp "$B/ajustes_corte_linha.json" "$A/Resources/ajustes_corte_linha.json"
cd "D:/Pipa Verse/Pipa-Verse/tools" && bash rs.sh estado.cs 120 > /dev/null 2>&1; echo DESFEITO
