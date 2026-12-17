#!/bin/bash
# t04: desfaz (só se o meu código quebrou a compilação): devolve antes/ e apaga os arquivos novos
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; P="$R/tools/agentes_12-11/t04_nado"
cp "$P/antes/Jogador.cs" "$S/Jogador.cs"; cp "$P/antes/Mergulho.cs" "$S/Mergulho.cs"
rm -f "$S/AjustesNado.cs" "$S/AjustesNado.cs.meta" "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/ajustes_nado.json" "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/ajustes_nado.json.meta"
cd "$R/tools"; bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
