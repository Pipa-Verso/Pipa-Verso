#!/bin/bash
# foto.sh <rotulo>
D="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/memoria-ram"
sed "s/@ARG@/$1/g" "$D/foto.cs" > "$D/_foto_$1.cs"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" "../../agentes_2026-11-04/memoria-ram/_foto_$1.cs" 240
