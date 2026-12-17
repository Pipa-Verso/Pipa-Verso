import pickle, numpy as np, os
H = os.path.dirname(os.path.abspath(__file__))
R = pickle.load(open(os.path.join(H, "..", "fantasma2.pkl"), "rb"))
for cam, d in R.items():
    TF, sobe = d["TF"], d["sobe"]
    k = np.round(np.sort(TF.reshape(len(TF), 9).reshape(-1,3,3).round(4).view([('', TF.dtype)]*3).reshape(-1,3), axis=1).view(TF.dtype).reshape(len(TF), 9), 4)
    _, idx = np.unique(k, axis=0, return_index=True)
    T = TF[idx]; s = sobe[idx]
    A = 0.5*np.linalg.norm(np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]), axis=1)
    m2, m5, m10 = s > 0.02, s > 0.05, s > 0.10
    print("%-55s fantasmas únicos %6d (%.0f m²) | >2 cm %5d (%.0f m²) | >5 cm %5d | >10 cm %5d | máx %.2f m (colisão total %d)" % (cam[-55:], len(T), A.sum(), m2.sum(), A[m2].sum(), m5.sum(), m10.sum(), s.max(), d["n"]))
