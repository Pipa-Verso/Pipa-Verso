#!/bin/bash
# o12c (13/11/2026): portões/portas das casas protegidos (passagens_portas.json em Resources) + esquina medida pela guia.
# SÓ com a trava do Unity e fora do Play. Não grava cena nenhuma.
set -e
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; RES="$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/Povoamento"
N="$R/tools/agentes_2026-11-12/o12c_novo"; A="$R/tools/agentes_2026-11-12/o12c_antes_2026-11-13d"
[ -d "$R/tools/.trava_unity" ] || { echo "SEM TRAVA"; exit 1; }
bash "$R/tools/rs.sh" so_play.cs 30 | grep -q '"result":"play=False' || { echo "editor em Play ou ocupado: não aplico"; exit 1; }
cmp -s "$S/Mundo/VagasEstacionados.cs" "$A/VagasEstacionados.cs" || { echo "MUDOU desde a cópia: VagasEstacionados.cs"; exit 1; }
cp "$N/VagasEstacionados.cs" "$S/Mundo/"; cp "$N/passagens_portas.json" "$RES/"
python "C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/compilar.py" | tail -5
bash "$R/tools/rs.sh" o12c_refresh.cs 120 | grep -o '"result":"[^"]*"'
echo "aplicado; conferir compilando=False e 0 'error CS' no Editor.log"
