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
mover_AB(); montar()
antes = medir_pontas(cabos)
ctrl = collections.defaultdict(dict)
for r in antes:
    if 0.05 < r["d"] < 3.0: ctrl[r["ci"]][r["s"]] = r["q"] - r["e"]
com_rede = set(r["poste"] for r in antes if r["d"] < 3.0)
# ---------- D/E: cabo colado em poste em que não está preso
def colados(cs, raio=0.8):
    out = []
    for ci, c in enumerate(cs):
        W = c["W"][:: max(1, len(c["W"]) // 400)]
        presos = set(r["poste"] for r in antes if r["ci"] == ci and r["d"] < 3.0)
        melhor = {}
        for kk, lst in enumerate(kdp.query_ball_point(W[:, [0, 2]], raio)):
            for j in lst:
                k = chaves[j]
                if k in presos: continue
                y0 = postes[k]["o"][1]; ytop = max(P[:, 1].max() for _, P, _ in postes[k]["partes"])
                if not (y0 + 0.5 < W[kk, 1] < ytop + 0.3): continue
                d = float(np.linalg.norm(W[kk, [0, 2]] - postes[k]["o"][[0, 2]]))
                if k not in melhor or d < melhor[k][0]: melhor[k] = (d, W[kk])
        for k, (d, p) in melhor.items(): out.append(dict(ci=ci, poste=k, d=d, p=p))
    return out
passa = colados(cabos)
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
movE, pend, acoes = [], [], collections.Counter()
for pz in sorted(passa, key=lambda p: p["d"]):
    c = cabos[pz["ci"]]; k = pz["poste"]; v = postes[k]
    if k in com_rede:   # D
        s = float(np.clip(s_de(c, pz["p"]), 0.03, 0.97)); q, d = fixacao(k, pz["p"])
        if q is not None: ctrl[pz["ci"]][round(s, 4)] = q - pz["p"]; acoes["D_prender"] += 1
        continue
    if any(m["poste"] == v["nome"] and m["cena"] == v["cena"] for m in movE): acoes["E_ja_movido"] += 1; continue
    u = eixo(c); n = np.array([-u[2], u[0]]); o2 = v["o"][[0, 2]]
    lado = np.sign(np.dot(o2 - pz["p"][[0, 2]], n)) or 1.0
    dc = dist_faixa(o2); feito = None
    for sinal, m in ((lado, 0.85 - pz["d"]), (-lado, pz["d"] + 0.85)):
        novo = o2 + n * sinal * m; df = dist_faixa(novo)
        if (df >= 2.3 or df >= dc - 0.01) and not em_predio(novo, v["o"][1]): feito = novo; break
    if feito is None: pend.append(dict(poste=v["nome"], cena=v["cena"], cabo=c["rf"], d=round(pz["d"], 2), faixa=round(dc, 2))); continue
    dd = np.array([feito[0] - o2[0], 0, feito[1] - o2[1]])
    movE.append(dict(tipo="E_afastar_luz", poste=v["nome"], cena=v["cena"], cam=v.get("cam"), de=v["o"].round(3).tolist(), para=(v["o"] + dd).round(3).tolist(), desl=round(float(np.linalg.norm(dd)), 3), cabo=c["rf"], faixa_antes=round(dc, 2), faixa_depois=round(dist_faixa(feito), 2)))
    mover(v, dd); acoes["E_afastar"] += 1
montar()
# ---------- simular o depois
def deformar(c, cc):
    if not cc: return c["W"]
    ss = sorted(cc); xs = list(ss); vs = [cc[s] for s in ss]
    if xs[0] > 0.0: xs = [0.0] + xs; vs = [np.zeros(3)] + vs
    if xs[-1] < 1.0: xs = xs + [1.0]; vs = vs + [np.zeros(3)]
    s = np.clip(s_de(c, c["W"]), 0, 1)
    return c["W"] + np.stack([np.interp(s, xs, [v[i] for v in vs]) for i in range(3)], 1)
cab2 = []
for ci, c in enumerate(cabos):
    W2 = deformar(c, ctrl.get(ci)); a, b, L = pontas(W2); cab2.append(dict(c, W=W2, a=a, b=b))
depois = medir_pontas(cab2)
# colados depois: ponto preso no meio conta como preso (D)
pd = []
for p in colados(cab2, 0.8):
    q, d = fixacao(p["poste"], p["p"])
    if p["poste"] in com_rede and d < 0.06: continue
    pd.append(p)
def resumo(rs, fam):
    d = np.array([r["d"] for r in rs if familia(cabos[r["ci"]]["rf"]) == fam])
    return dict(pontas=int(len(d)), p50=round(float(np.median(d)), 3), max=round(float(d.max()), 3), acima_5cm=int((d > 0.05).sum()), acima_30cm=int((d > 0.3).sum()))
plano = dict(movimentos=movs + movE, pendentes=pend,
             deformacoes=[dict(cabo=cabos[ci]["nome"], raiz=cabos[ci]["rf"], cena=cabos[ci]["cena"], cam=cabos[ci]["cam"], a=cabos[ci]["a"].round(3).tolist(), b=cabos[ci]["b"].round(3).tolist(), o12g=cabos[ci]["o12g"],
                               ctrl=[[float(s), [round(float(x), 4) for x in ctrl[ci][s]]] for s in sorted(ctrl[ci])]) for ci in ctrl if ctrl[ci]],
             o12g_cabos=sorted(O12G_CABOS))
json.dump(plano, open("plano.json", "w"), indent=0)
rel = dict(antes={f: resumo(antes_real, f) for f in ("RE", "LajeNova", "Vila")}, depois={f: resumo(depois, f) for f in ("RE", "LajeNova", "Vila")},
           colados_antes=len(passa), acoes=dict(acoes), pendentes=len(pend), colados_depois=len(pd),
           postes_A_comcaixa=sum(1 for m in movs if m["tipo"] == "A_comcaixa"), postes_B_o12g=sum(1 for m in movs if m["tipo"] == "B_o12g_volta"), postes_E_luz=len(movE),
           cabos_deformados=sum(1 for ci in ctrl if ctrl[ci]))
json.dump(rel, open("plano_resumo.json", "w"), indent=1); print(json.dumps(rel, indent=1)); print("pendentes:", pend)
print("colados depois:", [(cab2[p["ci"]]["rf"], p["poste"], round(p["d"], 2)) for p in pd][:20])
