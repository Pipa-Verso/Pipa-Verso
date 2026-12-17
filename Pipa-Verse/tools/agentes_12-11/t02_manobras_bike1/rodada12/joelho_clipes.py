# t02 rodada12 — joelho (ângulo interno quadril–joelho–pé, como o t02_prova11.cs mede) dos clipes JSON, sem o Unity.
# A pose aplicada é rotação de MUNDO por osso: R * D * repouso (PoseCalculadaGenies), as pernas sem IK depois (só as mãos).
import json, math, os
RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../../PipaVerse-Unity63/Assets/PipaVerse/Resources")
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def rot(q, v):
    x, y, z, w = q; vx, vy, vz = v
    # v' = q v q*
    t = (2*(y*vz-z*vy), 2*(z*vx-x*vz), 2*(x*vy-y*vx))
    return (vx+w*t[0]+y*t[2]-z*t[1], vy+w*t[1]+z*t[0]-x*t[2], vz+w*t[2]+x*t[1]-y*t[0])
def slerp(a, b, t):
    d = sum(x*y for x, y in zip(a, b))
    if d < 0: b = tuple(-x for x in b); d = -d
    if d > 0.9995:
        r = tuple(x + (y - x)*t for x, y in zip(a, b)); n = math.sqrt(sum(x*x for x in r)); return tuple(x/n for x in r)
    th = math.acos(d); s = math.sin(th)
    return tuple((math.sin((1-t)*th)*x + math.sin(t*th)*y)/s for x, y in zip(a, b))
class Clipe:
    def __init__(s, nome):
        d = json.load(open(os.path.join(RES, nome + ".json"), encoding="utf-8-sig"))
        s.Q = d["quadros"]; o = d["ossos"]; s.n = len(o); r = d["rot"]
        s.q = lambda f, i: tuple(r[(f*s.n + i)*4:(f*s.n + i)*4 + 4])
        s.idx = {k: o.index(k) for k in ("LeftUpLeg", "LeftLeg", "RightUpLeg", "RightLeg")}
    def D(s, q, osso):
        q = min(max(q, 0.0), s.Q - 1); a = int(math.floor(q)); b = min(a + 1, s.Q - 1)
        return slerp(s.q(a, s.idx[osso]), s.q(b, s.idx[osso]), q - a)
BAIXO = (0.0, -1.0, 0.0)
def ang(u, v):
    d = sum(x*y for x, y in zip(u, v)) / math.sqrt(sum(x*x for x in u) * sum(x*x for x in v))
    return math.degrees(math.acos(max(-1, min(1, d))))
def joelhos(c1, q1, c2=None, q2=0.0, m2=0.0):
    out = []
    for lado in ("Left", "Right"):
        th = c1.D(q1, lado + "UpLeg"); sh = c1.D(q1, lado + "Leg")
        if c2 is not None and m2 > 0.001:
            th = slerp(th, c2.D(q2, lado + "UpLeg"), m2); sh = slerp(sh, c2.D(q2, lado + "Leg"), m2)
        out.append(180.0 - ang(rot(th, BAIXO), rot(sh, BAIXO)))
    return out
if __name__ == "__main__":
    for nome in ("pose_pedalar_bmx", "pose_bmx_bunnyhop"):
        c = Clipe(nome)
        print(nome, " ".join("%d:%.0f/%.0f" % ((q,) + tuple(joelhos(c, q))) for q in range(c.Q)))
