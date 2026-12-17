# 06/12 — SÓ LEITURA: "valas" = pedaços de asfalto VELHO do Centro (Bairro_Centro/Rua_*, sobras dos recortes de out/2026, y 0,004)
# que aparecem DENTRO da calçada (buraco de 15 cm com fundo de asfalto entre duas quadras). Lista o polígono à mostra de cada um
# (sobra − calçada − pista da MalhaViaria) e a altura do tampo das calçadas em volta.
import sys, os, json, pickle, numpy as np
from shapely.geometry import Polygon, mapping
from shapely.ops import unary_union
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
pref = sys.argv[1] if len(sys.argv) > 1 else "depois_previa"
D = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb")); CAL = D["CAL"]
def topo(cam, pos):
    m = MU.ler(cam); P = m["pos"] + np.array(pos); ps = []
    for s in m["subs"]:
        ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
        for t in P[ind.reshape(-1, 3)]:
            nz = np.cross(t[1] - t[0], t[2] - t[0])
            if abs(nz[1]) > 0.9 * np.linalg.norm(nz) and Polygon(t[:, [0, 2]]).area > 1e-6: ps.append(Polygon(t[:, [0, 2]]))
    return unary_union(ps)
objs = json.load(open(os.path.join(AQUI, "cena_na_caixa.json"), encoding="utf-8"))
mv = [o for o in objs if o["caminho"].endswith("/MalhaViaria/Asfalto")][0]
PISTA = topo(os.path.join(A, mv["malha"]), mv["pos"])
out = []
for o in objs:
    if "/Bairro_Centro/Rua_" not in o["caminho"]: continue
    try: u = topo(os.path.join(A, o["malha"]), o["pos"])
    except Exception: continue
    if u.is_empty: continue
    vis = u.difference(CAL).difference(PISTA)
    gs = [g for g in (vis.geoms if hasattr(vis, "geoms") else [vis]) if g.area > 0.05]
    for g in gs:
        # vizinhança: quanto da borda encosta em calçada, quanto em pista
        b = g.exterior; L = b.length
        enc_cal = b.intersection(CAL.buffer(0.02)).length; enc_pista = b.intersection(PISTA.buffer(0.02)).length
        out.append({"objeto": o["caminho"], "malha": o["malha"], "m2": round(g.area, 2), "caixa": [round(v, 2) for v in g.bounds],
                    "borda_m": round(L, 2), "borda_na_calcada_m": round(enc_cal, 2), "borda_na_pista_m": round(enc_pista, 2), "poligono": mapping(g)})
        print(o["caminho"].split("/")[-1], out[-1]["m2"], "m²", out[-1]["caixa"], "| borda %.1f m: calçada %.1f, pista %.1f" % (L, enc_cal, enc_pista))
pickle.dump(PISTA, open(os.path.join(AQUI, "_pista.pkl"), "wb"))
json.dump(out, open(os.path.join(AQUI, f"valas_{pref}.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False, default=list)
