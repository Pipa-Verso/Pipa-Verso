#!/usr/bin/env bash
# Envia um passo (arquivo .py ou stdin) para o Blender ao vivo e mostra o log.
#   ./enviar_blender.sh nome_do_passo < passo.py
FILA="$(dirname "$0")/_fila_blender"
mkdir -p "$FILA"
nome="$(date +%H%M%S%N | cut -c1-12)_$1"
cat > "$FILA/$nome.tmp" && mv "$FILA/$nome.tmp" "$FILA/$nome.py"
for _ in $(seq 1 1200); do
  [ -f "$FILA/$nome.log" ] && { cat "$FILA/$nome.log"; rm -f "$FILA/$nome.log"; exit 0; }
  sleep 0.5
done
echo "[timeout] Blender nao respondeu ao passo $nome"; exit 1
