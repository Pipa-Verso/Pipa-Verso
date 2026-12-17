# "_colisor" ligado no núcleo (editor ou build) cuja origem na fonte NÃO está ligada (desligada ou já apagada) = parede invisível.
# Exceção: Marquise_elev.001_colisor (vem do prefab das torres; lei das torres). Uso: python fantasma_nucleo.py fonte.pkl nucleo.pkl
import sys, collections, importlib, numpy as np
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts")
import base
base.carregar(sys.argv[1]); from base import *
fonte = collections.defaultdict(list)
for gid, g in GO.items():
    t = GO2TR.get(gid)
    if t: fonte[g["nome"]].append((np.array(mundo(t)[0]), ativo_hier(t)))
importlib.reload(base); base.carregar(sys.argv[2]); from base import *
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or c["en"] == "0" or c["trig"] == "1": continue
    n = GO[gid]["nome"]
    if not n.endswith("_colisor") or not ativo_hier(tid) or n.startswith("Marquise_elev"): continue
    p = np.array(mundo(tid)[0])
    if any(f[1] and np.linalg.norm(f[0] - p) < 0.06 for f in fonte.get(n[:-8], [])): continue
    print("%s\tx %.1f z %.1f\t%s" % (n, p[0], p[2], caminho(tid)))
