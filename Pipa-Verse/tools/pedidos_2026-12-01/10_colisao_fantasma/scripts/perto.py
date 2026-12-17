import pickle, numpy as np, sys, os
H = os.path.dirname(os.path.abspath(__file__))
R = pickle.load(open(os.path.join(H, "..", "fantasma2.pkl"), "rb"))
cx, cz, rr = float(sys.argv[1]), float(sys.argv[2]), float(sys.argv[3])
for cam, d in R.items():
    TF, sobe, h = d["TF"], d["sobe"], d["h"]; sal = sobe > 0.02
    C = TF.mean(1); m = sal & (np.hypot(C[:,0]-cx, C[:,2]-cz) < rr)
    if not m.any(): continue
    print("==", cam, m.sum())
    for t, s, hh in sorted(zip(TF[m], sobe[m], h[m]), key=lambda a: (round(a[0][:,0].mean()), round(a[0][:,2].mean()))):
        print("   x %.2f..%.2f z %.2f..%.2f  y %.3f..%.3f  chão visível %.3f  sobe %.3f" % (t[:,0].min(), t[:,0].max(), t[:,2].min(), t[:,2].max(), t[:,1].min(), t[:,1].max(), hh, s))
