#!/bin/sh
# cópia de segurança nova do TODAS mantendo no máximo 3 (apaga as mais antigas)
D="/d/Pipa Verse/Pipa-Verse/Animacoes/Blender"
sh "$(dirname "$0")/disco3.sh" || exit 1
cp "$D/golpes_genies_TODAS_GTA4_2026-10-16.blend" "$D/golpes_genies_TODAS_GTA4_seg_$(date +%Y-%m-%d_%H%M).blend"
ls -1t "$D"/golpes_genies_TODAS_GTA4_seg_*.blend | tail -n +4 | while read f; do rm -f "$f"; echo "apagada $f"; done
ls -1t "$D"/golpes_genies_TODAS_GTA4_seg_*.blend
