#!/bin/bash
# Copia as texturas exportadas pelo Unity para o projeto Godot e roda a importação do Godot.
# Uso: bash tools/godot/preparar_texturas.sh
E="D:/Pipa Verse/Pipa-Verse/PipaVerse-Godot-Export"
G="D:/Pipa Verse/Pipa-Verse/PipaVerse-Godot"
GODOT="/c/Program Files/Godot/Godot_v4.7.2-stable_win64_console.exe"
mkdir -p "$G/texturas/unity"
# cópia só do que é novo (texturas não mudam de id)
for f in "$E"/texturas/*; do b=$(basename "$f"); [ -f "$G/texturas/unity/$b" ] || cp "$f" "$G/texturas/unity/$b"; done
echo "$(date +%T) texturas no projeto: $(ls "$G/texturas/unity" | grep -vc '\.import$')"
"$GODOT" --path "$G" --import > "$G/ferramentas/import.log" 2>&1
echo "$(date +%T) importação: $(grep -ci 'error' "$G/ferramentas/import.log") linhas com erro"
# 30/11: compressão VRAM + mipmaps (ver texturas_vram.py) e nova importação
python "D:/Pipa Verse/Pipa-Verse/tools/godot/texturas_vram.py"
"$GODOT" --path "$G" --import > "$G/ferramentas/import_vram.log" 2>&1
