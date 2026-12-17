import pickle, numpy as np, sys, os
H = os.path.dirname(os.path.abspath(__file__))
R = pickle.load(open(os.path.join(H, "..", "fantasma2.pkl"), "rb"))
alvo = sys.argv[1]; lim = float(sys.argv[2])
for cam, d in R.items():
    if not cam.endswith(alvo): continue
    TF, sobe, h = d["TF"], d["sobe"], d["h"]; m = sobe > lim
    print("==", cam, m.sum())
    for t, s, hh in zip(TF[m], sobe[m], h[m]):
        print("   x %.2f..%.2f z %.2f..%.2f y %.3f..%.3f chão %.3f sobe %.3f" % (t[:,0].min(), t[:,0].max(), t[:,2].min(), t[:,2].max(), t[:,1].min(), t[:,1].max(), hh, s))
