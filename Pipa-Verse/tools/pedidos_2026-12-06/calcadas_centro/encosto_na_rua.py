# Item 03 (02/12) — regra do gerador T1 (t1_vao*.cs, 20/10) que faltava: a faixa de "encosto" só fecha o vão entre a calçada e
# a PAREDE de uma casa/loja; NUNCA pode ficar sobre a pista (asfalto). Este script lê (SÓ LEITURA) a malha do encosto (render e
# colisão) e as malhas de asfalto da cena e lista cada quadrado do encosto que cai sobre o asfalto.
# Uso: python encosto_na_rua.py  -> encosto_na_rua.json / .txt
import sys, os, json, numpy as np
from shapely.geometry import Polygon
from shapely.ops import unary_union
from shapely import STRtree
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua"); import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__)); A = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
ENC = {"render": r"Environment\Shops\Shared\MalhasCortadas\Calcada_encosto_T1_t18.asset",
       "colisao": r"Cenario\ReeloCity\MalhaViaria\LN_R1\R1_MalhaViaria_Calcada_encosto_T1.asset"}
ASF = [r"Cenario\ReeloCity\MalhaViaria\LN_R1\R1_MalhaViaria_Asfalto.asset"] + \
      [r"Cenario\ReeloCity\MalhaViaria\LN_R1\R1_MalhaViaria_Asfalto_Rua_local_%d.asset" % i for i in (4, 5, 6)]   # todos na origem (pos 0, rot 0, esc 1)
def tris(cam):
    m = MU.ler(os.path.join(A, cam)); out = []
    for si, s in enumerate(m["subs"]):
        ind = m["idx"][s["firstByte"] // (2 if m["fmt"] == 0 else 4):][:s["indexCount"]] + s["baseVertex"]
        T = m["pos"][ind.reshape(-1, 3)]; out.append((si, T))
    return m, out
asf = []
for c in ASF:
    _, subs = tris(c)
    for si, T in subs:
        nz = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); up = np.abs(nz[:, 1]) > 0.9 * np.linalg.norm(nz, axis=1) + 1e-12
        for t in T[up]:
            p = Polygon(t[:, [0, 2]])
            if p.area > 1e-6: asf.append(p)
ARV = STRtree(asf)
def sobre_asfalto(t):
    p = Polygon(t[:, [0, 2]]).buffer(0)
    if p.area < 1e-6: return 0.0, 0.0
    cand = [asf[i] for i in ARV.query(p)]
    if not cand: return 0.0, p.area
    return p.intersection(unary_union(cand)).area, p.area
res = {}
for nome, cam in ENC.items():
    m, subs = tris(cam); lst = []; tot = 0
    for si, T in subs:
        for k, t in enumerate(T):
            a, ar = sobre_asfalto(t); tot += 1
            if ar > 0 and a / ar > 0.5:
                lst.append({"sub": si, "tri": k, "centro": [round(float(v), 3) for v in t.mean(0)], "area": round(ar, 4), "sobre_asfalto": round(a / ar, 3),
                            "y": round(float(t[:, 1].mean()), 3)})
    res[nome] = {"malha": cam, "triangulos": tot, "sobre_asfalto": lst}
    print(nome, cam, "triângulos", tot, "| sobre o asfalto (>50 % da área):", len(lst), "| m²", round(sum(x["area"] for x in lst), 3))
    for x in lst: print("   ", x)
json.dump(res, open(os.path.join(AQUI, "encosto_na_rua_conferir.json" if "--conferir" in sys.argv else "encosto_na_rua.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
# Conferência contra regressão (item 03): "python encosto_na_rua.py --conferir" REPROVA (saída 1) se qualquer triângulo do encosto
# (render ou colisão) voltar a ficar sobre o asfalto.
if "--conferir" in sys.argv:
    n = sum(len(v["sobre_asfalto"]) for v in res.values())
    print("CONFERÊNCIA item 03:", "APROVADO (0 triângulo de calçada de encosto sobre a pista)" if n == 0 else "REPROVADO: %d triângulos sobre a pista" % n)
    sys.exit(1 if n else 0)
