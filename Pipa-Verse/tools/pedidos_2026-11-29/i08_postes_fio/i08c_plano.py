# -*- coding: utf-8 -*-
# I08c (30/11/2026) — decisão do Eduardo: "Tu vai colocar mais postes onde dá pra colocar e fazer a fiação ... poste de energia
# elétrica e não poste de luz". Para CADA poste de energia ainda sem fio depois do I08 + I08b (14 da rede nova RE + 7 da Laje Nova),
# acha uma corrente de postes de ENERGIA novos (mesmo modelo da rede) até a rede que já tem fio, com vãos que passam na regra
# aprovada do T12; e calcula o destino dos 8 postes de luz que estão dentro da pista (achados pelo i05).
# Pontos válidos para poste novo (pela conta, sem Unity):
#   - em cima de calçada ou canteiro de malha.json (nunca no asfalto: lei "nada em cima da rua"), a ≥ 0,5 m da guia (borda do asfalto);
#   - a ≥ 1,2 m de toda faixa/conversão do trânsito (rede_trafego.json);
#   - fora de prédio (pegada de cena_objs.json + 0,8 m) e a ≥ 1,0 m de árvore, sinal, semáforo, poste (qualquer, cena de hoje) e objeto
#     pequeno da calçada;
#   - chão = topo da calçada/canteiro no ponto (malha.json); o poste nasce nesse nível.
# Vão novo: ≤ 40 m; t12_regra.motivo_vao no passo "ilha" (é a única ligação daquele poste: atravessa rua só em ângulo reto ≥ 60°,
#   nunca por dentro da rua nem em diagonal; mesmo nível ou rampa ≤ 12 %; telecom ≥ 4,5 m) + não passa por prédio (predios.py) +
#   não passa a < 0,6 m de outro poste. Custo = comprimento + 15 por poste novo + 40 por travessia de rua (prefere contornar pela calçada).
# Saída: i08c_plano.json (postes novos, vãos novos, destinos dos 8 postes de luz) + i08c_plano.txt.
import os, sys, json, math, re, pickle, heapq, ctypes
import numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); sys.exit(4)
sys.path.insert(0, os.path.join(RAIZ, "tools/pedidos_2026-11-26/t02_t12_fios")); sys.path.insert(0, AQUI)
import t12_regra as RG
from t12_regra import motivo_vao
from predios import predio_no_vao, PEC
from shapely.geometry import Point, LineString, Polygon
from shapely.ops import unary_union
from shapely.prepared import prep
from shapely.strtree import STRtree
from scipy.spatial import cKDTree
from base import trs, gos, caminho, mundo, ativo
import censo

def pico_mb():
    class PMC(ctypes.Structure):
        _fields_ = [("cb", ctypes.c_ulong), ("PageFaultCount", ctypes.c_ulong), ("PeakWorkingSetSize", ctypes.c_size_t), ("WorkingSetSize", ctypes.c_size_t),
                    ("QuotaPeakPagedPoolUsage", ctypes.c_size_t), ("QuotaPagedPoolUsage", ctypes.c_size_t), ("QuotaPeakNonPagedPoolUsage", ctypes.c_size_t),
                    ("QuotaNonPagedPoolUsage", ctypes.c_size_t), ("PagefileUsage", ctypes.c_size_t), ("PeakPagefileUsage", ctypes.c_size_t)]
    c = PMC(); c.cb = ctypes.sizeof(PMC); k32 = ctypes.windll.kernel32; k32.GetCurrentProcess.restype = ctypes.c_void_p
    ctypes.windll.psapi.GetProcessMemoryInfo.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_ulong]
    ctypes.windll.psapi.GetProcessMemoryInfo(k32.GetCurrentProcess(), ctypes.byref(c), c.cb)
    return c.PeakWorkingSetSize / 2 ** 20

# ---------------- chão: calçadas e canteiros (topo) de malha.json
J = RG.J
SUP = []
for k in J:
    if not isinstance(J[k], dict) or "v" not in J[k]: continue
    if not (k.startswith("Calcada") or k.startswith("Canteiros")): continue
    v, t = J[k]["v"], J[k]["t"]
    for a, b, c in t:
        p = Polygon([v[a][:2], v[b][:2], v[c][:2]])
        if p.area > 1e-3: SUP.append((p, (v[a], v[b], v[c])))
