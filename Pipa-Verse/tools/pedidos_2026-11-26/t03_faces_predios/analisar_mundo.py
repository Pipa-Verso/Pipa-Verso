# Passo 3: prédios e casas no espaço do mundo (.asset + .glb), só o que desenha de perto (LOD 0 ou sem LODGroup),
# só faces voltadas para cima (normal.y > 0,9). Grava resumo leve (res_mundo.json) com o triângulo local de cada par.
import numpy as np, os, re, json, sys
from collections import defaultdict
import mundo, malha_asset, glb, duplicadas, lods
ASSETS = mundo.ASSETS
itens, _ = mundo.montar()
lodmap, grupos = lods.ler()
DENTRO = re.compile(r"(?i)casa|predio|pr[eé]dio|laje|telhad|cobert|fachada|shop|loja|hall|galpao|barbearia|escada|mureta|frentepedra|frentespedra|/capa|corpo|torre|lp_|oficina|mecanica|loterica|quiosque|vestiario|pavilhao|apoio")
FORA = re.compile(r"(?i)/(chao|rua|calcad|terreno|agua|lago|fita|grama|asfalto|faixa|arvore|palmeira|pedra_fundo|seixo|elodea|floresta)|colis")
glbcache = {}
CAMS = {i["caminho"] for i in itens}
def malha_glb(rel, caminho):
    """GameObject do glTFast -> triângulos: nó (todas as primitivas, ou só a 0 se as outras viraram filhos <malha>_k),
    filho <malha>_k -> primitiva k, ou nome da malha."""
    if rel not in glbcache:
        porNo, porMalha = {}, {}
        for p in glb.triangulos(os.path.join(ASSETS, rel)):
            porNo.setdefault(p["no"], []).append(p); porMalha.setdefault(p["malha"], []).append(p)
        glbcache[rel] = (porNo, porMalha)
    porNo, porMalha = glbcache[rel]; nome = caminho.rsplit("/", 1)[1]
    m = re.match(r"^(.*)_(\d+)$", nome)
    if m and m.group(1) in porMalha:
        ps = [p for p in porMalha[m.group(1)] if p["prim"] == int(m.group(2))]
        if ps: return [p["local"] for p in ps[:1]], [(p["malha_i"], p["prim"]) for p in ps[:1]]
    ps = porNo.get(nome) or porMalha.get(nome)
    if not ps:   # nome com prefixo posto por script (ex.: Casa_G131_ + Telha_Beiral13.001)
        suf = [n for n in porNo if nome.endswith("_" + n)]
        if len(suf) == 1: ps = porNo[suf[0]]
    if not ps: return None, None
    filhos = any(c.startswith(caminho + "/" + ps[0]["malha"] + "_") for c in CAMS) if ps[0]["nprim"] > 1 else False
    if filhos: ps = [p for p in ps if p["prim"] == 0]
    ps = ps[:ps[0]["nprim"]]
    return [p["local"] for p in ps], [(p["malha_i"], p["prim"]) for p in ps]
T = []; D = []; SUB = []; LOC = []; info = []; semglb = 0; lod1 = 0
for it in itens:
    lv = lodmap.get(it["mr"])
    if lv and min(k for _, k in lv) > 0: lod1 += 1; continue
    if FORA.search(it["caminho"]) or not DENTRO.search(it["caminho"]): continue
    ext = os.path.splitext(it["arquivo"])[1]
    if ext == ".asset":
        m = malha_asset.ler(os.path.join(ASSETS, it["arquivo"]), it["mesh_fid"])
        if m is None: continue
        subs = [m["pos"][t] if len(t) else np.zeros((0, 3, 3)) for t in m["subs"]]; nome = m["nome"]
    elif ext == ".glb":
        nome = it["caminho"].rsplit("/", 1)[1]
        subs, prims = malha_glb(it["arquivo"], it["caminho"])
        if subs is None: semglb += 1; continue
    else: continue
    M = it["M"]; det = np.linalg.det(M[:3, :3]); k = len(info)
    for si, t in enumerate(subs):
        if not len(t): continue
        w = (np.c_[t.reshape(-1, 3), np.ones(t.size // 3)] @ M.T)[:, :3].reshape(-1, 3, 3)
        if det < 0: w = w[:, ::-1]
        n = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(n, axis=1)
        ok = np.where((a > 2e-4) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12)))[0]
        if not len(ok): continue
        T.append(w[ok].astype(np.float64)); D.append(np.full(len(ok), k)); SUB.append(np.full(len(ok), si)); LOC.append(ok)
    info.append(dict(prims=prims if ext == ".glb" else None, caminho=it["caminho"], arquivo=it["arquivo"], mesh=nome, fid=it["mesh_fid"], go=it["go"], mf=it["mf"], mr=it["mr"], mats=[mundo.G.get(g, "?").rsplit("/", 1)[-1] for f, g, t in it["mats"]]))
T = np.concatenate(T); D = np.concatenate(D); SUB = np.concatenate(SUB); LOC = np.concatenate(LOC)
print("faces para cima:", len(T), "objetos:", len(info), "glb sem nó:", semglb, "LOD1+ pulados:", lod1, flush=True)
pares, nn, ar = duplicadas.achar(T, D, area_min=1e-4)
print("pares:", len(pares), flush=True)
out = [dict(a=int(D[i]), sa=int(SUB[i]), ta=int(LOC[i]), b=int(D[j]), sb=int(SUB[j]), tb=int(LOC[j]), area=round(x, 4),
            areaA=round(float(ar[i]), 4), areaB=round(float(ar[j]), 4), y=round(float(T[i][:, 1].mean()), 3),
            xz=[round(float(T[i][:, 0].mean()), 2), round(float(T[i][:, 2].mean()), 2)]) for i, j, x in pares]
json.dump(dict(info=info, pares=out), open("res_mundo.json", "w", encoding="utf-8"), ensure_ascii=False)
