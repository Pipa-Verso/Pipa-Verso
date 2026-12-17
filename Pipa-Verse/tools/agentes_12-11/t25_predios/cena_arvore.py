# t25: hierarquia + posição mundial a partir do pickle (só leitura)
import pickle, sys
D = pickle.load(open("cena.pkl", "rb")); go, tr, pi, mf = D["go"], D["tr"], D["pi"], D["mf"]
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return [aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz]
def qrot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    p = qmul(qmul(q, [vx, vy, vz, 0]), [-x, -y, -z, w]); return p[:3]
# aplicar mods das prefab instances nos transforms stripped
pi_name = {}
for pid, d in pi.items():
    for tgt, path, val in d["mods"]:
        if path == "m_Name": pi_name[pid] = val
for fid, t in tr.items():
    if t["strip"] and t["pi"]:
        d = pi[t["pi"]]; t["father"] = d["parent"]
        for tgt, path, val in d["mods"]:
            for k, key in (("pos","m_LocalPosition"),("rot","m_LocalRotation"),("scl","m_LocalScale")):
                if path.startswith(key + "."):
                    idx = "xyzw".index(path[-1]);
                    try: t[k][idx] = float(val)
                    except: pass
        t["name"] = pi_name.get(t["pi"], "PREFAB")
    else:
        g = go.get(t["go"]); t["name"] = g["name"] if g else "?"
kids = {}
for fid, t in tr.items(): kids.setdefault(t["father"], []).append(fid)
W = {}
def world(fid):
    if fid in W: return W[fid]
    t = tr[fid]
    if t["father"] in tr:
        pp, pr, ps = world(t["father"])
        sp = [t["pos"][i]*ps[i] for i in range(3)]
        rp = qrot(pr, sp); p = [pp[i]+rp[i] for i in range(3)]; r = qmul(pr, t["rot"]); s = [ps[i]*t["scl"][i] for i in range(3)]
    else: p, r, s = t["pos"], t["rot"], t["scl"]
    W[fid] = (p, r, s); return W[fid]
sys.setrecursionlimit(10000)
