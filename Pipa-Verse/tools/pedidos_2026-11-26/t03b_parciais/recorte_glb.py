# Passo 4b: sobreposicoes que sobram DENTRO de um .glb (as duas faces no mesmo arquivo .glb: Vila_Casa2, Praca_Casa2_LP,
# Fachada_G131). O .glb e compartilhado por todas as casas do mesmo modelo, entao o recorte e feito NO ESPACO DO ARQUIVO
# (posicao relativa entre os nos e a mesma em toda instancia): vale igual para todas. Entra so no que aparece nos pares do mundo
# (pares_final_asset.json = depois do recorte das .asset), para nao mexer em no que nao desenha junto (LOD).
# Mesma regra do recorte.py: a de menor posto (prioridade do nome > area > nome/submalha/triangulo) e recortada pela de maior.
import os, sys, json, numpy as np, shapely
from collections import defaultdict
from shapely.geometry import Polygon
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI); sys.path.insert(0, os.path.join(AQUI, "..", "t03_faces_predios"))
import sobrepos, glb, glbw
from recorte import prio, SLIVER, ETAPA
PROJ = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"

def main():
    objs = json.load(open(os.path.join(AQUI, "objetos.json"), encoding="utf-8"))["objetos"]
    pares = json.load(open(os.path.join(AQUI, "pares_final_asset.json" if ETAPA == 1 else "pares_final_mm.json")))
    RAIZ = PROJ if ETAPA == 1 else os.path.join(AQUI, "final", "Assets")
    nos = defaultdict(set); mundo_area = defaultdict(float); inst = defaultdict(set)
    for p in pares:
        a, b = objs[p["a"]], objs[p["b"]]
        if a["arquivo"] == b["arquivo"] and a["arquivo"].endswith(".glb"):
            nos[a["arquivo"]].update([a["caminho"].rsplit("/", 1)[1], b["caminho"].rsplit("/", 1)[1]]); mundo_area[a["arquivo"]] += p["area"]
    for o in objs:
        if o["arquivo"] in nos: inst[o["arquivo"]].add(o["caminho"])   # 1 objeto por no por instancia
    plano = {}; rel = []; perdido = 0.0
    for arq in sorted(nos):
        G = glbw.Glb(os.path.join(RAIZ, arq)); lista = glb.triangulos(os.path.join(RAIZ, arq))
        T, D, S, L, nome_d = [], [], [], [], []
        cont = defaultdict(int)
        # nos que usam a MESMA malha glTF (ex.: Casa_G131_Janela_01 e _02): recorta uma vez so, pelo primeiro nome
        canon = {}; visto = {}
        for no, l in G.prims.items(): canon[no] = visto.setdefault(tuple(l), no)
        for p in lista:
            si = cont[p["no"]]; cont[p["no"]] += 1
            if p["no"] not in nos[arq] and canon.get(p["no"]) not in {canon.get(x) for x in nos[arq]}: continue
            if canon[p["no"]] != p["no"]: continue
            w = p["tris"]; n = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(n, axis=1)
            # p["tris"] = ordem glTF; o T03 numera pela ordem do glTFast (local), que e o mesmo triangulo k
            ok = np.where((a > (2e-4 if ETAPA == 1 else 2e-10)) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12)))[0]
            T.append(w[ok]); D.append(np.full(len(ok), len(nome_d))); S.append(np.full(len(ok), si)); L.append(ok); nome_d.append(p["no"])
        T = np.concatenate(T); D = np.concatenate(D); S = np.concatenate(S); L = np.concatenate(L)
        pf, _, ar = sobrepos.achar(T, D, area_min=1e-4, face_min=1e-4) if ETAPA == 1 else sobrepos.achar(T, D, area_min=1e-6, face_min=1e-10)
        chave = lambda i: (nome_d[D[i]], int(S[i]), int(L[i]))
        # + pares que so existem no MUNDO (instancia com escala: ficam coplanares la e nao no arquivo); mesma instancia
        idx_ch = {chave(i): i for i in range(len(T))}; ja = {(min(i, j), max(i, j)) for i, j, _ in pf}; extra = 0
        for p in pares:
            a, b = objs[p["a"]], objs[p["b"]]
            if not (a["arquivo"] == b["arquivo"] == arq and a["caminho"].rsplit("/", 1)[0] == b["caminho"].rsplit("/", 1)[0]): continue
            ka = (canon[a["caminho"].rsplit("/", 1)[1]], p["sa"], p["ta"]); kb = (canon[b["caminho"].rsplit("/", 1)[1]], p["sb"], p["tb"])
            if ka in idx_ch and kb in idx_ch:
                i, j = sorted((idx_ch[ka], idx_ch[kb]))
                if i != j and (i, j) not in ja: ja.add((i, j)); pf.append((i, j, p["area"])); extra += 1
        print(arq, "pares so no mundo acrescentados:", extra)
        posto = lambda i: (prio(nome_d[D[i]]), round(float(ar[i]), 6), nome_d[D[i]], int(S[i]), int(L[i]))
        corta = defaultdict(list)
        for i, j, x in pf:
            lo, hi = (i, j) if posto(i) < posto(j) else (j, i); corta[lo].append(hi)
        por_prim = defaultdict(lambda: dict(novos=[], tira=[], poe=[], vidx={}))
        for i, Gs in sorted(corta.items(), key=lambda x: chave(x[0])):
            no, si, k = chave(i); W = T[i]
            ids = G.tri_mundo(no, si, k)   # mesma ordem de T[i]
            n = np.cross(W[1] - W[0], W[2] - W[0]); n /= np.linalg.norm(n)
            u = np.cross(n, [0, 0, 1.0]) if abs(n[2]) < 0.9 else np.cross(n, [1.0, 0, 0]); u /= np.linalg.norm(u); v = np.cross(n, u)
            o0 = W.mean(0); P2 = lambda X: np.c_[(X - o0) @ u, (X - o0) @ v]
            f2 = P2(W); pol = Polygon(f2)
            resto = pol.difference(unary_union([Polygon(P2(T[g])).buffer(0) for g in Gs]))
            polys = [g for g in getattr(resto, "geoms", [resto]) if isinstance(g, Polygon) and not g.is_empty]
            bons = [g for g in polys if g.area >= SLIVER]; perdido += sum(g.area for g in polys if g.area < SLIVER)
            pp = por_prim[(no, si)]; pp["tira"].append(k)
            nvert = len(G.acc(G.prim(no, si)["attributes"]["POSITION"]))
            Ti = np.linalg.inv(np.array([[f2[0, 0] - f2[2, 0], f2[1, 0] - f2[2, 0]], [f2[0, 1] - f2[2, 1], f2[1, 1] - f2[2, 1]]]))
            nW = np.cross(W[1] - W[0], W[2] - W[0]); feitas = 0.0
            for g in bons:
                for t in shapely.constrained_delaunay_triangles(g).geoms:
                    if t.area < 1e-12: perdido += t.area; continue
                    c = np.array(t.exterior.coords)[:3]; vs = []; ws = []
                    for q in c:
                        l12 = Ti @ (q - f2[2]); w = np.clip([l12[0], l12[1], 1 - l12.sum()], 0, 1); w = w / w.sum(); ws.append(w)
                        j = int(np.argmax(w))
                        if w[j] > 1 - 1e-7: vs.append(int(ids[j])); continue
                        key = (k, round(float(q[0]), 7), round(float(q[1]), 7))
                        if key not in pp["vidx"]:
                            pp["vidx"][key] = nvert + len(pp["novos"]); pp["novos"].append([int(ids[0]), int(ids[1]), int(ids[2])] + [float(x) for x in w])
                        vs.append(pp["vidx"][key])
                    if len(set(vs)) < 3: perdido += t.area; continue
                    q3 = [w @ W for w in ws]
                    if np.dot(np.cross(q3[1] - q3[0], q3[2] - q3[0]), nW) < 0: vs = [vs[0], vs[2], vs[1]]
                    gl = vs[::-1] if G.espelho[no] else vs   # ordem glTF
                    pp["poe"].append(gl[::-1]); feitas += t.area   # guardado invertido (glbw.editar desinverte)
            rel.append(dict(arquivo=arq, no=no, sub=si, tri=k, area_antes=round(pol.area, 5), area_sobra=round(sum(g.area for g in bons), 5),
                            area_tris=round(feitas, 5), cobre=sorted({nome_d[D[g]] for g in Gs})))
        qt = defaultdict(int)
        for c in inst[arq]: qt[c.rsplit("/", 1)[1]] += 1
        plano[arq] = dict(instancias=max(qt.values()), area_mundo_todas_instancias=round(mundo_area[arq], 4),
                          pares_no_arquivo=len(pf), area_no_arquivo=round(sum(x for _, _, x in pf), 5),
                          prims={f"{no}|{si}": dict(novos_vertices=v["novos"], tira=sorted(v["tira"]), poe=v["poe"]) for (no, si), v in por_prim.items()})
    return plano, rel, perdido

if __name__ == "__main__":
    plano, rel, perdido = main()
    suf = "" if ETAPA == 1 else "2"
    json.dump(plano, open(os.path.join(AQUI, f"plano{suf}_glb.json"), "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(rel, open(os.path.join(AQUI, f"recorte{suf}_glb_relatorio.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    for a, p in plano.items():
        print(a, "instancias:", p["instancias"], "area no mundo (todas):", p["area_mundo_todas_instancias"], "| no arquivo:", p["pares_no_arquivo"], "pares",
              p["area_no_arquivo"], "m2 | prims:", len(p["prims"]), "tri -", sum(len(x["tira"]) for x in p["prims"].values()),
              "+", sum(len(x["poe"]) for x in p["prims"].values()), "vert +", sum(len(x["novos_vertices"]) for x in p["prims"].values()))
    print("lascas < 1 mm2:", round(perdido * 1e6, 3), "mm2; sobra triangulada = sobra:", round(sum(r["area_sobra"] for r in rel), 4), round(sum(r["area_tris"] for r in rel), 4))
