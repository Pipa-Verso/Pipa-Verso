# -*- coding: utf-8 -*-
# ITEM 11 — fase B (02/12, depois da reprovação do CQ): os 3 que ficaram para trás na fase A.
#   Centro/Poste_043 (8,2 m da guia, encostado no Predio_93, sem fio)  -> beira (0,8 m da guia) + ligação (com postes novos se preciso)
#   Parque/Poste_rua_030.001 (já na beira, sem fio: Predio_050 no caminho) -> ligação com 1–3 postes de energia novos na calçada
#   Praca/Poste_rua_044 (1,6 m da guia, beira a < 5 m do Poste_praca_029) -> desliza ao longo da beira até ≥ 5 m; o vão dele é refeito
# Mesmas regras da fase A (plano11.py: livre(), vao(), RECUSADOS_UNITY, BATEU_UNITY). Busca = Dijkstra sobre pontos de calçada a
# 0,6–1,2 m da guia (grade 1,5 m), custo = comprimento + 15 por poste novo + 40 por travessia de rua (como o I08c).
# Saída: plano11b_unity.txt (M / P / V / R = refazer o vão existente com o poste movido), plano11b.txt.
import os, sys, math, heapq, json
AQUI = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(AQUI, "plano11.py"), encoding="utf-8").read()
exec(src.split("# 2a) mesma calçada")[0])          # postes, chão, livre(), movidos da fase A, vao(), KO
# cena_objs.json é de 19/10: peças do Pavilhao_apoio do Parque aparecem no meio da rua (x 928–944, z 332–343), longe do
# Pavilhao_corpo (905–919, 277–287). Prédio não fica em cima do asfalto: pegada com mais da metade sobre o asfalto sai da conta
# (o aplicador confere o cabo de novo contra os colisores reais no Unity).
predios.PEC[:] = [e for e in predios.PEC if e[0].intersection(RG.ASF).area < 0.5 * e[0].area]
predios._T = STRtree([p for p, *_ in predios.PEC])
# fase A aplicada: poste novo 0916
REDE_A = {"Poste_RE_0916": (930.1, 241.0, 0.16)}
REDE = dict(RE); REDE.update(LN); REDE.update({c: (d["x"], d["z"], d["y"]) for c, d in VILA.items()})
OUTROS.append(("RE/Poste_RE_0916", 930.1, 241.0))
FA = [l.rstrip("\n").split("|") for l in open(os.path.join(AQUI, "plano11_unity.txt"), encoding="utf-8") if l.strip()]
VA = [(l[1], l[2]) for l in FA if l[0] == "V"]
C043 = "ReeloCityBairros/Bairro_Centro/Poste_043"; C030 = "ReeloCityBairros/Bairro_Parque/Poste_rua_030.001"; C044 = "ReeloCityBairros/Bairro_Praca/Poste_rua_044"
out = []; plano = []
def rebuild():
    global OXY, KO
    OXY = np.array([[px, pz] for _, px, pz in OUTROS]); KO = cKDTree(OXY)
def beira(c, alcance):
    "ponto a 0,8 m da guia mais perto do poste (correndo ao longo da guia até 'alcance' m) que passa no livre()"
    d = T[c]; q = Point(d["x"], d["z"]); pg = nearest_points(q, ASF_B)[1]; dg = ASF_B.distance(q)
    ux, uz = (d["x"] - pg.x) / dg, (d["z"] - pg.y) / dg
    for k in range(0, int(alcance * 2) + 1):
        for s in ((1, -1) if k else (1,)):
            dt = s * k * 0.5
            nx, nz = pg.x + ux * 0.8 - uz * dt, pg.y + uz * 0.8 + ux * dt
            g = ASF_B.distance(Point(nx, nz))
            if g < 0.6 or g > 1.2: continue
            if livre(nx, nz, c) is None:
                y = chao(nx, nz); return (nx, nz, y if y is not None else d["y"]), (-ux, -uz), dt
    return None, None, None
def mover(c, p, rua):
    T[c]["x"], T[c]["z"], T[c]["y"] = p
    OUTROS[:] = [(cc, (p[0] if cc == c else px), (p[1] if cc == c else pz)) for cc, px, pz in OUTROS]; rebuild()
    plano.append(f"M|{c}|{p[0]:.3f}|{p[2]:.3f}|{p[1]:.3f}|{rua[0]:.4f}|{rua[1]:.4f}")
def P(c): return (T[c]["x"], T[c]["z"], T[c]["y"])
# alvos ligados = rede (RE, LN, Vila) + todo poste da fase A que tem vão + 0916
lig = set(a for a, b in VA) | set(b for a, b in VA)
def alvos(excluir):
    A = dict(REDE); A.update(REDE_A)
    for c in T:
        if c in lig and c not in excluir: A[c] = P(c)
    return A
