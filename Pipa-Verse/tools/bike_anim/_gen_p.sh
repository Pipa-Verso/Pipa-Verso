#!/bin/sh
# gera uma manobra com os parâmetros do otimizador (_otm_<man>.json)
M=$1
cat > _genp_$M.py <<PY
import json
PARAM_G = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/_otm_$M.json", encoding="utf-8"))["params"]
MANOBRA_G = "$M"
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/bmx_manobras.py", encoding="utf-8").read(), "bmx_manobras.py", "exec"))
PY
cp _genp_$M.py fila_manobras/$(date +%s%N)__genp_$M.py
