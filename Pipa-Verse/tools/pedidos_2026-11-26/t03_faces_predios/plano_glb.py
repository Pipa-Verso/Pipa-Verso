# Passo 4b (T03): plano de corte dos .glb usados na cena, no espaço do ARQUIVO (todas as peças juntas, como cada casa é instanciada;
# vale para todas as instâncias). Mesma regra do corte.py. Saída plano_glb.json: arquivo -> "malha,prim" -> {sai, troca}.
import json, os, sys, numpy as np
from collections import defaultdict
import glb, duplicadas, corte
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
lista = [l.split(" ", 1)[1].strip() for l in open("glbs_usados.txt", encoding="utf-8") if l.strip().endswith(".glb")]
ALTURA = 2.39   # m acima da base da casa/prédio: abaixo disso não é laje/telhado (lajes da Vila: 2,4–3,2 m)
REND = json.load(open("glb_renderizados.json", encoding="utf-8"))
plano = {}; conflitos = []; resumo = []
for rel in lista:
    js, _ = glb.ler(os.path.join(ASSETS, rel))
    pecas = [p for p in glb.triangulos(os.path.join(ASSETS, rel)) if f"{p['malha_i']},{p['prim']}" in set(REND.get(rel, []))]
    if not pecas: continue   # só o que a cena desenha (nós _COL e afins ficam de fora)
    F = []; K = []; ID = []
    for pi, p in enumerate(pecas):
        M = p["M"]; P = (np.c_[p["pos"], np.ones(len(p["pos"]))] @ M.T)[:, :3]
        idx = p["idx"] if np.linalg.det(M[:3, :3]) > 0 else p["idx"][:, ::-1]
        w = P[idx]
        mat = p["material"]; pr = corte.prio_mat(mat) or corte.prio_nome(p["no"] + " " + p["malha"])
        for t in range(len(w)):
            F.append(w[t]); K.append((pr, -pi, -t)); ID.append((pi, t, idx[t]))
    F = np.array(F)
    tam = np.ptp(F.reshape(-1, 3), axis=0).max(); esc = 1.0 if tam < 300 else tam / 30.0
    D = np.array([i[0] for i in ID])
    pares, nn, ar = duplicadas.achar(F, D * 0, tol_d=0.012 * esc, celula=2.0 * esc, area_min=1e-4 * esc * esc)
    # D*0: pares também dentro da mesma peça (a função não distingue); vizinhos por par
    viz = defaultdict(set)
    for i, j, a in pares: viz[i].add(j); viz[j].add(i)
    if not viz: continue
    lo = F[:, :, [0, 2]].min(1); hi = F[:, :, [0, 2]].max(1)
    up = np.where((np.cross(F[:, 1] - F[:, 0], F[:, 2] - F[:, 0])[:, 1]) > 0)[0]
    alvos = []
    base = F[:, :, 1].min()
    for i in viz:
        if F[i][:, 1].mean() < base + ALTURA * esc: continue   # só o que está "em cima" (laje/telhado: >= 2,4 m da base)
        cand = up[(lo[up] <= hi[i] + 1e-3 * esc).all(1) & (hi[up] >= lo[i] - 1e-3 * esc).all(1)]
        alvos.append((i, cand.tolist()))
    corte.TOL_D = 0.012 * esc; corte.A_MIN = 1e-7 * esc * esc
    res = corte.cortar(F, K, alvos)
    corte.TOL_D = 0.012; corte.A_MIN = 1e-7
    if not res: continue
    pornó = defaultdict(lambda: dict(sai=[], troca={}))
    for i, v in res.items():
        pi, t, vv = ID[i]; e = pornó[pi]
        if v is None: e["sai"].append(int(t))
        else: e["troca"][str(t)] = dict(v=[int(x) for x in vv], tris=[[[round(x, 9) for x in b] for b in tri] for tri in v])
    # malha usada por mais de um nó do arquivo: o corte tem de ser o MESMO em todos os nós (senão conflito)
    usos = defaultdict(list)
    for pi, p in enumerate(pecas): usos[f"{p['malha_i']},{p['prim']}"].append(pi)
    pf = {}
    for ch, pis in usos.items():
        eds = [json.dumps(dict(sai=sorted(pornó[pi]["sai"]), troca=pornó[pi]["troca"]), sort_keys=True) if pi in pornó else None for pi in pis]
        if all(e is None for e in eds): continue
        if len(set(eds)) > 1: conflitos.append((rel, ch, [pecas[pi]["no"] for pi in pis])); continue
        e = pornó[pis[0]]; pf[ch] = dict(no=pecas[pis[0]]["no"], sai=e["sai"], troca=e["troca"])
    if not pf: continue
    plano[rel] = pf
    ns = sum(len(e["sai"]) for e in pf.values()); nt = sum(len(e["troca"]) for e in pf.values())
    resumo.append(f"{rel}: {len(pares)} pares, {ns} faces saem, {nt} recortadas, {len(pf)} primitivas")
    print(resumo[-1], flush=True)
json.dump(dict(plano=plano, conflitos=conflitos), open("plano_glb.json", "w", encoding="utf-8"))
print("conflitos (malha repetida em vários nós):", conflitos)
