# Passo 4a (T03): plano de corte das malhas .asset no espaço do MUNDO (res_mundo.json -> plano_asset.json).
# Cada face voltada para cima envolvida num par perde a área coberta por faces de prioridade maior (corte.py).
# Prioridade (fica a de cima na lista): material/objeto de laje, telhado ou cobertura > piso > ponte/passarela/patamar > corpo > escada
# > outros > paredes/tijolo/pedras/alvenaria/pilar (tampas). Empate: objeto, submalha e triângulo de índice menor ficam.
# Faces de .glb entram só como COBERTURA aqui (o .glb é cortado no espaço do arquivo, plano_glb.py).
import json, re, os, numpy as np
from collections import defaultdict
import mundo, malha_asset, glb, corte
ASSETS = mundo.ASSETS
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]
# fora do pedido (não são prédio/casa): canteiros, postes, fios, vasos, rua, barracas, mobiliário, árvores, ramais; e o piso térreo do Hall (y < 1 m)
EXCLUIR = re.compile(r"Canteiro|Jardineira|Poste|/Fios_|/Vaso_|/Vila_Rua/|/Vila_Rua$|Barraca|Mobiliario|Arvore|Ramal_")
def excluir(k, y): return bool(EXCLUIR.search(info[k]["caminho"])) or ("Hall_da_Fama" in info[k]["caminho"] and y < 1.0)
it_by = {i["go"]: i for i in mundo.montar()[0]}
geo = {}
glbc = {}
def carregar(k):
    """-> (lista por sub de (tris_mundo (n,3,3), idx_local (n,3) ou None)), nome de cada sub para prioridade"""
    if k in geo: return geo[k]
    i = info[k]; M = it_by[i["go"]]["M"]; det = np.linalg.det(M[:3, :3])
    out = []
    if i["arquivo"].endswith(".asset"):
        m = malha_asset.ler(os.path.join(ASSETS, i["arquivo"]), i["fid"])
        for t in m["subs"]:
            if not len(t): out.append((np.zeros((0, 3, 3)), t)); continue
            w = (np.c_[m["pos"], np.ones(len(m["pos"]))] @ M.T)[:, :3][t]
            out.append((w, t))
    else:
        if i["arquivo"] not in glbc:
            glbc[i["arquivo"]] = {(p["malha_i"], p["prim"]): p["local"] for p in glb.triangulos(os.path.join(ASSETS, i["arquivo"]))}
        for mi, pr in i["prims"]:
            t = glbc[i["arquivo"]][(mi, pr)]
            w = (np.c_[t.reshape(-1, 3), np.ones(t.size // 3)] @ M.T)[:, :3].reshape(-1, 3, 3)
            out.append((w, None))
    if det < 0: out = [(w[:, ::-1], (t[:, ::-1] if t is not None and len(t) else t)) for w, t in out]
    geo[k] = out
    return out
def prio(k, s):
    i = info[k]; nome = i["caminho"].rsplit("/", 1)[1] + " " + i["mesh"]
    mat = i["mats"][s] if i.get("mats") and s < len(i["mats"]) else ""
    pm = corte.prio_mat(mat)
    return pm if pm else corte.prio_nome(nome)
parceiros = defaultdict(set); envolvidas = set()
for p in r["pares"]:
    parceiros[p["a"]].add(p["b"]); parceiros[p["b"]].add(p["a"])
    envolvidas.add((p["a"], p["sa"], p["ta"])); envolvidas.add((p["b"], p["sb"], p["tb"]))
# índice global de faces para cima dos objetos envolvidos
F = []; K = []; ID = []; pos_de = {}
objs = sorted(set(k for k, _, _ in envolvidas) | set(j for k, _, _ in envolvidas for j in parceiros[k]))
for k in objs:
    for s, (w, t) in enumerate(carregar(k)):
        if not len(w): continue
        n = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(n, axis=1)
        ok = np.where((a > 2e-4) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12)))[0]
        pr = prio(k, s)
        for tt in ok:
            pos_de[(k, s, int(tt))] = len(F); F.append(w[tt]); K.append((pr, -k, -s, -int(tt))); ID.append((k, s, int(tt)))
F = np.array(F)
lo = F[:, :, [0, 2]].min(1); hi = F[:, :, [0, 2]].max(1)
por_obj = defaultdict(list)
for gi, (k, s, t) in enumerate(ID): por_obj[k].append(gi)
ALTURA = 2.39   # m acima da base (menor y do objeto e dos parceiros): abaixo disso não é laje/telhado (lajes da Vila: 2,4–3,2 m)
def base(k):
    ys = [w[:, :, 1].min() for j in ({k} | parceiros[k]) for w, t in carregar(j) if len(w)]
    return min(ys)
bases = {}
alvos = []; excl = 0.0
for (k, s, t) in sorted(envolvidas):
    if not info[k]["arquivo"].endswith(".asset"): continue
    gi = pos_de.get((k, s, t))
    if gi is None: continue
    if k not in bases: bases[k] = base(k)
    if excluir(k, F[gi][:, 1].mean()) or F[gi][:, 1].mean() < bases[k] + ALTURA: excl += 1; continue
    cand = np.array([g for j in ({k} | parceiros[k]) for g in por_obj[j]])
    cand = cand[(lo[cand] <= hi[gi] + 1e-3).all(1) & (hi[cand] >= lo[gi] - 1e-3).all(1)]
    alvos.append((gi, cand.tolist()))
res = corte.cortar(F, K, alvos)
# monta o plano por (arquivo, fid, objeto)
plano = defaultdict(lambda: dict(sai=[], troca={}))
for gi, v in res.items():
    k, s, t = ID[gi]; i = info[k]
    chave = f"{i['arquivo']}|{i['fid']}|{k}"
    pl = plano[chave]; pl.update(arquivo=i["arquivo"], fid=i["fid"], obj=k, caminho=i["caminho"], mf=i["mf"], go=i["go"])
    if v is None: pl["sai"].append([s, t])
    else:
        vv = [int(x) for x in carregar(k)[s][1][t]]   # índices locais na MESMA ordem dos pesos (já invertida se det<0)
        pl["troca"][f"{s},{t}"] = dict(v=vv, tris=[[list(map(float, b)) for b in tri] for tri in v])
json.dump(dict(plano=plano), open("plano_asset.json", "w", encoding="utf-8"))
ns = sum(len(p["sai"]) for p in plano.values()); nt = sum(len(p["troca"]) for p in plano.values())
print(f"alvos {len(alvos)}; faces que saem inteiras {ns}; faces recortadas {nt}; objetos {len(plano)}; faces fora do pedido {excl:.0f}")
