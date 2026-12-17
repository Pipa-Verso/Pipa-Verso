# Junta os triângulos fantasmas salientes de um objeto em trechos contínuos (ilhas por proximidade de 1,5 m).
import pickle, numpy as np, sys, os
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
H = os.path.dirname(os.path.abspath(__file__))
R = pickle.load(open(os.path.join(H, "..", "fantasma2.pkl"), "rb"))
alvo = sys.argv[1]; lim = float(sys.argv[2]) if len(sys.argv) > 2 else 0.02
for cam, d in R.items():
    if not cam.endswith(alvo): continue
    TF, sobe = d["TF"], d["sobe"]; sal = sobe > lim; T = TF[sal]; s = sobe[sal]
    C = T.mean(1); tr = cKDTree(C[:, [0,2]]); pares = tr.query_pairs(1.5, output_type="ndarray")
    import scipy.sparse as sp
    M = sp.coo_matrix((np.ones(len(pares)), (pares[:,0], pares[:,1])), shape=(len(C), len(C)))
    n, lab = connected_components(M, directed=False)
    out = []
    for k in range(n):
        m = lab == k; t = T[m]
        A = 0.5*np.linalg.norm(np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0]), axis=1).sum()
        out.append((t[:,:,0].min(), t[:,:,0].max(), t[:,:,2].min(), t[:,:,2].max(), m.sum(), A, s[m].max(), t[:,:,1].min(), t[:,:,1].max()))
    out.sort(key=lambda o: -o[5])
    print("== %s: %d trechos" % (cam, len(out)))
    for o in out: print("   x %7.1f..%7.1f  z %7.1f..%7.1f | %4d tri %6.1f m² | sobe até %.2f m | y %.2f..%.2f" % o)
