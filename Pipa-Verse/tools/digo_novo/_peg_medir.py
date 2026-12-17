import bpy, sys, importlib, numpy as np
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo")
import digo_lib as L_; importlib.reload(L_); from digo_lib import *
for t in R.animation_data.nla_tracks: t.mute = True
R.animation_data.action = None
CUR = globals().get("CUR", {"Thumb": (20, 25, 25), "Index": (45, 60, 35), "Middle": (50, 65, 40), "Ring": (55, 70, 40), "Pinky": (60, 72, 40)})
RAIO = 0.0216; L = "Left"
a0, u, npal, fdir = pegada_cilindro(L); uw = np.array((mw.to_3x3() @ u).normalized()); g = L_._grupos(); dom = g["dom"]
for desce, av in globals().get("CASOS", ((0.034, 0.012), (0.038, 0.012), (0.038, 0.020), (0.042, 0.016))):
    zera(); dobrar_dedos(L, CUR); co, _ = malha_atual(); aw = np.array(mw @ (a0 + npal * desce + fdir * av))
    out = []
    for nome in sorted(set(x for x in dom if x.startswith(L + "Hand"))):
        ids = np.nonzero(dom == nome)[0]; v = co[ids] - aw; d = np.linalg.norm(v - np.outer(v @ uw, uw), axis=1); m = np.abs(v @ uw) < 0.08
        if m.any():
            x = 1000 * (float(d[m].min()) - RAIO)
            if x < 3: out.append(f"{nome.replace(L + 'Hand', '') or 'palma'} {x:.1f}")
    print(f"desce {1000*desce:.0f} avança {1000*av:.0f}:", " | ".join(out))
zera()
