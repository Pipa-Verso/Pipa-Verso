# P05: plano COMPLETO do conserto, calculado no disco, e o censo "depois" simulado.
#  A) postes da Vila com malha PosteGLB_ComCaixa desenhados ~1 m ao lado da origem (onde os fios prendem): mover o poste para os fios
#  B) postes do O12G voltam ao projeto de 19/10 e seus vãos/ramais voltam ao .glb
#  C) toda ponta de cabo > 5 cm da fixação: RE = fixação do projeto; Vila/LN = ponto mais perto da cruzeta/isolador (malha, >= 5 m)
#  D) cabo colado (< 0,8 m) num poste COM rede em que não está preso: o cabo passa a prender no isolador desse poste
#  E) poste SEM rede (luz) colado num cabo: afastar na calçada até >= 0,8 m, sem ir para a rua (faixa) nem entrar em prédio/casa
import pickle, json, re, numpy as np, collections
from scipy.spatial import cKDTree
from asset_mesh import biblioteca_tri, ponto_mais_perto
from glb import Glb
from base_glb import R, tr, pontas
mp = pickle.load(open("guid_map.pkl", "rb")); t = pickle.load(open("setores_rede.pkl", "rb"))
objs = [o for o in t if o["cena"].startswith(("Perto", "ReeloCity"))]
TAB = json.load(open("fixacoes_unity_local.json"))
O12G = {"Poste_RE_0480", "Poste_RE_0509", "Poste_RE_0565", "Poste_RE_0576"}
O12G_CABOS = {r for r, _ in json.load(open("malhas_o12_lowpoly.json"))} - {"Ramal_RE_0419"}
libc = {}
def malha_tri(ref):
    fid, guid = ref; p = mp[guid]
    if p not in libc: libc[p] = biblioteca_tri(p)
    lib = libc[p]
    if fid in lib: return lib[fid]
    if len(lib) == 1: return list(lib.values())[0]
    return None, None, None
def familia(n): return "RE" if n.startswith(("Fios_RE", "Ramal_RE")) else ("LajeNova" if "LN" in n else "Vila")
# ---------- postes
postes = {}
for o in objs:
    if o["raiz_poste"] and not o["raiz_fio"]:
        k = o["raiz_poste"] + "@" + o["cena"]; v = postes.setdefault(k, {"nome": o["raiz_poste"], "cena": o["cena"], "partes": [], "W": None})
        if o["nome"] == o["raiz_poste"]: v["W"] = o["W"]; v["cam"] = o["cam"]
        if o["malha"]:
            nm, P, T = malha_tri(o["malha"])
            if P is not None and len(T): v["partes"].append((nm, P @ o["W"][:3, :3].T + o["W"][:3, 3], T))
postes = {k: v for k, v in postes.items() if v["W"] is not None and v["partes"] and not v["nome"].endswith("_colisor")}
for k, v in postes.items(): v["o"] = v["W"][:3, 3].copy(); v["W"] = v["W"].copy()
def mover(v, d):
    v["partes"] = [(n, P + d, T) for n, P, T in v["partes"]]; v["o"] = v["o"] + d; v["W"][:3, 3] = v["o"]
glbp = {n["name"]: n for n in Glb(R + "RE_Postes.glb").J["nodes"]}
movs = []
def mover_AB():
  for k, v in postes.items():
      # A) ComCaixa: malha desenhada fora da origem do poste
      if "PosteGLB_ComCaixa" in [p[0] for p in v["partes"]]:
          Wp = np.vstack([p[1] for p in v["partes"]]); pe = Wp[Wp[:, 1] < Wp[:, 1].min() + 0.5].mean(0)
          d = v["o"] - pe; d[1] = 0
          if np.linalg.norm(d) > 0.05:
              movs.append(dict(tipo="A_comcaixa", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=(v["o"] + d).round(3).tolist(), desl=round(float(np.linalg.norm(d)), 3)))
              # o objeto vai para onde os fios prendem: a malha (pé) fica na origem antiga → objeto anda d
              mover(v, d)
      # B) O12G volta ao projeto
      if v["nome"] in O12G:
          tp = np.array(glbp[v["nome"]]["translation"]); alvo = np.array([tp[0], tp[1], -tp[2]]); d = alvo - v["o"]
          movs.append(dict(tipo="B_o12g_volta", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=alvo.round(3).tolist(), desl=round(float(np.linalg.norm(d)), 3)))
          mover(v, d)
