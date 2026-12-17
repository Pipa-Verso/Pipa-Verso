# P11 — grava as transformações por osso de cada quadro real do jogo (ajustadas pelo medidor do P07 nos .obj gravados no Play)
# para o Blender montar as poses: medidas/quadros.npz  (A_<quadro> = peça, 25 ossos x 4 x 3; S_<quadro> = pele, 67 ossos x 4 x 3)
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p11_medir as pm, p11_asset
a = p11_asset.ler_asset(pm.ASSET); m0 = pm.MalhaArr("o", a["pos"], a["W"], a["I"], a["tri"], a["bp"]); d = {}
for rot, est, A, Ap in pm.quadros(m0): d["A_" + rot] = A; d["S_" + rot] = Ap; print(rot, est)
np.savez(os.path.join(os.path.dirname(os.path.abspath(__file__)), "medidas", "quadros.npz"), **d)
