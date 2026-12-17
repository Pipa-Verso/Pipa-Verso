# Item 9 (01/12) — SÓ LEITURA. Mede, em cada perna de cruzamento do gerador (tools/malha/unity/trafego_rede.json,
# saída do cidade_viaria.py), o ângulo entre o "u" usado para desenhar a faixa de pedestre e a direção REAL da rua
# naquele ponto, e a distância do centro do cruzamento ao eixo da rua. u torto = faixa torta.
import json, math, os, sys
from shapely.geometry import LineString, Point

AQUI = os.path.dirname(os.path.abspath(__file__))
REDE = r"D:\Pipa Verse\Pipa-Verse\tools\malha\unity\trafego_rede.json"
d = json.load(open(REDE, encoding="utf-8"))
vias = d["vias"]; J = d["juncoes"]
FTP_LARG = 4.0

linhas = []
tot = 0; tortas = []
for ji, j in enumerate(J):
    if j.get("rot"): continue
    p = Point(j["p"])
    for pe in j["pernas"]:
        v = vias[pe["via"]]; ln = LineString(v["pts"]); u = pe["u"]
        tot += 1
        dist_eixo = ln.distance(p)
        # centro da faixa desenhada (cidade_viaria.py:568-570)
        base = (j["p"][0] + u[0] * j["raio"], j["p"][1] + u[1] * j["raio"])
        f = (base[0] + u[0] * (1.0 + FTP_LARG / 2), base[1] + u[1] * (1.0 + FTP_LARG / 2))
        # direção real da rua no trecho da faixa: tangente do eixo no ponto mais próximo do centro da faixa
        t = ln.project(Point(f)); a = ln.interpolate(max(0, t - 2)); b = ln.interpolate(min(ln.length, t + 2))
        tx, ty = b.x - a.x, b.y - a.y; L = math.hypot(tx, ty) or 1; tx, ty = tx / L, ty / L
        ang = math.degrees(math.acos(min(1, abs(u[0] * tx + u[1] * ty))))
        fora = ln.distance(Point(f))   # centro da faixa fora do eixo da rua (m)
        w = float(v["larg"])
        linhas.append((ang, fora, ji, j["p"], v["nome"], v["classe"], w, dist_eixo, len(j["pernas"]), f))
        if ang > 3 or fora > 0.5: tortas.append(linhas[-1])

tortas.sort(key=lambda r: -r[0])
out = open(os.path.join(AQUI, "auditar_pernas.txt"), "w", encoding="utf-8")
def pr(*a):
    print(*a); print(*a, file=out)
pr("pernas de cruzamento comum (sem rotatória):", tot)
pr("pernas com u torto > 3 graus ou centro da faixa > 0,5 m fora do eixo:", len(tortas))
for lim in (3, 5, 10, 20, 30):
    pr("  ângulo > %2d graus: %d" % (lim, sum(1 for r in linhas if r[0] > lim)))
pr("\nang(graus) | centro fora do eixo (m) | junção | p (x,z) | via | classe | largura | centro do cruz. ao eixo (m) | nº pernas | centro da faixa")
for r in tortas:
    pr("%6.1f | %5.2f | J%03d | (%.1f, %.1f) | %s | %s | %.1f | %.2f | %d | (%.1f, %.1f)" % (r[0], r[1], r[2], r[3][0], r[3][1], r[4], r[5], r[6], r[7], r[8], r[9][0], r[9][1]))
out.close()