fxd = {}; chaves = list(postes); kdp = None
def montar():
    global fxd, kdp
    f = collections.defaultdict(list)
    for k, v in postes.items():
        if re.fullmatch(r"Poste_RE_\d{4}", v["nome"]):
            for q in TAB.get(v["nome"], []): f[k].append(v["W"][:3, :3] @ np.array(q) + v["o"])  # a tabela já está no referencial Unity
    fxd = {k: np.array(x) for k, x in f.items()}
    kdp = cKDTree(np.array([postes[k]["o"] for k in chaves])[:, [0, 2]])
montar()
def fixacao(k, e):
    "ponto de fixação do poste k mais perto de e e a distância"
    v = postes[k]
    if k in fxd:
        F = fxd[k]; j = int(np.linalg.norm(F - e, axis=1).argmin()); return F[j], float(np.linalg.norm(F[j] - e))
    best = (None, 9e9)
    for n, P, T in v["partes"]:
        T2 = T[P[T].min(1)[:, 1] > v["o"][1] + 5.0]   # só a parte alta (cruzeta, isoladores, braçadeira)
        if not len(T2): continue
        q, d = ponto_mais_perto(e, P[T2[:, 0]], P[T2[:, 1]], P[T2[:, 2]])
        if d < best[1]: best = (q, d)
    return best
# ---------- cabos
orig_cabo = collections.defaultdict(list)
for f in ["RE_Fiacao.glb", "RE_Ramais.glb"]:
    g = Glb(R + f)
    for n in g.J["nodes"]:
        if "mesh" in n and n["name"] in O12G_CABOS:
            M, tt = tr(n)
            for mat, P in g.prims(n["mesh"]): orig_cabo[n["name"]].append((P @ M.T + tt) * [1, 1, -1])
cabos = []
for o in objs:
    rf = o["raiz_fio"]
    if not rf or not o["malha"]: continue
    nm, P, T = malha_tri(o["malha"])
    if P is None: continue
    W = P @ o["W"][:3, :3].T + o["W"][:3, 3]
    if rf in O12G_CABOS:
        c = [x for x in orig_cabo[rf] if len(x) == len(W)]
        if c: W = c[0]
    a, b, L = pontas(W)
    if L < 1.5: continue
    if rf.startswith("Ramal") and max(a[1], b[1]) < 5.0: continue
    cabos.append(dict(rf=rf, nome=o["nome"], cena=o["cena"], cam=o["cam"], W=W, a=a, b=b, L=L, ram=rf.startswith("Ramal"), o12g=rf in O12G_CABOS))
def eixo(c):
    d = (c["b"] - c["a"])[[0, 2]]; d = d / np.linalg.norm(d); return np.array([d[0], 0, d[1]])
def s_de(c, P): u = eixo(c); return ((P - c["a"]) @ u) / max(((c["b"] - c["a"]) @ u), 1e-6)
def medir_pontas(cs):
    res = []
    for ci, c in enumerate(cs):
        lst = [(0.0, c["a"]), (1.0, c["b"])]
        if c["ram"]: lst = [max(lst, key=lambda x: x[1][1])]
        for s, e in lst:
            _, ii = kdp.query(e[[0, 2]], k=3); best = (9e9, None, None)
            for i in np.atleast_1d(ii):
                q, d = fixacao(chaves[i], e)
                if q is not None and d < best[0]: best = (d, chaves[i], q)
            res.append(dict(ci=ci, s=s, e=e, d=best[0], poste=best[1], q=best[2]))
    return res
