#!/bin/sh
# Abre o Blender (GUI) da bicicletaria/loja de skate com a fila própria.
B="/c/Program Files/Blender Foundation/Blender 5.2/blender.exe"
T="$(cd "$(dirname "$0")" && pwd -W)"
F="$T/../../cenarios/Lojas/Lojas_Bike_Skate.blend"
if [ -f "$F" ]; then "$B" "$F" --python "$T/fila_rodas.py" >"$T/blender_log.txt" 2>&1 &
else "$B" --python "$T/fila_rodas.py" >"$T/blender_log.txt" 2>&1 & fi