_TS = STRtree([p for p, _ in SUP])
def chao(x, y):
    "topo da calçada/canteiro em (x, y) (maior z dos triângulos que contêm o ponto); None fora"
    q = Point(x, y); best = None
    for i in _TS.query(q):
        p, (A, B, C) = SUP[int(i)]
        if not p.covers(q): continue
        d = (B[1] - C[1]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[1] - C[1])
        if abs(d) < 1e-9: continue
        w1 = ((B[1] - C[1]) * (x - C[0]) + (C[0] - B[0]) * (y - C[1])) / d; w2 = ((C[1] - A[1]) * (x - C[0]) + (A[0] - C[0]) * (y - C[1])) / d
        z = w1 * A[2] + w2 * B[2] + (1 - w1 - w2) * C[2]
        best = z if best is None else max(best, z)
    return best
ASF5 = prep(RG.ASF.buffer(0.5))            # guia + 0,5 m
# ---------------- trânsito
TR = json.load(open(os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), encoding="utf-8"))
_LANES = [LineString(f["pts"]) for f in TR["faixas"] + TR["conexoes"] if len(f["pts"]) > 1]
_TL = STRtree(_LANES)
def d_trafego(x, y):
    q = Point(x, y); idx = _TL.query(q.buffer(5.0))
    return min((_LANES[int(i)].distance(q) for i in idx), default=99.0)
# ---------------- prédios e obstáculos
PRED8 = prep(unary_union([p for p, *_ in PEC]).buffer(0.8))
O = json.load(open(os.path.join(RAIZ, "tools/energia/cidade/cena_objs.json"), encoding="utf-8"))
obs = []
for o in O:
    if not o["c"] or o["c"].startswith(("carro_", "Digo", "Fundo_lago")): continue
    if o["y1"] - o["y0"] < 0.4 or re.search(r"chao|terreno|grama|calcada|asfalto|piso|meio_fio|guia|faixa|sinaliz|lago", o["n"] + o["c"], re.I): continue
    p = Polygon(o["pe"]).buffer(0)
    if 0 < p.area < 30: obs.append(p)
for x, y in J["_arvores"]: obs.append(Point(x, y).buffer(0.4))
for sn in J["_sinais"]: obs.append(Point(*sn["pos"]).buffer(0.15))
for x, y in J["_semaforos"]: obs.append(Point(x, y).buffer(0.2))
# todos os postes da cena de HOJE (energia e luz), pela posição do Transform (cena.pkl) + rede RE dos setores (P05)
POSTES_CENA = []
for ti, (g, fa, M) in trs.items():
    n = gos[g][0]
    if re.match(r"(Poste|PosteEnergia|OF_poste|Praca_redonda_poste)", n) and not n.endswith("_colisor"):
        W = mundo(ti)
        if abs(W[0, 3]) + abs(W[2, 3]) > 1e-3: POSTES_CENA.append((n, W[0, 3], W[2, 3]))
SR = pickle.load(open(os.path.join(RAIZ, "tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl"), "rb"))
RE = {}
for o in SR:
    m = re.match(r"^Poste_RE_(\d{4})$", o["nome"])
    if m and o["cena"].startswith("Perto"): W = o["W"]; RE[int(m.group(1))] = (W[0, 3], W[2, 3], W[1, 3])
del SR
for i, (x, y, z) in RE.items(): POSTES_CENA.append((f"Poste_RE_{i:04d}", x, y))
for _, x, y in POSTES_CENA: obs.append(Point(x, y).buffer(0.25))
OBST1 = prep(unary_union(obs).buffer(1.0)); del obs
PXY = np.array([[x, y] for _, x, y in POSTES_CENA]); KP = cKDTree(PXY)

VIAS = json.load(open(os.path.join(RAIZ, "tools/malha/unity/trafego_rede.json"), encoding="utf-8"))["vias"]
VL = [(LineString(v["pts"]), v["larg"], v.get("canteiro") or 0.0, v["nome"]) for v in VIAS if len(v["pts"]) > 1]
_TV = STRtree([l for l, *_ in VL])
def na_pista(x, y):
    "nome da via (rede do trânsito de hoje) se o ponto está na pista ou a < 0,5 m da guia; canteiro central (≥ 0,5 m da guia) não conta"
    q = Point(x, y)
    for i in _TV.query(q.buffer(12)):
        l, larg, cant, n = VL[int(i)]; d = l.distance(q)
        if cant > 0 and d < cant / 2 - 0.5: continue
        if d < larg / 2 + 0.5: return n
    return None
