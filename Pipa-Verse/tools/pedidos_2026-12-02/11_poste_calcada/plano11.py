# -*- coding: utf-8 -*-
# ITEM 11 (lote 02/12/2026) — "os poste tem um no meio da calçada, e tbm tao sem os fios" (foto: Praça, rua z≈132 ao norte da quadra
# de basquete). Plano feito SÓ pelo disco (cena fonte lida por ler_cena.py -> cena11.pkl), com as regras aprovadas:
#   * poste do modelo PosteGLB / LIB_Poste_rua / Postes (cruzeta + luminária — o MESMO modelo do poste de energia da Vila) fora da Vila
#     = poste de energia sem fio (lei fios-sempre-aéreos) -> ligar com fio aéreo;
#   * "no meio da calçada" (> 1,5 m da guia, na calçada) -> vai para a beira, a 0,8 m da guia como os outros da fileira, virado para a
#     rua como os outros (braço sobre a rua);
#   * vão: regra do T12 (t12_regra.motivo_vao: nunca por dentro da rua, nunca em diagonal, atravessa só em ângulo reto ≥ 60°, mesmo nível
#     ou rampa ≤ 12 %, cabo de telecom ≥ 4,5 m) + não passa em prédio (predios.predio_no_vao) + não passa a < 0,6 m de outro poste
#     + 3 m ≤ L ≤ 40 m (mesma regra do I08c / item 02 do lote 01/12);
#   * ligação: postes seguidos da MESMA calçada entre si (passo "linha", sem pisar no asfalto); cada pedaço que sobra liga UMA vez na
#     rede que já tem fio (RE, Vila, becos LN) ou num pedaço já ligado (passo "ilha": pode atravessar a própria rua em ângulo reto).
# Saída: plano11.json, plano11.txt, plano11_unity.txt (M|caminho|x|y|z|ruaX|ruaZ  = mover;  V|caminhoA|caminhoB  = vão novo).
import os, sys, json, math, re, pickle, collections
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = "D:/Pipa Verse/Pipa-Verse"
if os.path.exists(RAIZ + "/tools/.PARAR_MEMORIA"): print("aviso: .PARAR_MEMORIA existe (plano só lê disco, ~1 GB; Unity não é tocado)")
sys.path.insert(0, RAIZ + "/tools/pedidos_2026-11-26/t02_t12_fios"); sys.path.insert(0, RAIZ + "/tools/pedidos_2026-11-29/i08_postes_fio")
import t12_regra as RG
from shapely.strtree import STRtree
from t12_regra import motivo_vao
import predios
from predios import predio_no_vao
# pegadas de cena_objs.json que são caixa (AABB) e não o prédio: o Painel_Titulo do Hall da Fama (440 m × 0,75 m, o painel real tem
# ~25 m em (770, 123)) e a arquibancada curva da Arena (caixa de 88 × 135 m cobre a calçada de fora). O cabo é conferido de novo no
# Unity contra os colisores reais (modo medir do aplicador). Também: tiras finas > 40 m (molduras do Hall_Exposicao, 58 × 1 m) e
# caixas > 20.000 m² (Plataforma_arena 232 × 193 m, 3,1 m de altura).
def _caixa_falsa(p, n):
    x0, y0, x1, y1 = p.bounds; a, b = sorted((x1 - x0, y1 - y0))
    return (b > 40 and a < 3) or a * b > 20000 or n == "Painel_Titulo" or (n.startswith("Arquibancada_") and b > 40)
predios.PEC[:] = [e for e in predios.PEC if not _caixa_falsa(e[0], e[2])]
predios._T = STRtree([p for p, *_ in predios.PEC]); PEC = predios.PEC
from shapely.geometry import Point, LineString, Polygon
from shapely.ops import unary_union, nearest_points
from shapely.prepared import prep
from scipy.spatial import cKDTree
sys.path.insert(0, AQUI)
from base02 import trs, gos, mf, caminho, mundo, ativo, nome_go

