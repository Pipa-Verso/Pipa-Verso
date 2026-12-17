import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None; zera(); bpy.context.view_layer.update()
co, no = malha_atual(); g = L_._grupos(); dom = g["dom"]
for L, sx in LADOS:
    a0, u, npal, fdir = pegada_cilindro(L); a0w = mw @ a0
    palma = np.nonzero(dom == f"{L}Hand")[0]; p = co[palma] - np.array(a0w)
    along = p @ np.array(fdir); perto = np.abs(along) < 0.02
    print(L, "palma: pele mais longe do osso para o lado da palma (mm):", round(1000 * float((p[perto] @ np.array(npal)).max()), 1))
    for dd in ("Index", "Middle"):
        i = np.nonzero(dom == f"{L}Hand{dd}2")[0]; b = PB[f"{L}Hand{dd}2"]; h = np.array(mw @ b.head); tl = np.array(mw @ b.tail)
        ax = (tl - h) / np.linalg.norm(tl - h); v = co[i] - h; r = np.linalg.norm(v - np.outer(v @ ax, ax), axis=1)
        print(L, dd, "raio do dedo em volta do osso (mm): médio", round(1000 * float(np.median(r)), 1), "máx", round(1000 * float(r.max()), 1))
    toe = np.nonzero(np.isin(dom, [f"{L}ToeBase", f"{L}Foot"]))[0]
    print(L, "sola abaixo do osso da ponta do pé (mm):", round(1000 * float(cab(f"{L}ToeBase").z - co[toe, 2].min()), 1))
for t in R.animation_data.nla_tracks: t.mute = False
