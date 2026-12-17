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
_ativo = {o["raiz_poste"] + "@" + o["cena"]: o["ativo"] for o in objs if o["raiz_poste"] and o["nome"] == o["raiz_poste"]}
postes = {k: v for k, v in postes.items() if _ativo.get(k, True)}   # poste desligado não segura cabo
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
    if False and rf in O12G_CABOS:
        c = [x for x in orig_cabo[rf] if len(x) == len(W)]
        if c: W = c[0]
    a, b, L = pontas(W)
    if L < 1.5: continue
    if rf.startswith("Ramal") and max(a[1], b[1]) < 5.0: continue
    if not o["ativo"]: continue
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

# ---------- censo DEPOIS (sem mover nada): pontas x fixação e cabos colados em poste sem estar presos
import sys
rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
def toca_fixacao(k, W):
    if k in fxd: return float(cKDTree(W).query(fxd[k])[0].min())
    sub = W[np.linalg.norm(W[:, [0, 2]] - postes[k]["o"][[0, 2]], axis=1) < 2.0]
    if not len(sub): return 9e9
    return min(fixacao(k, p)[1] for p in sub[:: max(1, len(sub) // 40)])
presos_de = collections.defaultdict(set)
for r in antes_real:
    if r["d"] < 3.0: presos_de[r["ci"]].add(r["poste"])
com_rede = set(p for v in presos_de.values() for p in v); pd = []
for ci, c in enumerate(cabos):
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
def resumo(fam):
    d = np.array([r["d"] for r in antes_real if familia(cabos[r["ci"]]["rf"]) == fam])
    return dict(pontas=int(len(d)), p50=round(float(np.median(d)), 3), max=round(float(d.max()), 3), acima_5cm=int((d > 0.05).sum()), acima_30cm=int((d > 0.3).sum()))
piores = sorted(antes_real, key=lambda r: -r["d"])[:15]
rel = dict(pontas={f: resumo(f) for f in ("RE", "LajeNova", "Vila")}, colados=len(pd), colados_lista=pd,
           piores=[(cabos[r["ci"]]["rf"], cabos[r["ci"]]["nome"], cabos[r["ci"]]["cena"], round(r["d"], 3), r["poste"]) for r in piores],
           por_cena=dict(collections.Counter(cabos[r["ci"]]["cena"] for r in antes_real if r["d"] > 0.05)))
json.dump(rel, open(sys.argv[1] if len(sys.argv) > 1 else "censo_depois.json", "w"), indent=1, default=str)
print(json.dumps({k: v for k, v in rel.items() if k != "colados_lista"}, indent=1, default=str)); print("colados:", pd[:20])
