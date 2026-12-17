# Passo 4: recorte das sobreposicoes PARCIAIS (pares_base.json) -> plano.json (o que o aplicador grava, malha por malha).
# Regra (pintor ao contrario): em cada par, a face de MENOR posto e recortada pelo contorno da(s) de maior posto que a sobrepoem.
#   F_nova = F - uniao(G de posto maior que sobrepoem F), no plano de F; a sobra e triangulada (Delaunay restrito).
#   Uniao final = F u uniao(G) = igual a antes -> nao abre buraco; F_nova nao toca G -> nao sobra area sobreposta.
# Posto (maior = fica): malha que nao pode ser editada (.glb, ou .asset compartilhada num par ENTRE objetos) > prioridade do
#   nome (laje/telhado 9 > piso 8 > ponte/passarela/patamar 7 > corpo 6 > escada 5 > outros 3 > paredes/tijolo/pedras/alvenaria 1,
#   mesma tabela do T03) > area da face > ordem fixa (objeto, submalha, triangulo).
# Vertice novo = coordenada baricentrica no triangulo ORIGINAL (posicao, normal, tangente, uv interpolados): fica no mesmo plano,
#   dentro do triangulo, mesma submalha/material. Canto que coincide com vertice original reusa o vertice original.
import os, sys, json, numpy as np, shapely
from collections import defaultdict
from shapely.geometry import Polygon
from shapely.ops import unary_union
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "t03_faces_predios"))
import malha, deteccao
ETAPA = int(os.environ.get("ETAPA", "1"))   # 1: pares da base (>= 1 cm2); 2: o que sobrou no final da etapa 1 (>= 1 mm2)
SLIVER = 1e-12  # m2: TODA sobra vira triangulo (1a versao descartava < 1 mm2 e isso abria fresta); so o degenerado sai

def prio(nome):
    n = nome.lower()
    for k, v in (("laje", 9), ("telhad", 9), ("piso", 8), ("ponte", 7), ("passarela", 7), ("patamar", 7), ("corpo", 6), ("escada", 5)):
        if k in n: return v
    for k in ("paredes", "tijolo", "pedras", "alvenaria"):
        if k in n: return 1
    return 3