GLB = {("2702575930023719309", "f9999be902f918647ab750d6b34b6735"): "PosteGLB_Simples",
       ("-548909638721789923", "e51ad9e2494729a47b9e42800fddd042"): "LIB_Poste_rua",
       ("7517503736483692849", "e51ad9e2494729a47b9e42800fddd042"): "LIB_Poste_rua_caixa",
       ("5028140632662114657", "959865a1b5a95154ab743cf25cc627d5"): "LIB_Poste_rua.001",
       ("8863013919493256902", "959865a1b5a95154ab743cf25cc627d5"): "LIB_Poste_rua_caixa.001",
       ("4300000", "f6cbef808cfc0164183b482dc115edcf"): "Postes",
       ("3823874346589014167", "f6cbef808cfc0164183b482dc115edcf"): "PosteGLB_ComCaixa.002",
       ("6714361751436342991", "84136e35348d91d42877744f599a3095"): "PosteGLB_ComCaixa"}
filhos = collections.defaultdict(list)
for ti, (g, fa, *_) in trs.items(): filhos[fa].append(ti)
def malha_glb(ti):
    for t in [ti] + filhos[ti]:
        g = trs[t][0]
        if g in mf and mf[g] in GLB: return GLB[mf[g]]
    return None
def yaw(W):
    "ângulo (graus) do eixo +X local do poste em planta (x, z)"
    return math.degrees(math.atan2(W[2, 0], W[0, 0]))

# ---------------- postes
# item 13 do mesmo lote apaga estes 33 (calçada interna da Arena, colados na fileira RE) — não entram no plano
ITEM13 = {f"ReeloCityBairros/Bairro_Arena/Mobiliario/Poste_{k}" for k in
          [39, 41] + list(range(44, 52)) + list(range(53, 60)) + [61] + list(range(63, 69)) + [70, 71, 72] + list(range(74, 80))}
T = {}          # alvo: caminho -> dict
VILA = {}       # Vila (já têm fio)
OUTROS = []     # todos os postes da cena (para "passa num poste" e espaço livre)
for ti in trs:
    n = nome_go(ti)
    if not re.match(r"^(Poste|PosteEnergia|OF_poste|Praca_redonda_poste)", n) or n.endswith("_colisor"): continue
    if not ativo(ti): continue
    c = caminho(ti)
    if "Barbearia" in c or "Interiores" in c: continue
    if c in ITEM13: continue                     # o item 13 apaga (COMBINADO.md)
    W = mundo(ti); x, z, y = W[0, 3], W[2, 3], W[1, 3]
    if abs(x) + abs(z) < 1e-3: continue
    OUTROS.append((c, x, z))
    mg = malha_glb(ti) if re.match(r"^Poste", n) and not n.endswith("_Liso") else None
    if mg is None: continue
    d = dict(nome=n, caminho=c, x=x, z=z, y=y, ry=yaw(W), malha=mg)
    if "Bairro_Vila/" in c: VILA[c] = d
    else: T[c] = d
RE = {}
for p in json.load(open(RAIZ + "/tools/pedidos_2026-12-01/02_postes_duplicados/postes.json", encoding="utf-8")):
    if p["classe"] == "RE" and p["nome"] not in ("Poste_RE_0815", "Poste_RE_0428", "Poste_RE_0493", "Poste_RE_0419", "Poste_RE_0423"):
        RE[p["nome"]] = (p["x"], p["z"], p["y"])
LN = {}
for ti in trs:
    n = nome_go(ti); c = caminho(ti)
    if re.match(r"^Poste_RE_09\d\d$", n) and ativo(ti): W = mundo(ti); RE[n] = (W[0, 3], W[2, 3], W[1, 3])
    if re.match(r"^PosteEnergia_LN_\d{3}$", n) and ativo(ti): W = mundo(ti); LN[n] = (W[0, 3], W[2, 3], W[1, 3])
for n, (x, z, y) in RE.items(): OUTROS.append(("RE/" + n, x, z))
print(f"alvo (modelo PosteGLB fora da Vila): {len(T)} | Vila {len(VILA)} | RE {len(RE)} | LN {len(LN)}", flush=True)

