#!/bin/sh
# 17/10/2026: converte em sequência os clipes das manobras (um por vez na fila do Blender do skate) e junta o resumo.
cd "$(dirname "$0")"
: > lote_aereas/resumo.txt
for f in lote_aereas/*.py; do
  echo "=== $(basename $f .py)" >> lote_aereas/resumo.txt
  sh bl_skate.sh "$f" 1500 | grep -v "^sentido\|^altura\|^Info\|^salvo\|^OK" >> lote_aereas/resumo.txt
done
echo FIM >> lote_aereas/resumo.txt