def ponto_ok(x, y):
    "None = pode ter poste novo; senão o motivo"
    if ASF5.contains(Point(x, y)): return "asfalto/guia"
    if na_pista(x, y): return "pista " + na_pista(x, y)
    z = chao(x, y)
    if z is None: return "fora de calçada/canteiro"
    if d_trafego(x, y) < 1.2: return "faixa do trânsito"
    if PRED8.contains(Point(x, y)): return "prédio"
    if OBST1.contains(Point(x, y)): return "objeto/árvore/poste"
    return None

# ---------------- redes de hoje (depois do I08 + I08b)
LN = {}
for ti, (g, fa, M) in trs.items():
    m = re.search(r"Bairro_LajeNova/PosteEnergia_LN_(\d+)$", caminho(ti))
    if m and ativo(ti): W = mundo(ti); LN[int(m.group(1))] = (W[0, 3], W[2, 3], W[1, 3])
alvo = json.load(open(os.path.join(AQUI, "i08_alvo.json")))["vaos"]
NB = json.load(open(os.path.join(AQUI, "i08b_novos.json"), encoding="utf-8")); NL = json.load(open(os.path.join(AQUI, "i08b_ln.json"), encoding="utf-8"))
sem_re = sorted(censo.censo(set(alvo), [(v["a"], v["b"]) for v in NB["novos"]]))
sem_ln = [int(b["poste"][-3:]) for b in NL["bloqueados"]]
com_re = [i for i in RE if i not in sem_re]
ln_lig = set()
for ti, (g, fa, M) in trs.items():
    m = re.search(r"Bairro_LajeNova/Fios_LN_(\d+)_(\d+)$", caminho(ti))
    if m and ativo(ti): ln_lig |= {int(m.group(1)), int(m.group(2))}
for v in NL["novos"]: ln_lig |= {v["a"], v["b"]}
com_ln = [i for i in LN if i in ln_lig]
print(f"sem fio: RE {len(sem_re)} {sem_re}; LN {len(sem_ln)} {sem_ln}; pico {pico_mb():.0f} MB", flush=True)

