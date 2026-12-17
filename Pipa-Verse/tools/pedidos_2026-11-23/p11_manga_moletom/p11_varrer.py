# P11 — varredura dos parâmetros da forma numa malha exportada: área no repouso, dentro (régua P07 e régua dura).
# Uso: python p11_varrer.py <entrada.npz> "X1=0.30,L2=0.02" ["..."]
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p11_forma as pf, p11_asset
pm = pf.pm; a = p11_asset.ler_asset(pm.ASSET); z = np.load(sys.argv[1])
for esp in sys.argv[2:]:
    kw = {k: float(v) for k, v in (p.split("=") for p in esp.split(",") if p)}
    s, R0, R = pf.calcular(z, a["bp"], log=lambda *x: None, **kw)
    m0 = s.malha(R0); m1 = s.malha(R, s.Dn, s.cls0); d = np.linalg.norm(R - R0, axis=1); mex = (d[s.tri] > 1e-5).any(1)
    r = pm.area3(R, s.tri)[mex] / pm.area3(R0, s.tri)[mex]
    lin = []
    for rot, est, A, Ap in pm.quadros(m0)[1:]:
        Q = m1.posar(A); d1, p1 = pm.dentro_solda(m1, Q); d2, p2 = pm.dentro_solda(m1, Q, 0.0)
        lin.append(f"{rot.split('_')[0]} {len(d1)}/{p1*1000:.0f} dura {len(d2)}/{p2*1000:.0f}")
    pele = pf.pele; zona = (np.abs(R0[:, 0]) > 0.11) & (np.abs(R0[:, 0]) < 0.34) & (R0[:, 1] > 0.84); pl = []
    for rot, est, A, Ap in pm.quadros(m0):
        S = pele.posar(Ap); pl.append(f"{int((np.abs(pm.tr.voltas(S, pele.tri, m0.posar(A)[zona])) > 0.5).sum())}>{int((np.abs(pm.tr.voltas(S, pele.tri, m1.posar(A)[zona])) > 0.5).sum())}")
    lin.append("PELE(zona) " + " ".join(pl))
    print(f"{esp} | mexem {int((d>1e-5).sum())} v, máx {d.max()*1000:.0f} mm | área repouso {r.min():.2f}–{r.max():.2f} (fora: {int(((r<0.6)|(r>1.6)).sum())}) | " + " ; ".join(lin), flush=True)
