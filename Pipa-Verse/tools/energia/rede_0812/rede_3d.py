# [08/12/2026] Rede elétrica nova (planta aprovada 08/12) em 3D sobre os BLOCOS CRUS da cidade de hoje.
# Entrada: planta_rede_eletrica_nova_0812.json (postes x/z Unity), cena_objs.json (caixas de cada malha da
# ReeloCity.unity lidas do disco por tools/energia/cidade/ler_cena2.py) e cidade/terreno.npz (chão).
# Saída: rede_3d.obj (objetos Blocos, Chao, Postes, Fios — Blender: Forward -Z, Up Y) e conferencia_fios.json
# (cada fio que entra numa construção, onde e quanto). Nada no Unity, nada no Blender por script.
import json, re, math, os, sys
import numpy as np
from scipy.spatial import cKDTree

AQUI = os.path.dirname(os.path.abspath(__file__))
OBJS = sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "..", "cidade", "cena_objs.json")
H = 8.5            # altura do fio no poste (m acima do chão)
TOPO = 9.0         # altura do poste
FLECHA = 0.015     # barriga = 1,5 % do vão
PASSO = 0.2        # amostra do fio (m)
PERTO = 1.0        # folga mínima desejada fio x construção (m)

P = json.load(open(os.path.join(AQUI, "planta_rede_eletrica_nova_0812.json"), encoding="utf-8"))
postes = {p["id"]: p for p in P["postes"]}

# chão: terreno da cidade (X=x, Y=z, Z=y Unity), altura por média dos 3 vértices mais próximos
T = np.load(os.path.join(AQUI, "..", "cidade", "terreno.npz"))
TV = T["v"]; kd = cKDTree(TV[:, :2])
def chao(x, z):
    d, j = kd.query([x, z], k=3)
    w = 1 / np.maximum(d, 1e-3); return float((TV[j, 2] * w).sum() / w.sum()), float(d[0])

VEG = re.compile(r"arvore|palmeira|arbusto|planta|elodea|seixo|pedra_fundo|grama|folha|bush|tree|canteiro|floreira|"
                 r"fitadagua|banco|lixeira|cerca|poste|fio|rua|asfalto|calcada|piso|chao|meiofio|faixa|agua|lago|marcas", re.I)
CAT = re.compile(r"^(Fundo_lago|MalhaViaria|Arvores|RedeEletrica)", re.I)
blocos = []
for o in json.load(open(OBJS, encoding="utf-8")):
    if VEG.search(o["n"]) or CAT.match(o["c"]) or o["y1"] - o["y0"] < 2: continue
    blocos.append(o)

# índice espacial 10 m
CEL = 10.0
grade = {}
for i, o in enumerate(blocos):
    xs = [q[0] for q in o["pe"]]; zs = [q[1] for q in o["pe"]]
    for gx in range(int(math.floor(min(xs) / CEL)), int(math.floor(max(xs) / CEL)) + 1):
        for gz in range(int(math.floor(min(zs) / CEL)), int(math.floor(max(zs) / CEL)) + 1):
            grade.setdefault((gx, gz), []).append(i)

def dist_quad(o, x, z):
    """distância horizontal do ponto à pegada (0 = dentro)."""
    pe = o["pe"]; dentro = True; s0 = None; dmin = 1e9
    for k in range(4):
        x1, z1 = pe[k]; x2, z2 = pe[(k + 1) % 4]
        cr = (x2 - x1) * (z - z1) - (z2 - z1) * (x - x1)
        if abs(cr) > 1e-9:
            s = cr > 0
            if s0 is None: s0 = s
            elif s != s0: dentro = False
        ex, ez = x2 - x1, z2 - z1; L2 = ex * ex + ez * ez
        t = 0 if L2 < 1e-12 else max(0, min(1, ((x - x1) * ex + (z - z1) * ez) / L2))
        dmin = min(dmin, math.hypot(x - x1 - t * ex, z - z1 - t * ez))
    return 0.0 if dentro else dmin