# ---------------- chão (calçada/canteiro) e obstáculos — mesma base do I08c
J = RG.J
SUP = []
for k in J:
    if isinstance(J[k], dict) and "v" in J[k] and (k.startswith("Calcada") or k.startswith("Canteiros")):
        v, t = J[k]["v"], J[k]["t"]
        for a, b, c_ in t:
            p = Polygon([v[a][:2], v[b][:2], v[c_][:2]])
            if p.area > 1e-3: SUP.append((p, (v[a], v[b], v[c_])))
_TS = STRtree([p for p, _ in SUP])
def chao(x, y):
    q = Point(x, y); best = None
    for i in _TS.query(q):
        p, (A, B, C) = SUP[int(i)]
        if not p.covers(q): continue
        d = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(d) < 1e-9: continue
        w1 = ((B[1] - C[1]) * (x - C[0]) + (C[0] - B[0]) * (y - C[1])) / d; w2 = ((C[1] - A[1]) * (x - C[0]) + (A[0] - C[0]) * (y - C[1])) / d
        z = w1 * A[2] + w2 * B[2] + (1 - w1 - w2) * C[2]; best = z if best is None else max(best, z)
    return best
ASF_B = RG.ASF.boundary
ASF5 = prep(RG.ASF.buffer(0.5))
PRED8 = prep(unary_union([p for p, *_ in PEC]).buffer(0.8))
obs = []
O = json.load(open(RAIZ + "/tools/energia/cidade/cena_objs.json", encoding="utf-8"))
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago")): continue
    if o["y1"] - o["y0"] < 0.4 or re.search(r"chao|terreno|grama|calcada|asfalto|piso|meio_fio|guia|faixa|sinaliz|lago|poste", o["n"] + o["c"], re.I): continue
    p = Polygon(o["pe"]).buffer(0)
    if 0 < p.area < 30: obs.append(p)
for x, y in J["_arvores"]: obs.append(Point(x, y).buffer(0.4))
for sn in J["_sinais"]: obs.append(Point(*sn["pos"]).buffer(0.15))
for x, y in J["_semaforos"]: obs.append(Point(x, y).buffer(0.2))
OBS = prep(unary_union(obs).buffer(0.8)); del obs
def livre(x, y, ignora):
    "None = o poste pode ficar em (x, y); senão o motivo"
    if ASF5.contains(Point(x, y)): return "asfalto/guia"
    if chao(x, y) is None: return "fora de calçada"
    if PRED8.contains(Point(x, y)): return "prédio"
    if OBS.contains(Point(x, y)): return "árvore/objeto"
    for c, px, pz in OUTROS:
        if c != ignora and math.hypot(px - x, pz - y) < 5.0: return f"a < 5 m do poste {c.split('/')[-1]}"
    return None

# ---------------- 1) meio da calçada -> beira (0,8 m da guia), virado para a rua
MOV, NAO_MOV = [], []
for c, d in sorted(T.items()):
    q = Point(d["x"], d["z"]); dg = ASF_B.distance(q)
    d["d_guia"] = dg
    if dg <= 1.5 or dg > 6.0: continue                                        # beira, ou longe de rua (praça/canteiro): fica
    pa, pg = nearest_points(q, ASF_B); gx, gz = pg.x, pg.y
    ux, uz = (d["x"] - gx) / dg, (d["z"] - gz) / dg                          # da guia para dentro da calçada
    if chao(d["x"], d["z"]) is None and chao(gx + ux * 0.8, gz + uz * 0.8) is None: continue   # não está numa calçada de rua
    # beira = 0,8 m da guia; se o ponto bate em árvore/objeto/poste, corre ao longo da guia até 3 m para cada lado
    m0 = None
    for dt in (0.0, 1.0, -1.0, 2.0, -2.0, 3.0, -3.0):
        nx, nz = gx + ux * 0.8 - uz * dt, gz + uz * 0.8 + ux * dt
        if ASF_B.distance(Point(nx, nz)) < 0.6 or ASF_B.distance(Point(nx, nz)) > 1.2: continue
        m = livre(nx, nz, c)
        if m is None: break
        m0 = m0 or m
    if m:
        NAO_MOV.append((c, round(dg, 2), m0)); continue
    yc = chao(nx, nz)
    if yc is None: yc = d["y"]
    # direção da rua (do poste para a guia): o aplicador vira o BRAÇO da luminária (lado da malha) para ela, como os da beira
    MOV.append(dict(caminho=c, de=(round(d["x"], 3), round(d["z"], 3)), para=(round(nx, 3), round(nz, 3)), y=round(yc, 3), d_guia=round(dg, 2),
                    rua=(round(-ux, 4), round(-uz, 4)), ry_antes=round(d["ry"], 1)))
    d["x"], d["z"], d["y"] = nx, nz, yc
    OUTROS[:] = [(cc, (nx if cc == c else px), (nz if cc == c else pz)) for cc, px, pz in OUTROS]
