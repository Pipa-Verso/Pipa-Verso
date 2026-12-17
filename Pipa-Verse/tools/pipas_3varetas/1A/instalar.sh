#!/bin/bash
# 1A: instala as cópias no Assets (rodar de tools/, com a trava já pega). Confere se o Assets mudou desde a cópia "antes".
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
B="D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A"
for f in PipasModelos.cs Demo/Missao.cs JogoCapitulo2Desafio.cs; do
  cmp -s "$S/Scripts/$f" "$B/antes/$(basename $f)" || { echo "MUDOU no Assets desde o antes: $f"; exit 2; }
done
r=$(bash rs.sh so_play.cs 50); echo "$r"; [[ "$r" == *"play=False"* ]] || exit 1
for f in PipasModelos.cs Demo/Missao.cs JogoCapitulo2Desafio.cs; do cp "$B/unity/Scripts/$f" "$S/Scripts/$f"; done
cp "$B/unity/Resources/PipasModelos/npc_distribuicao.json" "$S/Resources/PipasModelos/npc_distribuicao.json"
echo copiado
