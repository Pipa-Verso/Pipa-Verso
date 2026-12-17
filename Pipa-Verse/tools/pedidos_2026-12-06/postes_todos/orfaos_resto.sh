#!/bin/bash
# pt06 (06/12): dos assets de malha usados pelo que saiu (pt06_assets_resto.txt), lista os que ninguém mais cita (guid fora de toda
# cena/prefab/asset/material/json do Assets e do ProjectSettings, menos _Recovery). Só lê. Saída: orfaos_resto.txt e citados_resto.txt.
R="D:/Pipa Verse/Pipa-Verse"; D="$R/tools/pedidos_2026-12-06/postes_todos"; A="$R/PipaVerse-Unity63"; T="$D/_guids.tsv"
: > "$T"
cut -f1 "$D/pt06_assets_resto.txt" | grep . | while read -r p; do m="$A/$p.meta"; [ -f "$m" ] && echo "$(grep -m1 '^guid:' "$m" | awk '{print $2}')	$p" >> "$T"; done
cut -f1 "$T" > "$D/_g.txt"
grep -rHoF -f "$D/_g.txt" --include=*.unity --include=*.prefab --include=*.asset --include=*.mat --include=*.json --include=*.controller --exclude-dir=_Recovery "$A/Assets" "$A/ProjectSettings" 2>/dev/null | sort -u > "$D/_achados_resto.txt"
: > "$D/orfaos_resto.txt"; : > "$D/citados_resto.txt"
while IFS=$'\t' read -r g p; do
  q=$(grep -F ":$g" "$D/_achados_resto.txt" | cut -d: -f1-2 | grep -v -F "$A/$p" | head -3 | tr '\n' ' ')
  if [ -z "$q" ]; then echo "$p" >> "$D/orfaos_resto.txt"; else echo "$p	$q" >> "$D/citados_resto.txt"; fi
done < "$T"
echo "assets $(wc -l < "$T"), órfãos $(wc -l < "$D/orfaos_resto.txt"), citados $(wc -l < "$D/citados_resto.txt")"