print(f"meio da calçada -> beira: {len(MOV)}; não dá para mover: {len(NAO_MOV)}", flush=True)

# ---------------- 2) vãos
OXY = np.array([[px, pz] for _, px, pz in OUTROS]); KO = cKDTree(OXY)
def passa_em_poste(a, b):
    s = LineString([a[:2], b[:2]]); L = math.dist(a[:2], b[:2])
    for k in KO.query_ball_point([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], L / 2 + 1):
        q = OXY[k]
        if math.dist(q, a[:2]) > 0.8 and math.dist(q, b[:2]) > 0.8 and s.distance(Point(q)) < 0.6: return True
    return False
# vãos recusados pela conferência do aplicador no Unity (colisores reais / chão real embaixo do cabo) — item11_medir.txt
RECUSADOS_UNITY = [((641.7, -45.34), (624.5, -28.14)),     # Poste_rua_040–049: telecom a 0,32 m do que está embaixo
                   ((280.16, 389.62), (273.21, 397.11)),   # Poste_039–RE_0466: telecom a 1,58 m do que está embaixo
                   ((942.3, 340.0), (952.3, 318.5))]          # Poste_rua_030.001–Poste_RE_0917 (novo): cabo bate no Predio_050
def _rec(a, b):
    for p, q in RECUSADOS_UNITY + RECUSADOS_EXTRA:
        if (math.dist(a[:2], p) < 0.5 and math.dist(b[:2], q) < 0.5) or (math.dist(a[:2], q) < 0.5 and math.dist(b[:2], p) < 0.5): return True
    return False
RECUSADOS_EXTRA = []
# pontos onde o cabo bateu em colisor real no Unity (prédio que não está em cena_objs.json): nenhum vão passa a < 4 m deles
BATEU_UNITY = [(948.0, 331.1)]   # Bairro_Parque/Predio_050 (item11_medir 18:07)
def vao(a, b, passo):
    if _rec(a, b): return "recusado na conferência do Unity"
    if any(LineString([a[:2], b[:2]]).distance(Point(p)) < 4.0 for p in BATEU_UNITY): return "bate em prédio (conferência do Unity)"
    L = math.dist(a[:2], b[:2])
    if L < 3.0 or L > 40.0: return "comprimento"
    if passa_em_poste(a, b): return "passa num poste"
    m = motivo_vao(a, b, passo)
    if m: return m
    return predio_no_vao(a, b)
TN = sorted(T); TP = {c: (T[c]["x"], T[c]["z"], T[c]["y"]) for c in TN}
TXY = np.array([TP[c][:2] for c in TN]); KT = cKDTree(TXY)
# 2a) mesma calçada (não pisa no asfalto), árvore geradora mínima por pedaço
arestas = []
for i, j in sorted(KT.query_pairs(40.0)):
    a, b = TP[TN[i]], TP[TN[j]]
    if RG.asfalto_no_vao(a, b) > RG.ASF_TOL: continue
    if vao(a, b, "linha") is None: arestas.append((math.dist(a[:2], b[:2]), i, j))
arestas.sort(); pai = list(range(len(TN)))
def raiz(i):
    while pai[i] != i: pai[i] = pai[pai[i]]; i = pai[i]
    return i
