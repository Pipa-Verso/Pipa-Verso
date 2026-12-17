import pickle, numpy as np, os
D = pickle.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "cena_indice.pkl"), "rb"))
GO, TR, MF, PI, MR = D["GO"], D["TR"], D["MF"], D["PI"], D["MR"]
def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); v = np.array(v)
    return 2*np.dot(u, v)*u + (w*w - np.dot(u, u))*v + 2*w*np.cross(u, v)
def qmul(a, b):
    x1,y1,z1,w1 = a; x2,y2,z2,w2 = b
    return (w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2)
def local_pi(pi):
    p = [0,0,0]; r = [0,0,0,1]; s = [1,1,1]
    for t, path, val in PI[pi]["mods"]:
        for ax, k in zip("xyz", range(3)):
            if path == "m_LocalPosition."+ax: p[k] = float(val)
            if path == "m_LocalScale."+ax: s[k] = float(val)
        for ax, k in zip("xyzw", range(4)):
            if path == "m_LocalRotation."+ax: r[k] = float(val)
    return tuple(p), tuple(r), tuple(s)
cache = {}
def mundo(tid):
    if tid in cache: return cache[tid]
    t = TR.get(tid)
    if t is None: return ((0,0,0),(0,0,0,1),(1,1,1))
    if t["stripped"]:
        p, r, s = local_pi(t["pi"]); pai = PI[t["pi"]]["pai"]
    else:
        p, r, s = t["p"], t["r"], t["s"]; pai = t["pai"]
    if pai and pai != "0":
        P, Rr, S = mundo(pai)
        wp = tuple(np.array(P) + qrot(Rr, np.array(S)*np.array(p))); wr = qmul(Rr, r); ws = tuple(np.array(S)*np.array(s))
    else: wp, wr, ws = p, r, s
    cache[tid] = (wp, wr, ws); return cache[tid]
def caminho(tid):
    out = []
    while tid and tid != "0" and tid in TR:
        t = TR[tid]
        if t["stripped"]:
            pi_ = PI.get(t["pi"]) or {}; out.append("[PI:%s]" % (pi_.get("src") or "?")[:8]); tid = pi_.get("pai")
        else:
            out.append(GO.get(t["go"], {}).get("nome", "?")); tid = t["pai"]
    return "/".join(reversed(out))
