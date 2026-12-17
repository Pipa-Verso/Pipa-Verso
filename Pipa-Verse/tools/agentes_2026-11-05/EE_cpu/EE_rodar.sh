#!/bin/bash
# EE_rodar.sh <script_base.cs> <ARG> [timeout] -> copia o script trocando @ARG@ e roda pelo rs.sh
D="/d/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/EE_cpu"
B="$1"; A="$2"; T="${3:-120}"
N="$D/_run_$(basename "$B" .cs)_$A.cs"
sed "s/@ARG@/$A/" "$D/$B" > "$N"
bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" "$N" "$T"
