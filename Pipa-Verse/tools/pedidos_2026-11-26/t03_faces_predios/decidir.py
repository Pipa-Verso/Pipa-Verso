# Passo 4: para cada face envolvida num par (res_mundo.json), mede se ela está TODA coberta por faces de outra fonte
# (outro objeto, ou outra submalha / outros triângulos da mesma malha), por amostragem em 1 cm. Decide o que sai:
#  - sai a face 100% coberta (a cobertura continua lá: não abre buraco);
#  - se as duas se cobrem (iguais), sai a de menor prioridade (fica a laje/telhado/piso do modelo);
#  - escopo: só prédios e casas (telhado/laje/cobertura e escadas da laje), ver ESCOPO.
import json, re, os, numpy as np
from collections import defaultdict
import mundo, malha_asset, glb
ASSETS = mundo.ASSETS
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]
ESCOPO = re.compile(r"/Bairro_Vila/Vila_Casas/|/Bairro_LajeNova/(Predio_|Ponte|Passarela|Escada|Patamar|Laje_Principal)|/Vila_Mapa_EscadasLaje/|/CasasNovas/")
FORA_ESC = re.compile(r"Guarda_corpos")
def prio(nome):  # maior = fica
    n = nome.lower()
    for k, v in (("laje", 9), ("telhad", 9), ("piso", 8), ("ponte", 7), ("passarela", 7), ("patamar", 7), ("corpo", 6), ("escada", 5)):
        if k in n: return v
    for k in ("paredes", "tijolo", "pedras", "alvenaria"):
        if k in n: return 1
    return 3