VAOS = []
for L, i, j in arestas:
    ri, rj = raiz(i), raiz(j)
    if ri != rj: pai[ri] = rj; VAOS.append((TN[i], TN[j], round(L, 1), "linha"))
grupos = collections.defaultdict(list)
for i in range(len(TN)): grupos[raiz(i)].append(TN[i])
print(f"vãos na mesma calçada: {len(VAOS)}; pedaços: {len(grupos)}", flush=True)
# 2b) cada pedaço liga UMA vez na rede com fio (RE, Vila, LN) ou num pedaço já ligado — o mais barato primeiro
REDE = {n: p for n, p in RE.items()}; REDE.update({n: p for n, p in LN.items()})
REDE.update({c: (d["x"], d["z"], d["y"]) for c, d in VILA.items()})
RN = list(REDE); RXY = np.array([REDE[n][:2] for n in RN]); KR = cKDTree(RXY)
lig_xy = []; lig_nome = []
pend = {g: m for g, m in grupos.items()}; LIGA = []
def melhor(membros):
    best = None
    for c in membros:
        a = TP[c]
        cands = [(RN[k], REDE[RN[k]]) for k in KR.query_ball_point(a[:2], 40.0)]
        if lig_xy:
            KL = cKDTree(np.array(lig_xy)); cands += [(lig_nome[k], TP[lig_nome[k]]) for k in KL.query_ball_point(a[:2], 40.0)]
        for n, b in cands:
            L = math.dist(a[:2], b[:2]); cr = RG.asfalto_no_vao(a, b) > RG.ASF_TOL
            custo = L + (40.0 if cr else 0.0)
            if best is not None and custo >= best[0]: continue
            if vao(a, b, "ilha") is None: best = (custo, c, n, round(L, 1), cr)
    return best
mudou = True
while pend and mudou:
    mudou = False; esc = None
    for g, m in pend.items():
        b = melhor(m)
        if b and (esc is None or b[0] < esc[1][0]): esc = (g, b)
    if esc:
        g, (custo, c, n, L, cr) = esc
        LIGA.append((c, n, L, "ilha" + (" (atravessa a rua)" if cr else ""))); mudou = True
        for c2 in pend.pop(g): lig_xy.append(TP[c2][:2]); lig_nome.append(c2)
# 2c) pedaço sem ligação direta: UM poste de energia novo (cópia do Poste_RE de calçada com luminária, como o I08c/item 02) na
#     calçada, a 0,8–1,2 m da guia, ligando o pedaço na rede (lei: "pôr mais postes onde dá e fazer a fiação")
NOVOS_P = []; prox = [916]
def tenta_ponte(membros):
    alvos = dict(REDE); alvos.update({n: TP[n] for n in lig_nome}); alvos.update({p["nome"]: (p["x"], p["z"], p["y"]) for p in NOVOS_P})
    AN = list(alvos); KA = cKDTree(np.array([alvos[n][:2] for n in AN]))
    best = None
    for c in membros:
        a = TP[c]
        for gx in np.arange(a[0] - 38, a[0] + 38.1, 1.5):
            for gz in np.arange(a[1] - 38, a[1] + 38.1, 1.5):
                if math.hypot(gx - a[0], gz - a[1]) > 38: continue
                dg = ASF_B.distance(Point(gx, gz))
                if dg < 0.6 or dg > 1.2: continue
                if livre(gx, gz, None): continue
                y = chao(gx, gz); p = (gx, gz, y if y is not None else a[2])
                L1 = math.dist(a[:2], p[:2])
                if best is not None and L1 >= best[0]: continue
                for k in KA.query_ball_point(p[:2], 40.0):
                    n = AN[k]; b = alvos[n]; L2 = math.dist(p[:2], b[:2])
                    if best is not None and L1 + L2 >= best[0]: continue
                    if vao(a, p, "ilha") is None and vao(p, b, "ilha") is None: best = (L1 + L2, c, p, n, L1, L2)
    return best
