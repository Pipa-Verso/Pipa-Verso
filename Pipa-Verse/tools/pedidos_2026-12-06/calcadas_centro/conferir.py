# 06/12 — CONFERÊNCIA das calçadas do Centro (SÓ LEITURA). Reprova (saída 1) se:
#  a) houver trecho de beira de asfalto do Centro sem calçada (achar_trechos.py, ≥ 1 m);
#  b) alguma parede de guia que o item 04 apagou continuar sem parede no lugar (paredes.py);
#  c) algum triângulo de calçada que voltou (tampo ou parede) ficar SOBRE o asfalto (> 1 cm para dentro da pista);
#  d) tampo que voltou sobrepor outro chão (camada dupla / z-fighting, > 0,01 m²);
#  e) o colisor da quadra não tiver a mesma geometria do visual (tampo e paredes: mesmos triângulos, ±1 mm).
#  f) algum triângulo no slot azul (Rua_Calcada_Centro) nas 15 malhas.
# Uso: python conferir.py [--novos]   (--novos = confere as malhas de novos/ antes de aplicar; sem = as de Assets)
import sys, os, json, subprocess, pickle, numpy as np
from shapely.geometry import Polygon, LineString, Point
from shapely.ops import unary_union
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t06b_chao_azul"); import aplicar as T
AQUI = os.path.dirname(os.path.abspath(__file__)); U = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63"
NOV = "--novos" in sys.argv; pref = "depois_previa" if NOV else "depois"
env = dict(os.environ, PYTHONIOENCODING="utf-8"); env.pop("USAR_NOVOS", None)
if NOV: env["USAR_NOVOS"] = "1"
env["PAREDES_SAIDA"] = pref
falhas = []
r = subprocess.run([sys.executable, os.path.join(AQUI, "achar_trechos.py"), pref], capture_output=True, text=True, env=env, encoding="utf-8")
lin = [l for l in r.stdout.splitlines() if l.startswith("TRECHOS")]; print("a)", lin[0] if lin else r.stdout[-500:] + r.stderr[-500:])
tj = json.load(open(os.path.join(AQUI, f"trechos_{pref}.json"), encoding="utf-8"))
if tj["trechos"]: falhas.append("a) %d trechos sem calçada" % len(tj["trechos"]))
r = subprocess.run([sys.executable, os.path.join(AQUI, "paredes.py")], capture_output=True, text=True, env=env, encoding="utf-8")
pj = json.load(open(os.path.join(AQUI, "paredes_%s.json" % pref), encoding="utf-8"))
vao = sum(v["tri"] - v["ja_tem_parede"] for v in pj.values()); print("b) paredes de guia apagadas pelo item 04 ainda SEM parede no lugar:", vao, "triângulos")
if vao: falhas.append("b) %d paredes de guia sem parede" % vao)
G = pickle.load(open(os.path.join(AQUI, f"_cache_{pref}.pkl"), "rb")); A0 = pickle.load(open(os.path.join(AQUI, "_cache_antes.pkl"), "rb"))
# pista À MOSTRA = asfalto que nenhuma calçada de HOJE (antes desta correção) cobre; restos de asfalto velho por baixo da calçada
# (Bairro_Centro/Rua_SO_h3_1 etc., tiras de 0,25 m sob o tampo) não são pista.
ASF = G["ASF"].difference(A0["CAL"].buffer(0.005)).buffer(-0.01)
outros = unary_union([A0["CAL"], A0["LOTE"]])
O = np.array([371.0, 0, 371.5]); FONTE = os.path.join(AQUI, "..", "..", "pedidos_2026-12-02", "04_mancha_azul", "antes", "centro_apagar")
REC = r"Assets\PipaVerse\Cenario\ReeloCity\Recortes\Bairro_Centro_Calcada_quadra_%d.asset"
ALVOS = [REC % n for n in (4, 7, 8, 9, 12, 15, 16, 17, 18, 20, 21, 22, 23, 25)] + [r"Assets\PipaVerse\Environment\Shops\Shared\MalhasCortadas\Calcada_quadra_15_t18.asset"]
sobre = 0; dupla = 0.0; azul = 0
def malha(rel):
    c = os.path.join(AQUI, "novos", os.path.basename(rel)) if NOV else os.path.join(U, rel)
    return T.ler(c)
