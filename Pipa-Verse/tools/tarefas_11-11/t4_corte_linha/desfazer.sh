#!/bin/bash
# 11/11/2026 tarefa 4: volta a versão de antes da instalação (antes_instalar/) e apaga os arquivos novos
T="D:/Pipa Verse/Pipa-Verse/tools/tarefas_11-11/t4_corte_linha"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
B="$T/antes_instalar"; [ -f "$B/Pipa.cs" ] || B="$T/antes"
cp "$B/CombateLinha.cs" "$A/Scripts/CombateLinha.cs"; cp "$B/Pipa.cs" "$A/Scripts/Pipa.cs"; cp "$B/Missao.cs" "$A/Scripts/Demo/Missao.cs"
rm -f "$A/Scripts/AjustesCorteLinha.cs" "$A/Scripts/AjustesCorteLinha.cs.meta" "$A/Scripts/Audio/SomLinhaCortando.cs" "$A/Scripts/Audio/SomLinhaCortando.cs.meta"
rm -f "$A/Resources/ajustes_corte_linha.json" "$A/Resources/ajustes_corte_linha.json.meta" "$A/Resources/Sons/linha_cortando.wav" "$A/Resources/Sons/linha_cortando.wav.meta"
rmdir "$A/Resources/Sons" 2>/dev/null && rm -f "$A/Resources/Sons.meta"
cd "D:/Pipa Verse/Pipa-Verse/tools" && bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
echo DESFEITO