antes_real = medir_pontas(cabos)   # estado de hoje, antes de qualquer conserto
mover_AB()
# F) postes de luz em cima do asfalto da rua -> meio da calçada (luz_rua_para_calcada.json, medido nas malhas Asfalto/Calcadas)
_ns = {}; exec(open("calcada_perto.py", encoding="utf-8").read().split("res = []")[0], _ns)
def na_calcada(q):
    x, z = float(q[0]), float(q[1]); SETd = _ns["SET"]
    s = _ns["superf"](x, z, SETd + f"Perto_{int(np.floor(x/50))}_{int(np.floor(z/50))}.unity") | _ns["superf"](x, z, SETd + "../ReeloCity.unity")
    return "Asfalto" not in s
for f in json.load(open("luz_rua_para_calcada.json")):
    if not f["para"]: continue
    for k, v in postes.items():
        if v["nome"] == f["poste"] and np.linalg.norm(v["o"] - f["de"]) < 0.1:
            alvo = np.array([f["para"][0], 0.15, f["para"][2]]); d = alvo - v["o"]
            movs.append(dict(tipo="F_rua_para_calcada", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=alvo.round(3).tolist(), desl=round(float(np.linalg.norm(d)), 3)))
            mover(v, d)
montar()
rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
SA, SB = [], []
for f in rt["faixas"]:
    p = np.array(f["pts"])
    for i in range(len(p) - 1): SA.append(p[i]); SB.append(p[i + 1])
SA, SB = np.array(SA), np.array(SB); kds = cKDTree((SA + SB) / 2)
def dist_faixa(x):
    idx = kds.query_ball_point(x, 60)
    if not idx: return 99.0
    A, B = SA[idx], SB[idx]; d = B - A; tt = np.clip(((x - A) * d).sum(1) / np.maximum((d * d).sum(1), 1e-9), 0, 1)
    return float(np.linalg.norm(A + d * tt[:, None] - x, axis=1).min())
cx = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/caixas.json"))
CC = np.array([b["c"] for b in cx]); kdc = cKDTree(CC[:, [0, 2]])
def em_predio(x, y, folga=0.4):
    for i in kdc.query_ball_point(x, 40):
        b = cx[i]; C = np.array(b["c"]); A = np.array([b["ax"], b["ay"], b["az"]]); L = np.linalg.norm(A, axis=1)
        if (L == 0).any(): continue
        U = A / L[:, None]; q = U @ (np.array([x[0], y + 1.0, x[1]]) - C)
        if np.all(np.abs(q) < L + np.array([folga, 0, folga])): return b["dono"]
    return None
passa_antes = [dict(ci=(x["cabo"]), poste=x["poste"].replace("_colisor","")) for x in json.load(open("passa_poste.json"))]
PO2 = None

# ---------- iteração: pontas no isolador (C), cabo colado em poste COM rede passa a prender nele (D), poste de luz afastado (E)
antes = medir_pontas(cabos)   # depois de A/B (só para referência)
ctrl = [dict() for _ in cabos]
def deformar(c, cc):
    if not cc: return c["W"]
    xs = sorted(cc); vs = [cc[s] for s in xs]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    s = np.clip(s_de(c, c["W"]), 0, 1)
    return c["W"] + np.stack([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)], 1)
def atual():
    out = []
    for ci, c in enumerate(cabos):
        W2 = deformar(c, ctrl[ci]); out.append(dict(c, W=W2, a=W2[np.argmin(np.abs(s_de(c, W2)))] if False else None))
        a, b, L = pontas(W2); out[-1]["a"], out[-1]["b"] = a, b
    return out
def soma(ci, s, dv):
    s = round(float(s), 4); ctrl[ci][s] = ctrl[ci].get(s, np.zeros(3)) + dv
def desl_em(ci, s):
    cc = ctrl[ci]
    if not cc: return np.zeros(3)
    xs = sorted(cc); vs = [cc[x] for x in xs]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    return np.array([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)])
