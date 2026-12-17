import glob, os, json, numpy as np, sys
sys.path.insert(0, os.path.dirname(__file__)); from ler import ler
for c in sorted(glob.glob(os.path.join(os.path.dirname(__file__), 'dump', '*.bin'))):
    d = ler(c); P = d['P'][0]; usados = np.unique(np.concatenate([s.ravel() for s in d['subs']]))
    Pu = P[usados]; mn, mx = Pu.min(0), Pu.max(0)
    # quantos vértices longe do corpo (mais de 1 m do eixo vertical)
    r = np.hypot(Pu[:, 0], Pu[:, 2])
    print(f"{os.path.basename(c)[:-4]:34s} nv {d['nv']:6d} usados {len(usados):6d} alt {mx[1]-mn[1]:.2f} y[{mn[1]:+.2f},{mx[1]:+.2f}] x[{mn[0]:+.2f},{mx[0]:+.2f}] z[{mn[2]:+.2f},{mx[2]:+.2f}] longe>0.8m {int((r>0.8).sum())}")
