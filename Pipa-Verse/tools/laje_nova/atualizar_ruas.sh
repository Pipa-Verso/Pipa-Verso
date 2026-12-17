#!/bin/sh
# Sempre que a planta das ruas mudar: exporta linhas (Blender) -> calcula calçadas (shapely) -> regenera ruas.
cd "$(dirname "$0")"
./ln.sh r_exp_linhas.py 60 && python calc_calcadas.py