prox = [917]
def ligar(c):
    "Dijkstra de c até qualquer alvo ligado, por pontos de calçada (postes novos)"
    o = P(c); A = alvos({c}); AN = list(A); KA = cKDTree(np.array([A[n][:2] for n in AN]))
    nos = {("o", c): o}
    for gx in np.arange(o[0] - 120, o[0] + 120.1, 1.5):
        for gz in np.arange(o[1] - 120, o[1] + 120.1, 1.5):
            if (gx - o[0]) ** 2 + (gz - o[1]) ** 2 > 120 ** 2: continue
            g = ASF_B.distance(Point(gx, gz))
            if g < 0.6 or g > 1.2 or livre(gx, gz, None): continue
            y = chao(gx, gz); nos[("g", round(gx, 2), round(gz, 2))] = (float(gx), float(gz), float(y if y is not None else o[2]))
    for n in AN:
        if math.dist(A[n][:2], o[:2]) < 160: nos[("t", n)] = A[n]
    ch = list(nos); KN = cKDTree(np.array([nos[k][:2] for k in ch]))
    ini = ("o", c); dist = {ini: 0.0}; ant = {}; fila = [(0.0, 0, ini)]; cont = 1; vis = set()
    while fila:
        d, _, u = heapq.heappop(fila)
        if u in vis: continue
        vis.add(u)
        if u[0] == "t":
            cam = [u]
            while cam[-1] != ini: cam.append(ant[cam[-1]])
            return cam[::-1], nos, d
        pu = nos[u]
        for k in KN.query_ball_point(pu[:2], 40.0):
            v = ch[k]
            if v in vis or v == ini: continue
            pv = nos[v]; L = math.dist(pu[:2], pv[:2]); nd = d + L + (15.0 if v[0] == "g" else 0.0)
            if nd >= dist.get(v, 1e18): continue
            if vao(pu, pv, "ilha") is not None: continue
            if RG.asfalto_no_vao(pu, pv) > RG.ASF_TOL: nd += 40.0
            if nd < dist.get(v, 1e18): dist[v] = nd; ant[v] = u; heapq.heappush(fila, (nd, cont, v)); cont += 1
    return None, nos, None
def registrar(c, cam, nos):
    nomes = []
    for u in cam:
        if u[0] == "o": nomes.append(c)
        elif u[0] == "t": nomes.append(u[1])
        else:
            n = f"Poste_RE_{prox[0]:04d}"; prox[0] += 1; p = nos[u]
            pg = nearest_points(Point(p[0], p[1]), ASF_B)[1]
            plano.append(f"P|{n}|{p[0]:.3f}|{p[2]:.3f}|{p[1]:.3f}|{pg.x - p[0]:.3f}|{pg.y - p[1]:.3f}")
            OUTROS.append(("RE/" + n, p[0], p[1])); rebuild(); nomes.append(n)
    for a, b in zip(nomes, nomes[1:]):
        L = math.dist(nos[cam[nomes.index(a)]][:2], nos[cam[nomes.index(b)]][:2])
        plano.append(f"V|{a}|{b}|{L:.1f}"); out.append(f"   vão {a.split('/')[-1]} — {b.split('/')[-1]}  {L:.1f} m")

# 1) Poste_043 -> beira e ligação
p, rua, dt = beira(C043, 20.0)
out.append(f"Poste_043: guia {ASF_B.distance(Point(T[C043]['x'], T[C043]['z'])):.2f} m -> beira {p and (round(p[0], 2), round(p[1], 2))} (corrido {dt} m ao longo da guia)")
if p: mover(C043, p, rua)
cam, nos, custo = ligar(C043)
if cam: registrar(C043, cam, nos)
else: out.append("   SEM LIGAÇÃO")
# 2) Poste_rua_030.001 (já na beira) -> ligação
cam, nos, custo = ligar(C030)
out.append("Poste_rua_030.001: ligação")
if cam: registrar(C030, cam, nos)
else: out.append("   SEM LIGAÇÃO")
# 3) Poste_rua_044 -> beira (≥ 5 m de todo poste) e refazer o vão 044–045
p, rua, dt = beira(C044, 12.0)
out.append(f"Poste_rua_044: beira {p and (round(p[0], 2), round(p[1], 2))} (corrido {dt} m ao longo da guia)")
if p:
    mover(C044, p, rua)
    for a, b in VA:
        if C044 in (a, b):
            o = b if a == C044 else a; m = vao(P(C044), P(o), "linha")
            out.append(f"   vão existente {a.split('/')[-1]}–{b.split('/')[-1]} com o poste na beira: {m or 'ok'}")
            if m is None: plano.append(f"R|{a}|{b}")
            else: out.append("   PROBLEMA: refazer a ligação")
open(os.path.join(AQUI, "plano11b.txt"), "w", encoding="utf-8").write("ITEM 11 fase B\n" + "\n".join(out) + "\n")
open(os.path.join(AQUI, "plano11b_unity.txt"), "w", encoding="utf-8").write("\n".join(plano) + "\n")
print("\n".join(out)); print("\n".join(plano))
