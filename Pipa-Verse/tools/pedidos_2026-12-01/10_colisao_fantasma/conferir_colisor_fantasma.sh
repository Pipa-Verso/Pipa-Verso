#!/bin/bash
# Lote 01/12/2026, item 10 (02/12): conferência OBRIGATÓRIA depois de toda build (lei sem-regressão).
# Lê do disco (sem Unity): a cena fonte e o núcleo da cópia Web que a build acabou de gerar; conta os "_colisor" ligados
# no núcleo cujo objeto de origem está DESLIGADO na fonte (parede invisível). Tem que dar 0, senão "BUILD FALHOU".
# Uso: bash conferir_colisor_fantasma.sh   (código de saída 1 = falhou)
R="D:/Pipa Verse/Pipa-Verse"; W="D:/Pipa Verse/PipaVerse-Web"
A="$R/tools/pedidos_2026-12-01/10_colisao_fantasma"; T="$A/conferencia"; mkdir -p "$T"
cd "$A/scripts" || exit 1
python indice.py "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "$T/fonte.pkl" || { echo "BUILD FALHOU: índice da fonte"; exit 1; }
python indice.py "$W/Assets/PipaVerse/Cenas/ReeloCity.unity" "$T/nucleo.pkl" || { echo "BUILD FALHOU: índice do núcleo da cópia"; exit 1; }
python fantasmas_build.py "$T/fonte.pkl" "$T/nucleo.pkl" "$T/fantasmas.tsv" || { echo "BUILD FALHOU: conferência não rodou"; exit 1; }
N=$(grep -c . "$T/fantasmas.tsv"); echo "colisores fantasmas no núcleo da build: $N (lista: $T/fantasmas.tsv)"
[ "$N" = 0 ] && echo "COLISOR FANTASMA: OK" || { echo "BUILD FALHOU: $N colisores de objeto desligado viraram parede invisível"; exit 1; }
