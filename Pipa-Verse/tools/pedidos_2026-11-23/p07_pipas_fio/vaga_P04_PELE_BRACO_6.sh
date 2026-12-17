#!/bin/bash
# Vaga P04_PELE_BRACO_6 (25/11, coordenador): conferência → laço → fora da malha → pegada, com aplicar10/12/11. É o mesmo roteiro da _5
# com PARTE=resto (aplica e decide só esses itens; laço e fora estão no mesmo patch aplicar12 e ficam só se os dois passarem; a pegada,
# aplicar11, fica ou sai sozinha). Mesmas travas, fila (linha P04_PELE_BRACO_6), teto TETO_ATE, conferência e commit só dos caminhos.
PARTE=resto VAGA=P04_PELE_BRACO_6 exec bash "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/vaga_P04_PELE_BRACO_5.sh" "$@"
