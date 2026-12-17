#!/bin/bash
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"; B="D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A"
cp "$B/antes/PipasModelos.cs" "$S/Scripts/PipasModelos.cs"; cp "$B/antes/Missao.cs" "$S/Scripts/Demo/Missao.cs"; cp "$B/antes/JogoCapitulo2Desafio.cs" "$S/Scripts/JogoCapitulo2Desafio.cs"
rm -f "$S/Resources/PipasModelos/npc_distribuicao.json" "$S/Resources/PipasModelos/npc_distribuicao.json.meta"; echo desfeito