geo = {}
glbc = {}
it_by = {(i["go"]): i for i in mundo.montar()[0]}
def tris(k):
    if k in geo: return geo[k]
    i = info[k]; it = it_by[i["go"]]; M = it["M"]
    if i["arquivo"].endswith(".asset"):
        m = malha_asset.ler(os.path.join(ASSETS, i["arquivo"]), i["fid"]); subs = [m["pos"][t] if len(t) else np.zeros((0, 3, 3)) for t in m["subs"]]
    else:
        if i["arquivo"] not in glbc:
            glbc[i["arquivo"]] = {}
            for p in glb.triangulos(os.path.join(ASSETS, i["arquivo"])): glbc[i["arquivo"]].setdefault(p["no"], []).append(p["local"])
        subs = glbc[i["arquivo"]][i["mesh"]]
    out = []
    for t in subs:
        w = (np.c_[t.reshape(-1, 3), np.ones(t.size // 3)] @ M.T)[:, :3].reshape(-1, 3, 3) if len(t) else np.zeros((0, 3, 3))
        out.append(w)
    geo[k] = out; return out
def amostras(t, n=12):
    pts = [t[0], t[1], t[2], (t[0]+t[1])/2, (t[1]+t[2])/2, (t[0]+t[2])/2]
    for a in range(1, n):
        for b in range(1, n - a):
            c = n - a - b
            pts.append((a*t[0] + b*t[1] + c*t[2]) / n)
    p = np.array(pts); cen = t.mean(0)
    return cen + (p - cen) * 0.999   # 0,1% para dentro (aresta comum não conta)
def dentro(p2, tri2, tol=0.005):
    a, b, c = tri2[:, 0], tri2[:, 1], tri2[:, 2]
    def lado(u, v, p): return (v[:, None, 0]-u[:, None, 0])*(p[None, :, 1]-u[:, None, 1]) - (v[:, None, 1]-u[:, None, 1])*(p[None, :, 0]-u[:, None, 0])
    d1, d2, d3 = lado(a, b, p2), lado(b, c, p2), lado(c, a, p2)
    # tolerância em distância: normaliza pela aresta
    def L(u, v): return np.linalg.norm(v - u, axis=1)[:, None]
    d1, d2, d3 = d1 / L(a, b), d2 / L(b, c), d3 / L(c, a)
    pos = (d1 >= -tol) & (d2 >= -tol) & (d3 >= -tol); neg = (d1 <= tol) & (d2 <= tol) & (d3 <= tol)
    return (pos | neg).any(0)
# agrupa faces por (objeto, sub, tri) e as fontes que as tocam
toca = defaultdict(set)
for p in r["pares"]:
    A = (p["a"], p["sa"], p["ta"]); B = (p["b"], p["sb"], p["tb"])
    toca[A].add(B); toca[B].add(A)
def fonte(F, G):  # chave da "fonte cobridora": outro objeto, ou mesma malha
    return ("obj", G[0]) if G[0] != F[0] else ("mesma", G[0])
cobre = {}   # F -> conjunto de fontes que o cobrem 100%
for F, Gs in toca.items():
    if not (ESCOPO.search(info[F[0]]["caminho"])) or FORA_ESC.search(info[F[0]]["caminho"]): continue
    tF = tris(F[0])[F[1]][F[2]]
    n = np.cross(tF[1]-tF[0], tF[2]-tF[0]); n /= np.linalg.norm(n)
    # base 2D no plano da face
    u = np.cross(n, [0, 0, 1.0]) if abs(n[2]) < 0.9 else np.cross(n, [1.0, 0, 0]); u /= np.linalg.norm(u); v = np.cross(n, u)
    S = amostras(tF); S2 = np.c_[S @ u, S @ v]
    por = defaultdict(list)
    for G in Gs: por[fonte(F, G)].append(G)
    res = []
    for fk, lst in por.items():
        # todos os triângulos da fonte que estão no mesmo plano (não só os do par: a cobertura pode vir de vizinhos)
        if fk[0] == "obj": cand = np.concatenate([t for t in tris(fk[1]) if len(t)])
        else: cand = np.concatenate([t for si, t in enumerate(tris(F[0])) if len(t)])
        c = cand.mean(1); dist = np.abs((c - tF[0]) @ n)
        nn = np.cross(cand[:, 1]-cand[:, 0], cand[:, 2]-cand[:, 0]); nl = np.linalg.norm(nn, axis=1); ok = nl > 1e-10
        cosn = np.zeros(len(cand)); cosn[ok] = (nn[ok] @ n) / nl[ok]
        sel = (dist < 0.012) & (cosn > 0.98)
        if fk[0] == "mesma":
            # exclui a própria face
            off = sum(len(t) for t in tris(F[0])[:F[1]]) + F[2]; sel[off] = False
        C = cand[sel]
        if not len(C): continue
        C2 = np.stack([C @ u, C @ v], -1)
        if dentro(S2, C2).all(): res.append(fk)
    if res: cobre[F] = res
# decisão
sai = set()
for F, fks in cobre.items():
    for fk in fks:
        if fk[0] == "obj":
            o2 = fk[1]
            # o outro também está todo coberto por este objeto? então é igual: decide por prioridade
            outros = [G for G in toca[F] if G[0] == o2]
            mutuo = any(G in cobre and ("obj", F[0]) in cobre[G] for G in outros)
            pf, po = prio(info[F[0]]["mesh"] + info[F[0]]["caminho"].rsplit("/", 1)[1]), prio(info[o2]["mesh"] + info[o2]["caminho"].rsplit("/", 1)[1])
            if not mutuo or pf < po or (pf == po and F[0] > o2): sai.add(F); break
        else:
            outros = [G for G in toca[F] if G[0] == F[0]]
            mutuo = [G for G in outros if G in cobre and ("mesma", F[0]) in cobre[G]]
            if not mutuo or all((G[1], G[2]) < (F[1], F[2]) for G in mutuo if G not in sai) : sai.add(F); break
# não tirar as duas de um par igual na mesma malha
por_obj = defaultdict(list)
for F in sorted(sai): por_obj[F[0]].append([F[1], F[2]])
naocob = defaultdict(int)
for F in toca:
    if ESCOPO.search(info[F[0]]["caminho"]) and F not in cobre and not FORA_ESC.search(info[F[0]]["caminho"]): naocob[F[0]] += 1
out = dict(sai={str(k): dict(caminho=info[k]["caminho"], arquivo=info[k]["arquivo"], mesh=info[k]["mesh"], fid=info[k]["fid"], faces=v) for k, v in por_obj.items()},
           parcial={info[k]["caminho"]: n for k, n in naocob.items()})
json.dump(out, open("decisao.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("objetos com faces a tirar:", len(por_obj), "faces:", sum(len(v) for v in por_obj.values()))
print("faces envolvidas NÃO cobertas 100% (ficam):", sum(naocob.values()), "em", len(naocob), "objetos")
