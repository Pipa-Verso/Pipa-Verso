# t17 rodada9 — compara (só leitura) dois Avatar .asset do Unity: mapa humano, T-pose (m_HumanDescription.m_Skeleton) e
# eixos compilados (m_Human.m_Skeleton.m_AxesArray: preQ/postQ/sgn/limites) que fazem a conversão músculo<->osso.
import re, sys, math, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
A = R + "AvatarProprio/EsqueletoAvatar_Humanoide.asset"
B = R + "AvataresOffline/Jogador/Jogador_Avatar.asset"
if len(sys.argv) > 2: A, B = sys.argv[1], sys.argv[2]
V = r"\{x: ([-\de.]+), y: ([-\de.]+), z: ([-\de.]+)(?:, w: ([-\de.]+))?\}"
def vec(s):
    m = re.search(V, s); return tuple(float(g) for g in m.groups() if g is not None)
def ler(p):
    L = open(p, encoding="utf-8").read().split("\n")
    i_hd = next(i for i, l in enumerate(L) if l.startswith("  m_HumanDescription:"))
    mapa, esq = {}, {}
    i = i_hd
    while i < len(L):
        l = L[i]
        if l.startswith("    - m_BoneName:"):
            mapa[L[i+1].split(":", 1)[1].strip()] = l.split(":", 1)[1].strip()
        if l.startswith("    - m_Name:"):
            esq[l.split(":", 1)[1].strip()] = (vec(L[i+2]), vec(L[i+3]))
        i += 1
    # eixos compilados
    ax = []
    for i, l in enumerate(L[:i_hd]):
        if l.strip().startswith("- m_PreQ:"):
            d = {"pre": vec(l), "post": vec(L[i+1]), "sgn": vec(L[i+2])}
            for k in range(3, 12):
                s = L[i+k].strip()
                if s.startswith("m_Min:"): d["min"] = vec(s)
                if s.startswith("m_Max:"): d["max"] = vec(s)
                if s.startswith("m_Length:"): d["len"] = float(s.split(":")[1]); break
            ax.append(d)
    return mapa, esq, ax
ma, ea, xa = ler(A); mb, eb, xb = ler(B)
def ang(q1, q2):
    d = abs(sum(a*b for a, b in zip(q1, q2))); return math.degrees(2*math.acos(min(1, d)))
print("A =", A); print("B =", B)
print("mapa humano: %d × %d ossos; diferentes:" % (len(ma), len(mb)),
      [(h, ma.get(h), mb.get(h)) for h in sorted(set(ma) | set(mb)) if ma.get(h) != mb.get(h)] or "nenhum")
print("esqueleto (T-pose): %d × %d ossos; só em A: %s; só em B: %s" % (len(ea), len(eb),
      sorted(set(ea) - set(eb)), sorted(set(eb) - set(ea))))
pior = []
for n in ea:
    if n in eb:
        dp = math.dist(ea[n][0], eb[n][0]) * 1000; dr = ang(ea[n][1], eb[n][1]); pior.append((dr, dp, n))
pior.sort(reverse=True)
print("T-pose, maiores diferenças por osso (graus, mm):", ["%s %.3f° %.2f mm" % (n, r, p) for r, p, n in pior[:6]])
pernas = ["Hips", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot", "LeftToes", "RightToes"]
for h in pernas:
    a, b = ma.get(h), mb.get(h)
    if a in ea and b in eb:
        print("  %-14s %-12s pos %s rot %s | Δ %.3f° %.2f mm" % (h, a, tuple(round(v, 4) for v in ea[a][0]),
              tuple(round(v, 4) for v in ea[a][1]), ang(ea[a][1], eb[b][1]), math.dist(ea[a][0], eb[b][0]) * 1000))
print("eixos compilados: %d × %d" % (len(xa), len(xb)))
dmax = 0
for i, (p, q) in enumerate(zip(xa, xb)):
    d = max(ang(p["pre"], q["pre"]), ang(p["post"], q["post"]))
    s = p["sgn"] != q["sgn"] or max(abs(u - v) for u, v in zip(p.get("min", ()) + p.get("max", ()), q.get("min", ()) + q.get("max", ()))) > 1e-4
    dmax = max(dmax, d)
    if d > 0.01 or s: print("  eixo %d: preQ/postQ Δ %.3f°, sgn %s × %s, lim %s/%s × %s/%s" % (i, d, p["sgn"], q["sgn"], p.get("min"), p.get("max"), q.get("min"), q.get("max")))
print("EIXOS_DIFERENCA_MAX_GRAUS=%.4f" % dmax)