def prender_meio(ci, s, dv):
    "controle no meio do vão: substitui os vizinhos (±0,1) para não fazer zigue-zague"
    s = round(float(s), 4); base = desl_em(ci, s) + dv
    for x in [x for x in ctrl[ci] if 0.0 < x < 1.0 and abs(x - s) < 0.1]: del ctrl[ci][x]
    ctrl[ci][s] = base
def toca_fixacao(k, W):
    "menor distância do cabo (pontos W) à fixação do poste k"
    if k in fxd: return float(cKDTree(W).query(fxd[k])[0].min())
    sub = W[np.linalg.norm(W[:, [0, 2]] - postes[k]["o"][[0, 2]], axis=1) < 2.0]
    if not len(sub): return 9e9
    return min(fixacao(k, p)[1] for p in sub[:: max(1, len(sub) // 40)])
rt = None
movE, pend, acoes = [], [], collections.Counter()
LUZ_FOLGA = 0.85
for it in range(8):
    cs = atual(); mud = 0
    # C) pontas
    for r in medir_pontas(cs):
        if 0.05 < r["d"] < 3.0:
            c = cabos[r["ci"]]; s = r["s"]; soma(r["ci"], s, r["q"] - r["e"]); mud += 1
    cs = atual()
    presos_de = collections.defaultdict(set)
    for r in medir_pontas(cs):
        if r["d"] < 3.0: presos_de[r["ci"]].add(r["poste"])
    com_rede = set(p for v in presos_de.values() for p in v)
    # D/E
    precisa = collections.defaultdict(list)   # poste de luz -> pontos de cabo perto
    for ci, c in enumerate(cs):
        W = c["W"][:: max(1, len(c["W"]) // 400)]
        for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], 1.2)):
            for j in lst:
                k = chaves[j]
                if k in presos_de[ci]: continue
                v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
                if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
                d = float(np.linalg.norm(W[kk, [0, 2]] - v["o"][[0, 2]]))
                if k in com_rede:
                    if d < 0.6 and toca_fixacao(k, c["W"]) > 0.06:
                        s = float(np.clip(s_de(cabos[ci], W[kk]), 0.03, 0.97)); q, dq = fixacao(k, W[kk])
                        if q is not None: prender_meio(ci, s, q - W[kk]); acoes["D_prender"] += 1; mud += 1; presos_de[ci].add(k)
                elif d < LUZ_FOLGA: precisa[k].append(W[kk])
    # E) afastar poste de luz: menor deslocamento que deixa TODOS os cabos a >= 0,85 m, sem rua nem prédio
    for k, pts in precisa.items():
        v = postes[k]; o2 = v["o"][[0, 2]]; P2 = np.array(pts)[:, [0, 2]]; dc = dist_faixa(o2); best = None
        for r in np.arange(0.1, 4.01, 0.05):
            for ang in np.linspace(0, 2 * np.pi, 48, endpoint=False):
                novo = o2 + r * np.array([np.cos(ang), np.sin(ang)])
                if np.linalg.norm(P2 - novo, axis=1).min() < LUZ_FOLGA: continue
                # todos os cabos perto do lugar novo também
                ok = True
                for c in cs:
                    if np.linalg.norm(((c["a"] + c["b"]) / 2)[[0, 2]] - novo) > c["L"] / 2 + 3: continue
                    W = c["W"]; m = np.linalg.norm(W[:, [0, 2]] - novo, axis=1) < LUZ_FOLGA
                    if (m & (W[:, 1] > v["o"][1] + 0.5)).any(): ok = False; break
                if not ok: continue
                df = dist_faixa(novo)
                if not (df >= 2.3 or df >= dc - 0.01): continue
                if em_predio(novo, v["o"][1]): continue
                if not na_calcada(novo): continue
                if np.linalg.norm(PO2 - novo, axis=1).min() < 0.6 if (PO2 := np.array([postes[q]["o"][[0, 2]] for q in chaves if q != k and np.linalg.norm(postes[q]["o"][[0, 2]] - o2) < 4])).size else False: continue
                best = novo; break
            if best is not None: break
        if best is None: pend.append(dict(poste=v["nome"], cena=v["cena"], faixa=round(dc, 2))); continue
        dd = np.array([best[0] - o2[0], 0, best[1] - o2[1]])
        ja = [m for m in movE if m["poste"] == v["nome"] and m["cena"] == v["cena"]]
        if ja: ja[0]["para"] = (v["o"] + dd).round(3).tolist(); ja[0]["desl"] = round(float(np.linalg.norm(np.array(ja[0]["para"]) - np.array(ja[0]["de"]))), 3)
        else: movE.append(dict(tipo="E_afastar_luz", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=(v["o"] + dd).round(3).tolist(), desl=round(float(np.linalg.norm(dd)), 3), faixa_antes=round(dc, 2), faixa_depois=round(dist_faixa(best), 2)))
        mover(v, dd); acoes["E_afastar"] += 1; mud += 1
    montar()
    print("rodada", it, "mudanças", mud, dict(acoes));
    if mud == 0: break
cab2 = atual()
depois = medir_pontas(cab2)
# colados depois: cabo a < 0,6 m de poste com rede sem tocar a fixação, ou a < 0,8 m de poste de luz
presos_de = collections.defaultdict(set)
for r in depois:
    if r["d"] < 3.0: presos_de[r["ci"]].add(r["poste"])
com_rede = set(p for v in presos_de.values() for p in v); pd = []
for ci, c in enumerate(cab2):
    W = c["W"][:: max(1, len(c["W"]) // 400)]; vistos = set()
    for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], 0.8)):
        for j in lst:
            k = chaves[j]
            if k in presos_de[ci] or k in vistos: continue
            v = postes[k]; y0 = v["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in v["partes"])
            if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
            d = float(np.linalg.norm(W[kk, [0, 2]] - v["o"][[0, 2]]))
            if k in com_rede and (d >= 0.6 or toca_fixacao(k, c["W"]) <= 0.06): continue
            vistos.add(k); pd.append((c["rf"], c["nome"], k, round(d, 2)))
def resumo(rs, fam):
    d = np.array([r["d"] for r in rs if familia(cabos[r["ci"]]["rf"]) == fam])
    return dict(pontas=int(len(d)), p50=round(float(np.median(d)), 3), max=round(float(d.max()), 3), acima_5cm=int((d > 0.05).sum()), acima_30cm=int((d > 0.3).sum()))
plano = dict(movimentos=movs + movE, pendentes=pend,
             deformacoes=[dict(cabo=cabos[ci]["nome"], raiz=cabos[ci]["rf"], cena=cabos[ci]["cena"], cam=cabos[ci]["cam"], a=cabos[ci]["a"].round(3).tolist(), b=cabos[ci]["b"].round(3).tolist(), o12g=cabos[ci]["o12g"],
                               ctrl=[[float(s), [round(float(x), 4) for x in ctrl[ci][s]]] for s in sorted(ctrl[ci])]) for ci in range(len(cabos)) if ctrl[ci]],
             o12g_cabos=sorted(O12G_CABOS))
json.dump(plano, open("plano.json", "w"), indent=0)
rel = dict(antes={f: resumo(antes_real, f) for f in ("RE", "LajeNova", "Vila")}, depois={f: resumo(depois, f) for f in ("RE", "LajeNova", "Vila")},
           colados_antes=len(set((p["ci"], p["poste"]) for p in passa_antes)), acoes=dict(acoes), pendentes=len(pend), colados_depois=len(pd),
           postes_A_comcaixa=sum(1 for m in movs if m["tipo"] == "A_comcaixa"), postes_B_o12g=sum(1 for m in movs if m["tipo"] == "B_o12g_volta"), postes_E_luz=len(movE),
           cabos_deformados=sum(1 for x in ctrl if x))
json.dump(dict(rel, colados_depois_lista=pd, pendentes_lista=pend), open("plano_resumo.json", "w"), indent=1, default=str)
print(json.dumps(rel, indent=1)); print("pendentes:", pend); print("colados depois:", pd)
