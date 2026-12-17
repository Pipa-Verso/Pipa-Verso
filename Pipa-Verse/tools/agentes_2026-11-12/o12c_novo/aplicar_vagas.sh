#!/bin/bash
# o12c (13/11/2026): aplica a correção das vagas dos estacionados. SÓ com a trava do Unity e o editor fora do Play.
set -e
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; N="$R/tools/agentes_2026-11-12/o12c_novo"; A="$R/tools/agentes_2026-11-12/o12c_antes_2026-11-13"
[ -d "$R/tools/.trava_unity" ] || { echo "SEM TRAVA"; exit 1; }
bash "$R/tools/rs.sh" so_play.cs 30 | grep -q '"result":"play=False' || { echo "editor em Play ou ocupado: não aplico"; exit 1; }
# só aplica se o Assets ainda é o da cópia de antes (ninguém mexeu depois)
for f in Trafego/TrafegoCidade.cs Mundo/EstacionadosPerto.cs Mundo/CarroEstacionado.cs; do cmp -s "$S/$f" "$A/$(basename $f)" || { echo "MUDOU desde a cópia: $f"; exit 1; }; done
cp "$N/TrafegoCidade.cs" "$S/Trafego/"; cp "$N/EstacionadosPerto.cs" "$N/CarroEstacionado.cs" "$N/VagasEstacionados.cs" "$S/Mundo/"
python "C:/Users/USURIO~2/AppData/Local/Temp/claude/D--Pipa-Verse-Pipa-Verse/0dc3cc47-62cc-461a-a86b-bb97af942136/scratchpad/compilar.py" | tail -5
bash "$R/tools/rs.sh" o12c_refresh.cs 120 | grep -o '"result":"[^"]*"'
echo "aplicado; conferir compilando=False e 0 'error CS' no Editor.log"