# pares que o T12/T12b APAGOU nunca voltam (regra aprovada)
_t12b = open(os.path.join(RAIZ, "tools/pedidos_2026-11-26/t12b_fios_mapa/t12b_plano_unity.txt"), encoding="utf-8").read()
APAG = {frozenset((f"Poste_RE_{a}", f"Poste_RE_{b}")) for a, b in re.findall(r"Fios_RE_(\d{4})_(\d{4})", " ".join(censo.fora_v))}
APAG |= {frozenset((f"PosteEnergia_LN_{a}", f"PosteEnergia_LN_{b}")) for a, b in re.findall(r"^O\|Fios_LN_(\d+)_(\d+)\|", _t12b, re.M)}
# ---------------- busca
GRADE, RAIO, VMAX = 3.0, 160.0, 40.0
def vao_ok(a, b, ignora=()):
    "a, b = (x, y, z). None se o vão pode existir"
    L = math.dist(a[:2], b[:2])
    if L < 3.0 or L > VMAX: return "comprimento"
    if MODO2["ativo"]:
        s_ = LineString([a[:2], b[:2]])
        for k in KP.query_ball_point([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], L / 2 + 1):
            q = PXY[k]
            if math.dist(q, a[:2]) > 0.8 and math.dist(q, b[:2]) > 0.8 and s_.distance(Point(q)) < 0.6: return "passa num poste"
        return vao_ok2(a, b)
    s = LineString([a[:2], b[:2]])
    for k in KP.query_ball_point([(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], L / 2 + 1):
        q = PXY[k]
        if math.dist(q, a[:2]) > 0.8 and math.dist(q, b[:2]) > 0.8 and s.distance(Point(q)) < 0.6: return "passa num poste"
    m = motivo_vao(a, b, "ilha")
    if m: return m
    return predio_no_vao(a, b)
# chão REAL debaixo do cabo (calçada, canteiro e ASFALTO de malha.json, com rampas e tabuleiros), para o modo 2
SUP2 = []
for k in J:
    if isinstance(J[k], dict) and "v" in J[k] and (k.startswith("Calcada") or k.startswith("Canteiros") or k.startswith("Asfalto")):
        v, t = J[k]["v"], J[k]["t"]
        for a_, b_, c_ in t:
            p = Polygon([v[a_][:2], v[b_][:2], v[c_][:2]])
            if p.area > 1e-3: SUP2.append((p, max(v[a_][2], v[b_][2], v[c_][2])))
_TS2 = STRtree([p for p, _ in SUP2])
def piso_max(x, y):
    q = Point(x, y); zs = [z for i in _TS2.query(q) for p, z in [SUP2[int(i)]] if p.covers(q)]
    return max(zs) if zs else None
MODO2 = {"ativo": False}
def vao_ok2(a, b):
    """modo 2 (só para poste que o modo 1 não liga): rampa até 25 % SEGUINDO a rua (morro da Laje Nova), e o cabo mais baixo a ≥ 4,5 m
    de TODO piso que passa embaixo (calçada, asfalto, tabuleiro de viaduto — malha.json — e terreno): nunca atravessa tabuleiro."""
    m = motivo_vao(a, b, "ilha")
    if m is None: return None
    if not m.startswith("nível diferente"): return m
    L = math.dist(a[:2], b[:2]); dz = abs(a[2] - b[2])
    if dz / max(L, 1e-6) > 0.25: return m + " (> 25 %)"
    if RG.angulo_com_rua(a, b) > 30: return m + " (não segue a rua)"
    L3 = math.dist(a, b)
    for k in range(1, 16):
        t = k / 16; x = a[0] + (b[0] - a[0]) * t; y = a[1] + (b[1] - a[1]) * t
        z = a[2] + (b[2] - a[2]) * t + RG.Z_TEL2 - 4 * RG.F_TEL * L3 * t * (1 - t)
        pz = [v for v in (piso_max(x, y), RG.terreno(x, y)) if v is not None and v > -1e8]
        if pz and z - max(pz) < RG.ALT_MIN: return f"cabo a {z - max(pz):.2f} m do piso"
    return predio_no_vao(a, b)
def atravessa(a, b): return RG.asfalto_no_vao(a, b) > RG.ASF_TOL

DIAG = {}
novos_postes = []          # {"id", "rede", "x", "y", "z"}
novos_vaos = []            # {"a": nome, "b": nome, "rede"}
relatorio = []
def nome_no(rede, k):
    return (f"Poste_RE_{k:04d}" if rede == "RE" else f"PosteEnergia_LN_{k:03d}")
prox_id = {"RE": 900, "LN": 100}
def buscar(rede, origem, GRADE=3.0, RAIO=160.0):
    base = RE if rede == "RE" else LN
    # alvo = qualquer poste de energia que já tem fio (rede nova RE ou Laje Nova: as duas estão ligadas entre si) ou poste novo já ligado
    alvos = {nome_no("RE", i): RE[i] for i in com_re}; alvos.update({nome_no("LN", i): LN[i] for i in com_ln})
    for p in novos_postes:
        if p["ligado"]: alvos[nome_no(p["rede"], p["id"])] = (p["x"], p["y"], p["z"])
    o = base[origem]
    ja = np.array([[p["x"], p["y"]] for p in novos_postes]) if novos_postes else np.zeros((0, 2))
    TA = cKDTree(np.array([p[:2] for p in alvos.values()]))
    # nós candidatos (grade) num raio
    nos = {}
    xs = np.arange(o[0] - RAIO, o[0] + RAIO + 0.1, GRADE); ys = np.arange(o[1] - RAIO, o[1] + RAIO + 0.1, GRADE)
    for x in xs:
        for y in ys:
            if (x - o[0]) ** 2 + (y - o[1]) ** 2 > RAIO ** 2: continue
            if len(ja) and np.min(np.hypot(ja[:, 0] - x, ja[:, 1] - y)) < 1.5: continue
            if ponto_ok(x, y) is None:
                z = chao(x, y); nos[("g", round(x, 2), round(y, 2))] = (float(x), float(y), float(z))
    for n, p in alvos.items():
        if math.dist(p[:2], o[:2]) <= RAIO + VMAX: nos[("t", n)] = p
    chaves = list(nos); XY = np.array([nos[k][:2] for k in chaves]); KN = cKDTree(XY)
    ini = ("o", nome_no(rede, origem)); nos[ini] = o
    h = lambda p: TA.query(p[:2])[0]
    dist = {ini: 0.0}; ant = {}; fila = [(h(o), 0, ini)]; cont = 1; vistos = set()
    while fila:
        _, _, u = heapq.heappop(fila); d = dist[u]
        if u in vistos: continue
        vistos.add(u)
        if u[0] == "t":
            cam = [u]
            while cam[-1] != ini: cam.append(ant[cam[-1]])
            return cam[::-1], nos, d
        pu = nos[u]
        for k in KN.query_ball_point(pu[:2], VMAX):
            v = chaves[k]
            if v in vistos: continue
            pv = nos[v]; L = math.dist(pu[:2], pv[:2])
            if u[0] != "g" and v[0] != "g" and frozenset((u[1], v[1])) in APAG: continue
            nd = d + L + (15.0 if v[0] == "g" else 0.0)
            if nd >= dist.get(v, 1e18): continue
            if vao_ok(pu, pv) is not None: continue          # no modo 2 o vao_ok chama o vao_ok2 depois de comprimento e "passa num poste"
            if atravessa(pu, pv): nd += 40.0
            if nd < dist.get(v, 1e18): dist[v] = nd; ant[v] = u; heapq.heappush(fila, (nd + h(pv), cont, v)); cont += 1
    # diagnóstico: por que não achou (vizinhos do poste de origem)
    mot = {}
    for k in KN.query_ball_point(o[:2], VMAX):
        r = vao_ok(o, nos[chaves[k]]) or ("ok" if not atravessa(o, nos[chaves[k]]) else "ok (atravessa)")
        r = re.sub(r"[\d.]+", "N", r); mot[r] = mot.get(r, 0) + 1
    DIAG[nome_no(rede, origem)] = {"nos_validos": len(chaves), "a_40m": sum(mot.values()), "motivos": mot}
    return None, nos, None

# poste sem fio ENTERRADO (base abaixo do topo da calçada/canteiro onde ele está, > 0,3 m): sobe para o chão antes de ligar
# (com a base enterrada até o cabo de telecom dele fica baixo e todo vão sai "nível diferente"). Ele não tem cabo nenhum: nada a reajustar.
AJUSTE = {}
for rede, lista in (("RE", sem_re), ("LN", sem_ln)):
    base = RE if rede == "RE" else LN
    for i in lista:
        x, y, z = base[i]; c = chao(x, y)
        if c is not None and c - z > 0.3: AJUSTE[nome_no(rede, i)] = round(c, 3); base[i] = (x, y, c)
print("postes sem fio enterrados que sobem ao chão:", AJUSTE, flush=True)
for rede, lista in (("RE", sem_re), ("LN", sem_ln)):
    for origem in lista:
        cam, nos, custo = buscar(rede, origem)
        if cam is None: cam, nos, custo = buscar(rede, origem, 2.0, 230.0)      # 2ª tentativa: grade mais fina e mais longe
        if cam is None:
            relatorio.append(f"  {nome_no(rede, origem)}: SEM caminho legal em 230 m | {DIAG.get(nome_no(rede, origem))}"); print(relatorio[-1], flush=True); continue
        nomes = []
        for c in cam:
            if c[0] == "g":
                x, y, z = nos[c]; i = prox_id[rede]; prox_id[rede] += 1
                novos_postes.append({"id": i, "rede": rede, "x": round(x, 3), "y": round(y, 3), "z": round(z, 3), "ligado": True, "para": nome_no(rede, origem)})
                nomes.append(nome_no(rede, i))
            else: nomes.append(c[1])
        for a, b in zip(nomes, nomes[1:]):
            pa = nos[cam[nomes.index(a)]]; pb = nos[cam[nomes.index(b)]]
            novos_vaos.append({"a": a, "b": b, "rede": "LN" if a.startswith("PosteEnergia") and b.startswith("PosteEnergia") else "RE", "L": round(math.dist(pa[:2], pb[:2]), 2), "atravessa_rua": atravessa(pa, pb)})
        relatorio.append(f"  {nome_no(rede, origem)}: {len(cam) - 2} poste(s) novo(s), {len(cam) - 1} vão(s): " + " -> ".join(nomes))
        print(relatorio[-1], f"| pico {pico_mb():.0f} MB", flush=True)

CANT = prep(RG._pol(["Canteiros_centrais"]).buffer(0.1))
# 2ª passada (modo 2) para quem ficou sem caminho
MODO2["ativo"] = True
for rede, lista in (("RE", sem_re), ("LN", sem_ln)):
    for origem in lista:
        n0 = nome_no(rede, origem)
        if not any(r.startswith(f"  {n0}: SEM") for r in relatorio): continue
        cam, nos, custo = buscar(rede, origem, 2.0, 230.0)
        if cam is None:
            relatorio.append(f"  {n0}: modo 2 (rampa ≤ 25 % seguindo a rua) também SEM caminho | {DIAG.get(n0)}"); print(relatorio[-1], flush=True); continue
        nomes = []
        for c in cam:
            if c[0] == "g":
                x, y, z = nos[c]; i = prox_id[rede]; prox_id[rede] += 1
                novos_postes.append({"id": i, "rede": rede, "x": round(x, 3), "y": round(y, 3), "z": round(z, 3), "ligado": True, "para": n0, "modo": 2})
                nomes.append(nome_no(rede, i))
            else: nomes.append(c[1])
        for k_ in range(len(nomes) - 1):
            pa, pb = nos[cam[k_]], nos[cam[k_ + 1]]; a, b = nomes[k_], nomes[k_ + 1]
            novos_vaos.append({"a": a, "b": b, "rede": "LN" if a.startswith("PosteEnergia") and b.startswith("PosteEnergia") else "RE", "L": round(math.dist(pa[:2], pb[:2]), 2), "atravessa_rua": atravessa(pa, pb), "modo": 2,
                               "dz": round(abs(pa[2] - pb[2]), 2)})
        relatorio.append(f"  {n0}: MODO 2 -> {len(cam) - 2} poste(s) novo(s), {len(cam) - 1} vão(s): " + " -> ".join(nomes)); print(relatorio[-1], f"| pico {pico_mb():.0f} MB", flush=True)
MODO2["ativo"] = False
# lado do braço (luminária) de cada poste novo: para o asfalto mais perto; direção da linha = média dos vãos
viz = {}
for v in novos_vaos: viz.setdefault(v["a"], []).append(v["b"]); viz.setdefault(v["b"], []).append(v["a"])
def pos(n):
    m = re.match(r"Poste_RE_(\d{4})$", n) or re.match(r"PosteEnergia_LN_(\d{3})$", n); i = int(m.group(1))
    for p in novos_postes:
        if nome_no(p["rede"], p["id"]) == n: return (p["x"], p["y"], p["z"])
    return RE[i] if n.startswith("Poste_RE") else LN[i]
for p in novos_postes:
    n = nome_no(p["rede"], p["id"]); o = np.array([p["x"], p["y"]]); d = np.zeros(2)
    for w in viz.get(n, []):
        u = np.array(pos(w)[:2]) - o; u /= np.linalg.norm(u)
        if d @ d > 1e-9 and u @ d < 0: u = -u
        d += u
    d = d / np.linalg.norm(d) if d @ d > 1e-9 else np.array([1.0, 0.0])
    q = RG.ASF.boundary.interpolate(RG.ASF.boundary.project(Point(*o))); bra = np.array([q.x, q.y]) - o
    bra = bra / (np.linalg.norm(bra) or 1)
    p["linha"] = [round(float(d[0]), 4), round(float(d[1]), 4)]; p["braco"] = [round(float(bra[0]), 4), round(float(bra[1]), 4)]
    p["canteiro"] = bool(CANT.contains(Point(*o))) if p["rede"] == "RE" else False

# ---------------- 8 postes de luz dentro da pista (i05): destinos
I5 = os.path.join(RAIZ, "tools/pedidos_2026-11-29/i05_carros_calcada/postes_destino.txt")
txt = open(I5, encoding="utf-8").read()
luz = []
for n, x0, y0, z0, xd, zd in re.findall(r"(\S+)\s+\S+\s+hoje \(([-\d.]+), ([-\d.]+), ([-\d.]+)\).*?\n\s+-> destino \(([-\d.]+), ([-\d.]+)\)", txt):
    luz.append({"nome": n, "hoje": [float(x0), float(z0)], "y": float(y0), "destino": [float(xd), float(zd)]})
# cabos de hoje (pontas) para o poste de luz não ficar embaixo de fio
pt = pickle.load(open(os.path.join(RAIZ, "tools/pedidos_2026-11-26/t12b_fios_mapa/pontas.pkl"), "rb"))
CAB = [LineString([v["A"][:2], v["B"][:2]]) for v in pt.values()]; del pt
_TC = STRtree(CAB)
def d_cabo(x, y): q = Point(x, y); return min((CAB[int(i)].distance(q) for i in _TC.query(q.buffer(3))), default=99.0)
def luz_ok(x, y, nome):
    if RG.ASF.buffer(0.45).contains(Point(x, y)) or na_pista(x, y): return "na pista/guia"
    if d_trafego(x, y) < 1.2: return f"faixa a {d_trafego(x, y):.2f} m"
    if PRED8.contains(Point(x, y)): return "prédio"
    k = [POSTES_CENA[j][0] for j in KP.query_ball_point([x, y], 1.0) if POSTES_CENA[j][0] != nome]
    if k: return "encosta em " + k[0]
    if d_cabo(x, y) < 0.6: return "embaixo de cabo"
    return None
for L_ in luz:
    x, y = L_["destino"]; m = luz_ok(x, y, L_["nome"])
    if m is not None or L_["nome"] == "Poste_050":
        # outro ponto: a 0,5 m atrás da guia, procurado em volta (perpendicular e ao longo da guia), o mais perto de onde está
        hx, hy = L_["hoje"]; melhor = None
        for r in np.arange(0.5, 12.01, 0.25):
            for a in np.arange(0, 360, 5):
                px, py = hx + r * math.cos(math.radians(a)), hy + r * math.sin(math.radians(a))
                dg = RG.ASF.distance(Point(px, py))
                if not (0.45 <= dg <= 0.8): continue
                if chao(px, py) is None: continue
                if luz_ok(px, py, L_["nome"]) is None: melhor = (px, py); break
            if melhor: break
        L_["motivo_troca"] = m or "i05: trânsito a 1,18 m"; L_["destino"] = [round(melhor[0], 2), round(melhor[1], 2)] if melhor else None
    x, y = L_["destino"]
    L_["guia"] = round(RG.ASF.distance(Point(x, y)), 2); L_["transito"] = round(d_trafego(x, y), 2); L_["cabo"] = round(d_cabo(x, y), 2)
    L_["chao"] = chao(x, y); L_["confere"] = luz_ok(x, y, L_["nome"]) or "ok"

json.dump({"novos_postes": novos_postes, "novos_vaos": novos_vaos, "luz": luz, "ajuste_nivel": AJUSTE, "sem_caminho": DIAG, "sem_re": sem_re, "sem_ln": sem_ln},
          open(os.path.join(AQUI, "i08c_plano.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
with open(os.path.join(AQUI, "i08c_plano.txt"), "w", encoding="utf-8") as f:
    f.write(f"I08c plano: postes sem fio antes: RE {len(sem_re)}, LN {len(sem_ln)}\n")
    f.write("\n".join(relatorio) + "\n")
    f.write(f"postes de energia NOVOS: RE {sum(p['rede'] == 'RE' for p in novos_postes)}, LN {sum(p['rede'] == 'LN' for p in novos_postes)}; vãos novos {len(novos_vaos)} "
            f"(atravessam rua em ângulo reto: {sum(v['atravessa_rua'] for v in novos_vaos)})\n")
    for p in novos_postes: f.write(f"  {nome_no(p['rede'], p['id'])} ({p['x']:.2f}; {p['y']:.2f}; chão {p['z']:.2f}) canteiro {p['canteiro']} para {p['para']}\n")
    for v in novos_vaos: f.write(f"  vão {v['a']} - {v['b']}  L {v['L']} m{'  (atravessa a rua em ângulo reto)' if v['atravessa_rua'] else ''}\n")
    f.write("postes de luz dentro da pista (i05) -> destino:\n")
    for L_ in luz: f.write(f"  {L_['nome']}: ({L_['hoje'][0]}; {L_['hoje'][1]}) -> {L_['destino']} | guia {L_['guia']} m, trânsito {L_['transito']} m, cabo {L_['cabo']} m, chão {L_['chao']} | {L_['confere']}{' | trocado: ' + L_['motivo_troca'] if 'motivo_troca' in L_ else ''}\n")
    f.write(f"postes sem fio enterrados que sobem ao chão (base -> topo da calçada): {AJUSTE}\n")
    f.write(f"pico de memória do processo: {pico_mb():.0f} MB\n")
print(open(os.path.join(AQUI, "i08c_plano.txt"), encoding="utf-8").read())
