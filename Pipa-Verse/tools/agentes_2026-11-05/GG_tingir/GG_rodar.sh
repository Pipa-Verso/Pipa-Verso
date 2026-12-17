#!/bin/bash
# GG_rodar.sh <script_base.cs> <ARG> [timeout] -> copia o script trocando @ARG@ e roda pelo rs.sh (como o EE_rodar.sh)
D="/d/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/GG_tingir"
B="$1"; A="$2"; T="${3:-120}"
N="$D/_run_$(basename "$B" .cs)_$A.cs"
sed "s/@ARG@/$A/" "$D/$B" > "$N"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" "$N" "$T"
