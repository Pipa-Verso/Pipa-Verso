#!/bin/sh
# Refaz o Digo avatar inteiro, na ordem (cada passo roda no Blender visível pela fila).
cd "$(dirname "$0")"
for p in ajuste_grosso ajuste_fino ajuste_olhos_boca assar_pele texturas_pos palpebras rig_corpo pecas pesos_velhos esconder_pele sobrancelha_expr canto_olho palpebra_fecha palpebra_envolve; do
  echo "== $p"; sh bl.sh $p.py 2400 | grep -v "Baking map" | tail -6
done
