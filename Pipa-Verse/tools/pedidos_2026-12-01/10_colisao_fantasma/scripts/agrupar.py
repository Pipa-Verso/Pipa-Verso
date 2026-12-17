# Agrupa os fantasmas salientes (>2 cm acima do chão visível) em quadrados de 20 m e mede perto das rotatórias.
import pickle, numpy as np, sys, collections, os
H = os.path.dirname(os.path.abspath(__file__))
R = pickle.load(open(os.path.join(H, "..", "fantasma2.pkl"), "rb"))
ROT = [(180,188,15),(562,188,15),(180,70,15),(180,559,11),(562,559,11),(562,-130,11),(-205,188,11),(999,188,11)]
for cam, d in R.items():
    TF, sobe = d["TF"], d["sobe"]; sal = sobe > 0.02
    if sal.sum() == 0: continue
    C = TF[sal].mean(1); s = sobe[sal]
    A = 0.5*np.linalg.norm(np.cross(TF[sal][:,1]-TF[sal][:,0], TF[sal][:,2]-TF[sal][:,0]), axis=1)
    n = np.cross(TF[sal][:,1]-TF[sal][:,0], TF[sal][:,2]-TF[sal][:,0]); ny = np.abs(n[:,1])/(np.linalg.norm(n,axis=1)+1e-12)
    print("=== %s: %d tri salientes, área %.1f m² (%d paredes |ny|<0.5), altura acima do chão: mediana %.3f, >5 cm %d, >10 cm %d, >30 cm %d" % (cam, sal.sum(), A.sum(), (ny<0.5).sum(), np.median(s), (s>0.05).sum(), (s>0.10).sum(), (s>0.30).sum()))
    q = collections.defaultdict(list)
    for c, h, a in zip(C, s, A): q[(int(np.floor(c[0]/20))*20, int(np.floor(c[2]/20))*20)].append((h, a))
    top = sorted(q.items(), key=lambda kv: -sum(1 for h,a in kv[1] if h>0.05))[:25]
    for (x, z), l in top:
        hs = np.array([h for h,a in l]); print("   x%5d z%5d : %4d tri (%5.1f m²), >5 cm %4d, máx %.2f m" % (x, z, len(l), sum(a for h,a in l), (hs>0.05).sum(), hs.max()))
    for cx, cz, r in ROT:
        dd = np.hypot(C[:,0]-cx, C[:,2]-cz); m = dd < r+12
        if m.any(): print("   rotatória (%d,%d): %d tri salientes no anel/entorno (r<%d), >5 cm %d, máx %.2f m, y %.2f..%.2f" % (cx, cz, m.sum(), r+12, (s[m]>0.05).sum(), s[m].max(), TF[sal][m][:,:,1].min(), TF[sal][m][:,:,1].max()))
