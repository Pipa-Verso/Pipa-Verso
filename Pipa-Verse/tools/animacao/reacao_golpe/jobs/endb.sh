#!/bin/sh
# Confere se o .blend terminou de salvar: no formato do Blender 5 (cabeçalho BLENDER17-01) o bloco final "ENDB" fica
# exatamente 32 bytes antes do fim (cabeçalho do bloco + zeros); no formato antigo, 12-16 bytes. Uso: endb.sh [arquivo]
F="${1:-/d/Pipa Verse/Pipa-Verse/Animacoes/Blender/golpes_genies_TODAS_GTA4_2026-10-16.blend}"
if tail -c 32 "$F" | head -c 4 | grep -q "ENDB" || tail -c 16 "$F" | grep -q "ENDB" || tail -c 12 "$F" | head -c 4 | grep -q "ENDB"; then
  echo "ENDB OK ($(stat -c %s "$F") bytes) $(basename "$F")"
else echo "SEM ENDB — ARQUIVO CORROMPIDO: $(basename "$F")"; exit 1; fi