for g in list(pend):
    b = tenta_ponte(pend[g])
    if not b: continue
    _, c, p, n, L1, L2 = b; nome = f"Poste_RE_{prox[0]:04d}"; prox[0] += 1
    q = Point(p[0], p[1]); pg = nearest_points(q, ASF_B)[1]
    NOVOS_P.append(dict(nome=nome, x=round(p[0], 3), z=round(p[1], 3), y=round(p[2], 3), bx=round(pg.x - p[0], 3), bz=round(pg.y - p[1], 3)))
    OUTROS.append(("RE/" + nome, p[0], p[1]))
    LIGA.append((c, nome, round(L1, 1), "poste novo")); LIGA.append((nome, n, round(L2, 1), "poste novo -> rede"))
    for c2 in pend.pop(g): lig_xy.append(TP[c2][:2]); lig_nome.append(c2)
print(f"postes de energia novos (ponte): {len(NOVOS_P)}", flush=True)
SEM = sorted(c for m in pend.values() for c in m)
print(f"pedaços ligados na rede: {len(LIGA)}; postes que ficaram sem ligação possível: {len(SEM)}", flush=True)

# ---------------- saída
def curto(c): return c.replace("ReeloCityBairros/", "")
out = open(os.path.join(AQUI, "plano11.txt"), "w", encoding="utf-8")
def w(*a): print(*a, file=out)
w("ITEM 11 — plano pelo disco (cena fonte md5 db54ee11…, depois do item 02 do lote 01/12)")
w(f"postes do modelo PosteGLB/LIB_Poste_rua/Postes fora da Vila (energia sem fio): {len(T)}")
cnt = collections.Counter(re.sub(r"/[^/]*$", "", curto(c)) for c in T); [w(f"   {v:3d}  {k}") for k, v in cnt.most_common()]
w(f"\n1) MEIO DA CALÇADA -> BEIRA (0,8 m da guia): {len(MOV)}")
for m in MOV: w(f"   {curto(m['caminho'])}: guia {m['d_guia']} m  ({m['de'][0]}, {m['de'][1]}) -> ({m['para'][0]}, {m['para'][1]}) chão {m['y']}  braço para a rua {m['rua']}")
w(f"   não dá para mover (fica onde está, listado): {len(NAO_MOV)}")
for c, dg, m in NAO_MOV: w(f"   {curto(c)}: guia {dg} m — {m}")
w(f"\n2) VÃOS NOVOS: {len(VAOS)} na mesma calçada + {len(LIGA)} ligações na rede = {len(VAOS) + len(LIGA)}")
for a, b, L, p in VAOS + LIGA: w(f"   {curto(a)} — {curto(b)}  {L} m  {p}")
w(f"\n2b) POSTES DE ENERGIA NOVOS (ponte até a rede, cópia do Poste_RE com luminária): {len(NOVOS_P)}")
for p in NOVOS_P: w(f"   {p['nome']} em ({p['x']}, {p['z']}) chão {p['y']}")
w(f"\n3) SEM LIGAÇÃO POSSÍVEL pela regra (precisa de poste de energia intermediário): {len(SEM)}")
for c in SEM: w(f"   {curto(c)} ({T[c]['x']:.1f}, {T[c]['z']:.1f})")
out.close()
with open(os.path.join(AQUI, "plano11_unity.txt"), "w", encoding="utf-8") as f:
    for m in MOV: f.write(f"M|{m['caminho']}|{m['para'][0]}|{m['y']}|{m['para'][1]}|{m['rua'][0]}|{m['rua'][1]}\n")
    for p in NOVOS_P: f.write(f"P|{p['nome']}|{p['x']}|{p['y']}|{p['z']}|{p['bx']}|{p['bz']}\n")
    for a, b, L, p in VAOS + LIGA: f.write(f"V|{a}|{b}|{L}\n")
json.dump(dict(mover=MOV, nao_mover=NAO_MOV, vaos=VAOS + LIGA, sem=SEM, alvo={c: {k: v for k, v in d.items()} for c, d in T.items()}),
          open(os.path.join(AQUI, "plano11.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0, default=float)
print("ok", flush=True)
