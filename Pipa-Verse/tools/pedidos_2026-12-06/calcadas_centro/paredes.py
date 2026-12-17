# 06/12 — SÓ LEITURA: as faces de PAREDE (guia/meio-fio, y -0,08..0,15) que o item 04 apagou nas quadras do Centro — cada uma já
# tem outra parede no mesmo lugar hoje (cópia) ou ficou um VÃO à mostra (beira da calçada aberta, vê-se por baixo)?
# Parede = triângulo com |ny| < 0,3; vira o SEGMENTO horizontal da sua projeção (aresta mais longa em XZ) + faixa de altura.
# Coberta = outras paredes de HOJE (qualquer malha de chão da caixa, fora a própria submalha apagada) a ≤ 3 cm cobrem ≥ 90 % do
# comprimento, com altura que se sobrepõe. Uso: [USAR_NOVOS=1] [PAREDES_SAIDA=x] python paredes.py
import sys, os, re, json, numpy as np
from shapely.geometry import LineString
from shapely.ops import unary_union
from shapely import STRtree
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t06b_chao_azul"); import aplicar as T
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
F = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-12-02\04_mancha_azul\antes\centro_apagar"
USAR_NOVOS = bool(os.environ.get("USAR_NOVOS"))
objs = json.load(open(os.path.join(AQUI, "cena_na_caixa.json"), encoding="utf-8"))
def qrot(q, v):
    x, y, z, w = q; u = np.array([x, y, z]); return 2*(v @ u)[:, None]*u + (w*w - u @ u)*v + 2*w*np.cross(u, v)
def seg(tri):
    xz = tri[:, [0, 2]]; d = [(np.linalg.norm(xz[i] - xz[j]), i, j) for i in range(3) for j in range(i + 1, 3)]; L, i, j = max(d)
    return (LineString([xz[i], xz[j]]) if L > 1e-3 else None), float(tri[:, 1].min()), float(tri[:, 1].max())
segs = []; ys = []
for o in objs:
    n = o["caminho"]
    if not re.search(r"Calcada|Asfalto|Preenchimento|Rua_|Lotes|Canteiro|Ilhas|Chao", n.split("/")[-1]): continue
    cam = os.path.join(A, o["malha"])
    if USAR_NOVOS and os.path.exists(os.path.join(AQUI, "novos", os.path.basename(cam))): cam = os.path.join(AQUI, "novos", os.path.basename(cam))
    try: m = MU.ler(cam)
    except Exception: continue
    if m["nv"] == 0: continue
    P = qrot(o["rot"], m["pos"] * np.array(o["esc"])) + np.array(o["pos"])
    if P[:, 0].max() < 195 or P[:, 0].min() > 550: continue
    for s in m["subs"]:
        ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
        if not len(ind): continue
        Tt = P[ind.reshape(-1, 3)]; mn = Tt.min(1); mx = Tt.max(1)
        k = (mx[:, 0] > 195) & (mn[:, 0] < 550) & (mx[:, 2] > 195) & (mn[:, 2] < 550) & (mn[:, 1] < 0.6)
        nz = np.cross(Tt[:, 1] - Tt[:, 0], Tt[:, 2] - Tt[:, 0]); ln = np.linalg.norm(nz, axis=1) + 1e-12
        k &= np.abs(nz[:, 1]) < 0.3 * ln
        for t in Tt[k]:
            sg, y0, y1 = seg(t)
            if sg is not None: segs.append(sg); ys.append((y0, y1))
ARV = STRtree(segs)
O = np.array([371.0, 0, 371.5]); res = {}
if __name__ == "__main__" and not os.environ.get("SO_SEGMENTOS"):
    print("faces de parede de hoje: %d segmentos" % len(segs))
    import pickle; from shapely.geometry import Point
    cj = os.path.join(AQUI, "_cache_%s.pkl" % os.environ.get("PAREDES_SAIDA", "antes")); CALU = pickle.load(open(cj, "rb"))["CAL"] if os.path.exists(cj) else None
    for n in (4, 7, 8, 9, 12, 16, 17, 18, 20, 21, 22, 23, 25):
        m = T.ler(os.path.join(F, f"Bairro_Centro_Calcada_quadra_{n}.asset")); Tt = T.tris(m, 0); P = m["pos"] + O
        cob = 0; Lab = 0.0; ab = []
        for t in Tt:
            sg, y0, y1 = seg(P[t])
            if sg is None: cob += 1; continue
            viz = [segs[i] for i in ARV.query(sg.buffer(0.03)) if ys[i][0] < y1 - 0.02 and ys[i][1] > y0 + 0.02 and segs[i].distance(sg) < 0.03]
            cobre = sg.intersection(unary_union([v.buffer(0.03) for v in viz])).length if viz else 0.0
            # emenda interna: calçada dos DOIS lados da parede (tampo contínuo por cima, parede enterrada) — não é beira aberta
            if CALU is not None:
                mp = sg.interpolate(0.5, normalized=True); (ax_, az_), (bx_, bz_) = sg.coords[0], sg.coords[-1]; L_ = max(sg.length, 1e-9)
                nx_, nz_ = (bz_ - az_) / L_, -(bx_ - ax_) / L_
                if CALU.contains(Point(mp.x + nx_ * .05, mp.y + nz_ * .05)) and CALU.contains(Point(mp.x - nx_ * .05, mp.y - nz_ * .05)): cobre = sg.length
            if cobre >= 0.9 * sg.length: cob += 1
            else: Lab += sg.length - cobre; ab.append([round(sg.centroid.x, 1), round(sg.centroid.y, 1)])
        res[n] = {"tri": len(Tt), "ja_tem_parede": cob, "vao_m": round(Lab, 2), "vao_pontos": ab[:6]}
        print(f"q{n}: {len(Tt)} tri de parede apagados | {cob} com outra parede no lugar ou calçada dos dois lados | VÃO {len(Tt)-cob} tri, {Lab:.1f} m de guia {ab[:3]}")
    json.dump(res, open(os.path.join(AQUI, "paredes_%s.json" % os.environ.get("PAREDES_SAIDA", "antes")), "w", encoding="utf-8"), indent=1)