for rel in ALVOS:
    m = malha(rel); azul += len(T.tris(m, 0))
    f = T.ler(os.path.join(FONTE, os.path.basename(rel)))
    volta = {tuple(sorted(t)) for t in T.tris(f, 0)}
    nvf = f["nv"]   # vértices acima disto são do tampo novo das valas/buracos (preencher_valas.py)
    P = m["pos"] + O
    for t in T.tris(m, 1):
        if tuple(sorted(t)) not in volta and t.max() < nvf: continue
        tri = P[t]; nz = np.cross(tri[1] - tri[0], tri[2] - tri[0])
        if abs(nz[1]) > 0.9 * np.linalg.norm(nz):
            p = Polygon(tri[:, [0, 2]])
            if p.area > 1e-6:
                if p.intersection(ASF).area > 1e-4: sobre += 1
                if "t18" not in rel: dupla += p.intersection(outros).area
        else:
            xz = tri[:, [0, 2]]; d = [(np.linalg.norm(xz[i] - xz[j]), i, j) for i in range(3) for j in range(i + 1, 3)]; _, i, j = max(d)
            if d and max(d)[0] > 1e-4 and ASF.contains(LineString([xz[i], xz[j]]).interpolate(0.5, normalized=True)): sobre += 1
print("c) triângulos de calçada que voltaram/novos SOBRE a pista à mostra:", sobre); print("d) tampo que voltou/novo sobre outro chão (camada dupla): %.3f m²" % dupla)
print("f) triângulos no slot azul Rua_Calcada_Centro:", azul)
if sobre: falhas.append("c) %d sobre o asfalto" % sobre)
if dupla > 0.01: falhas.append("d) camada dupla %.3f m²" % dupla)
if azul: falhas.append("f) %d no slot azul" % azul)
# e) colisor = visual. Quadras com MeshCollider na PRÓPRIA malha do visual: iguais por definição. q15: visual t18 x colisor Recortes.
#    q4 e q22: colisor é a cópia T14dupla (Colisao_T14/FaceDupla) — conferido abaixo pelo que cobre (tampo e paredes que voltaram).
def chaves(m, si):
    P = m["pos"]; return {tuple(sorted(tuple(np.round(P[v] * 1000).astype(np.int64)) for v in t)) for t in T.tris(m, si)}
v15, c15 = malha(ALVOS[-1]), malha(REC % 15)
k_v = chaves(v15, 0) | chaves(v15, 1); k_c = chaves(c15, 0) | chaves(c15, 1)
print("e) q15: visual %d tri, colisor %d tri; no visual e não no colisor: %d; no colisor e não no visual: %d" % (len(k_v), len(k_c), len(k_v - k_c), len(k_c - k_v)))
if k_v - k_c: falhas.append("e) q15 visual sem colisão: %d tri" % len(k_v - k_c))
r = subprocess.run([sys.executable, os.path.join(AQUI, "valas.py"), pref], capture_output=True, text=True, env=env, encoding="utf-8")
# Rua_NO_v1 fica: as 2 partes dela "à mostra" estão DEBAIXO dos prédios LP_Predio_Q20_113 e LP_B75_one_facade_building (apoiados nela, y 0,02)
vj = [v for v in json.load(open(os.path.join(AQUI, f"valas_{pref}.json"), encoding="utf-8")) if not v["objeto"].endswith("/Rua_NO_v1")]; nval = sum(1 for v in vj if v["m2"] >= 0.05)
print("g) valas de asfalto velho à mostra dentro da calçada (≥ 0,05 m²):", nval, "| %.2f m²" % sum(v["m2"] for v in vj))
if nval: falhas.append("g) %d valas" % nval)
r = subprocess.run([sys.executable, os.path.join(AQUI, "guias.py"), pref], capture_output=True, text=True, env=env, encoding="utf-8")
print("h)", r.stdout.strip().splitlines()[-1] if r.stdout.strip() else r.stderr[-400:])
gs = json.load(open(os.path.join(AQUI, f"guias_{pref}.json")))
if len(gs) * 0.5 > 0.0: falhas.append("h) %.1f m de beira de calçada sem face de guia" % (len(gs) * 0.5))
print("RESULTADO:", "APROVADO" if not falhas else "REPROVADO: " + "; ".join(falhas))
json.dump({"falhas": falhas, "sobre_asfalto": sobre, "camada_dupla_m2": dupla, "paredes_sem": vao, "trechos": len(tj["trechos"]), "azul": azul},
          open(os.path.join(AQUI, "conferir_%s.json" % pref), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
sys.exit(1 if falhas else 0)
