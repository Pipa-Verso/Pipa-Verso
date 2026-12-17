# t17 rodada7 — lê curvas de um .anim Humanoid (YAML do Unity), sem Unity: RootT/RootQ e alvos dos pés (LeftFootT/RightFootT…)
import re, sys, io

def curvas(arq):
    s = io.open(arq, encoding="utf-8").read().replace("\r\n", "\n")
    i0 = s.index("m_FloatCurves:"); i1 = s.index("m_PPtrCurves:")
    blocos = s[i0:i1].split("\n    attribute: ")
    out = {}; corpo = blocos[0]
    for b in blocos[1:]:
        at = b.split("\n", 1)[0].strip()
        ks = [(float(t), float(v)) for t, v in re.findall(r"time: ([-\d.eE]+)\s+value: ([-\d.eE]+)", corpo)]
        out[at] = ks; corpo = b
    return out

if __name__ == "__main__":
    c = curvas(sys.argv[1])
    nomes = sys.argv[2:] or ["RootT.x", "RootT.y", "RootT.z", "LeftFootT.x", "LeftFootT.y", "LeftFootT.z", "RightFootT.x", "RightFootT.y", "RightFootT.z"]
    n = len(c[nomes[0]])
    print("chaves", n, "t", c[nomes[0]][0][0], "->", c[nomes[0]][-1][0])
    print("q   " + " ".join("%11s" % x for x in nomes))
    for i in range(n): print("%3d " % i + " ".join("%11.4f" % c[x][i][1] for x in nomes))
