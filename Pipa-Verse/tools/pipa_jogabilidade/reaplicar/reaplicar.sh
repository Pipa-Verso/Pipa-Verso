#!/bin/bash
# Aplica a pipa/bike de 30/10 sobre os arquivos de uma pasta (cópias planas do Assets atual). Uso: bash reaplicar.sh <pasta>
set -e; R="$(cd "$(dirname "$0")" && pwd)"; W="$1"; J="$R/.."
python "$R/pipa_p1.py" "$W/Pipa.cs" "$R/pipa_bloco.cs"
python "$R/pipa_p2.py" "$W"
python "$R/pipa_p3.py" "$W"
cp "$J/novo/CombateLinha.cs" "$W/CombateLinha.cs"