def main():
    objs = json.load(open(os.path.join(AQUI, "objetos.json"), encoding="utf-8"))["objetos"]
    pares = json.load(open(os.path.join(AQUI, "pares_base.json" if ETAPA == 1 else "pares_final_mm.json")))
    L = deteccao.Leitor("base" if ETAPA == 1 else "final"); cache = {}
    def malha_de(o):
        k = (o["arquivo"], o["fid"])
        if k not in cache:
            if o["arquivo"].endswith(".asset"):
                L.asset(o["arquivo"], o["fid"]); t, docs = L.txt[o["arquivo"]]
                f = malha.achar_doc(docs, o["fid"]); m = malha.Malha(t[docs[f][0]:docs[f][1]])
                cache[k] = dict(m=m, pos=m.pos(), tris=[m.tris(s) for s in range(len(m.subs))])
            else:
                _, subs = L.glb(o["arquivo"], o["caminho"].rsplit("/", 1)[1]); cache[k] = dict(m=None, sub_pos=subs)
        return cache[k]
    def local(F):
        d = malha_de(objs[F[0]])
        if d["m"] is None: return None, d["sub_pos"][F[1]][F[2]]
        ids = d["tris"][F[1]][F[2]]; return ids, d["pos"][ids]
    def mundo(F):
        M = np.array(objs[F[0]]["M"]); _, p = local(F)
        return (np.c_[p, np.ones(3)] @ M.T)[:, :3]
    viz = defaultdict(set)
    for p in pares:
        A = (p["a"], p["sa"], p["ta"]); B = (p["b"], p["sb"], p["tb"]); viz[A].add(B); viz[B].add(A)
    mesma_malha = lambda F, G: (objs[F[0]]["arquivo"], objs[F[0]]["fid"]) == (objs[G[0]]["arquivo"], objs[G[0]]["fid"])
    def editavel(F, G):
        o = objs[F[0]]
        if not o["arquivo"].endswith(".asset"): return False
        return o["usos"] == 1 or F[0] == G[0]
    areas = {}
    def area(F):
        if F not in areas: w = mundo(F); areas[F] = 0.5 * np.linalg.norm(np.cross(w[1] - w[0], w[2] - w[0]))
        return areas[F]
    def area_local(F):
        _, p = local(F); return 0.5 * np.linalg.norm(np.cross(p[1] - p[0], p[2] - p[0]))
    def posto(F, G):
        # par dentro do mesmo objeto: so dados LOCAIS (igual em toda instancia de malha compartilhada); entre objetos: mundo
        a = round(area_local(F), 6) if F[0] == G[0] else round(area(F), 6)
        return (0 if editavel(F, G) else 1, prio(objs[F[0]]["caminho"].rsplit("/", 1)[1]), a, 0 if F[0] == G[0] else -F[0], -F[1], -F[2])
    corta = defaultdict(list); sem_saida = []
    for F, Gs in viz.items():
        for G in Gs:
            if posto(F, G) < posto(G, F):
                if posto(F, G)[0] == 1: sem_saida.append((F, G))
                else: corta[F].append(G)
    plano = {}; rel = []; perdido = 0.0
    por_malha = defaultdict(list)
    # malha compartilhada: junta as coberturas locais vistas em TODAS as instancias (o par pode passar do limite de 1 cm2 so em algumas)
    cob_local = defaultdict(set)
    for F, Gs in corta.items():
        if objs[F[0]]["usos"] > 1:
            for G in Gs: cob_local[(objs[F[0]]["arquivo"], objs[F[0]]["fid"], F[1], F[2])].add((G[1], G[2]))
    for F, Gs in corta.items():
        o = objs[F[0]]
        if o["usos"] > 1: Gs = [(F[0], s, t) for s, t in sorted(cob_local[(o["arquivo"], o["fid"], F[1], F[2])])]
        por_malha[(o["arquivo"], o["fid"])].append((F, Gs))
    for (arq, fid), lst in sorted(por_malha.items()):
        d = malha_de(objs[lst[0][0][0]]); m = d["m"]; nv = m.nv
        novos_v = []; vidx = {}; tira = defaultdict(set); poe = defaultdict(list); feito = set()
        usuarios = {F[0] for F, _ in lst}
        assert len(usuarios) == 1 or all(F[0] == G[0] for F, Gs in lst for G in Gs), (arq, fid, "compartilhada com recorte entre objetos")
        for F, Gs in sorted(lst):
            if (F[1], F[2]) in feito: continue      # malha compartilhada: recorte interno, o mesmo para todos os usuarios
            feito.add((F[1], F[2]))
            ids, pl = local(F); W = mundo(F)
            n = np.cross(W[1] - W[0], W[2] - W[0]); n /= np.linalg.norm(n)
            u = np.cross(n, [0, 0, 1.0]) if abs(n[2]) < 0.9 else np.cross(n, [1.0, 0, 0]); u /= np.linalg.norm(u); v = np.cross(n, u)
            o0 = W.mean(0); P2 = lambda X: np.c_[(X - o0) @ u, (X - o0) @ v]
            f2 = P2(W); pf = Polygon(f2)
            resto = pf.difference(unary_union([Polygon(P2(mundo(G))).buffer(0) for G in Gs]))
            polys = [g for g in getattr(resto, "geoms", [resto]) if isinstance(g, Polygon) and not g.is_empty]
            bons = [g for g in polys if g.area >= SLIVER]; perdido += sum(g.area for g in polys if g.area < SLIVER)
            tira[F[1]].add(F[2])
            Ti = np.linalg.inv(np.array([[f2[0, 0] - f2[2, 0], f2[1, 0] - f2[2, 0]], [f2[0, 1] - f2[2, 1], f2[1, 1] - f2[2, 1]]]))
            nl = np.cross(pl[1] - pl[0], pl[2] - pl[0]); feitas = 0.0
            for g in bons:
                for t in shapely.constrained_delaunay_triangles(g).geoms:
                    c = np.array(t.exterior.coords)[:3]
                    if t.area < 1e-12: perdido += t.area; continue
                    vs = []; ws = []
                    for q in c:
                        l12 = Ti @ (q - f2[2]); w = np.clip([l12[0], l12[1], 1 - l12.sum()], 0, 1); w = w / w.sum()
                        j = int(np.argmax(w)); ws.append(w)
                        if w[j] > 1 - 1e-7: vs.append(int(ids[j])); continue
                        key = (F[1], F[2], round(float(q[0]), 7), round(float(q[1]), 7))
                        if key not in vidx:
                            vidx[key] = nv + len(novos_v); novos_v.append([int(ids[0]), int(ids[1]), int(ids[2])] + [float(x) for x in w])
                        vs.append(vidx[key])
                    if len(set(vs)) < 3: perdido += t.area; continue
                    q3 = [w @ pl for w in ws]
                    if np.dot(np.cross(q3[1] - q3[0], q3[2] - q3[0]), nl) < 0: vs = [vs[0], vs[2], vs[1]]
                    poe[F[1]].append(vs); feitas += t.area
            rel.append(dict(objeto=objs[F[0]]["caminho"], malha=m.nome, arquivo=arq, face=list(F), area_antes=round(pf.area, 5),
                            area_sobra=round(sum(g.area for g in bons), 5), area_tris=round(feitas, 5),
                            cobre=sorted({objs[G[0]]["caminho"].rsplit("/", 1)[1] for G in Gs})))
        plano[f"{arq}|{fid}"] = dict(nome=m.nome, usuarios=objs[lst[0][0][0]]["usos"], novos_vertices=novos_v,
                                     tira={str(s): sorted(int(x) for x in v) for s, v in tira.items()}, poe={str(s): v for s, v in poe.items()})
    return plano, rel, perdido, sem_saida, objs

if __name__ == "__main__":
    plano, rel, perdido, sem, objs = main()
    suf = "" if ETAPA == 1 else "2"
    json.dump(plano, open(os.path.join(AQUI, f"plano{suf}.json"), "w", encoding="utf-8"), ensure_ascii=False)
    json.dump(dict(faces=rel, sem_saida=[[objs[F[0]]["caminho"], objs[G[0]]["caminho"], list(F), list(G)] for F, G in sem]),
              open(os.path.join(AQUI, f"recorte{suf}_relatorio.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print("malhas:", len(plano), "faces recortadas:", len(rel), "vertices novos:", sum(len(p["novos_vertices"]) for p in plano.values()),
          "tri tirados:", sum(len(v) for p in plano.values() for v in p["tira"].values()), "tri postos:", sum(len(v) for p in plano.values() for v in p["poe"].values()))
    print("area das faces recortadas antes:", round(sum(r["area_antes"] for r in rel), 3), "sobra:", round(sum(r["area_sobra"] for r in rel), 3),
          "triangulada:", round(sum(r["area_tris"] for r in rel), 3), "lascas < 1 mm2 descartadas:", round(perdido * 1e6, 2), "mm2")
    print("pares sem saida (as duas nao editaveis):", len(sem))