base = {i: chao(p["x"], p["z"])[0] for i, p in postes.items()}
res, pontos_fio = [], []
for nf, (a, b, *_ ) in enumerate(P["fios"]):
    pa, pb = postes[a], postes[b]
    L = math.hypot(pb["x"] - pa["x"], pb["z"] - pa["z"])
    ha, hb = base[a] + H, base[b] + H
    n = max(2, int(L / PASSO))
    pts = []
    for k in range(n + 1):
        t = k / n
        pts.append((pa["x"] + (pb["x"] - pa["x"]) * t, pa["z"] + (pb["z"] - pa["z"]) * t,
                    ha + (hb - ha) * t - 4 * FLECHA * L * t * (1 - t)))
    pontos_fio.append(pts[::max(1, n // 16)] + [pts[-1]])
    dentro, perto = {}, {}
    for (x, z, y) in pts:
        for i in grade.get((int(math.floor(x / CEL)), int(math.floor(z / CEL))), ()):
            o = blocos[i]
            dh = dist_quad(o, x, z)
            dv = 0 if o["y0"] <= y <= o["y1"] else min(abs(y - o["y0"]), abs(y - o["y1"]))
            if dh == 0 and dv == 0:
                r = dentro.setdefault(i, [1e9, -1e9, 0]); r[0] = min(r[0], math.hypot(x - pa["x"], z - pa["z"])); r[1] = max(r[1], math.hypot(x - pa["x"], z - pa["z"])); r[2] += 1
            elif math.hypot(dh, dv) < PERTO:
                perto[i] = min(perto.get(i, 9), math.hypot(dh, dv))
    if dentro or perto:
        res.append({"fio": nf, "postes": [a, b], "vao_m": round(L, 1),
                    "dentro": [{"obj": blocos[i]["n"], "grupo": blocos[i]["c"], "de_m": round(r[0], 1), "ate_m": round(r[1], 1),
                                "trecho_m": round(r[1] - r[0] + PASSO, 1), "topo_obj": blocos[i]["y1"]} for i, r in dentro.items()],
                    "perto": [{"obj": blocos[i]["n"], "grupo": blocos[i]["c"], "folga_m": round(d, 2)} for i, d in perto.items() if i not in dentro]})

com = [r for r in res if r["dentro"]]
json.dump({"fios_conferidos": len(P["fios"]), "blocos": len(blocos), "fios_dentro": len(com),
           "fios_so_perto": len([r for r in res if not r["dentro"]]), "lista": res},
          open(os.path.join(AQUI, "conferencia_fios.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

# OBJ (Blender: Forward -Z, Up Y): v = (x, y, -z) com x/z Unity no plano e y = altura
with open(os.path.join(AQUI, "rede_3d.obj"), "w") as f:
    vi = 1
    def v(x, z, y): f.write(f"v {x:.2f} {y:.2f} {-z:.2f}\n")
    f.write("o Blocos\n")
    for o in blocos:
        for y in (o["y0"], o["y1"]):
            for (x, z) in o["pe"]: v(x, z, y)
        q = [vi + k for k in range(8)]
        for fc in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            f.write("f " + " ".join(str(q[k]) for k in fc) + "\n")
        vi += 8
    f.write("o Chao\n")
    for (x, z, y) in TV: v(float(x), float(z), float(y))
    for t in T["t"]: f.write(f"f {t[0]+vi} {t[1]+vi} {t[2]+vi}\n")
    vi += len(TV)
    f.write("o Postes\n")
    for i, p in postes.items():
        v(p["x"], p["z"], base[i]); v(p["x"], p["z"], base[i] + TOPO); f.write(f"l {vi} {vi+1}\n"); vi += 2
    f.write("o Fios\n")
    for pts in pontos_fio:
        for (x, z, y) in pts: v(x, z, y)
        f.write("l " + " ".join(str(vi + k) for k in range(len(pts))) + "\n"); vi += len(pts)
    f.write("o Fios_Dentro\n")
    for r in com:
        for (x, z, y) in pontos_fio[r["fio"]]: v(x, z, y + 0.05)
        f.write("l " + " ".join(str(vi + k) for k in range(len(pontos_fio[r["fio"]]))) + "\n"); vi += len(pontos_fio[r["fio"]])
print(len(P["fios"]), "fios conferidos contra", len(blocos), "blocos;", len(com), "entram em construção;",
      len(res) - len(com), "só passam a menos de", PERTO, "m")
