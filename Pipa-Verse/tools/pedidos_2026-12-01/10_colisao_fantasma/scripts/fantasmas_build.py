# "_colisor" do núcleo da BUILD (cópia Web) cujo objeto de origem na cena fonte está DESLIGADO (ou com o colisor desligado):
# parede invisível no jogo compilado (o WebSetoresCenas.Separar não tem a correção o12l de 15/11).
import sys, pickle, numpy as np, collections, importlib
import base
F = base.carregar(sys.argv[1]); from base import *
fGO, fTR, fCOL, fMF, fMR = GO, TR, COL, MF, MR
fG2T = dict(GO2TR)
fonte = collections.defaultdict(list)
for gid, g in fGO.items():
    tid = fG2T.get(gid)
    if not tid: continue
    p = np.array(mundo(tid)[0]); at = ativo_hier(tid)
    cols = [c for c in fCOL if c["go"] == gid]
    fonte[g["nome"]].append((p, at, cols, caminho(tid), fMR.get(gid)))
importlib.reload(base); base.carregar(sys.argv[2]); from base import *
res = collections.Counter(); lst = []
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or c["en"] == "0" or c["trig"] == "1": continue
    nome = GO[gid]["nome"]
    if not nome.endswith("_colisor") or not ativo_hier(tid): continue
    b = nome[:-len("_colisor")]; p = np.array(mundo(tid)[0])
    cand = [f for f in fonte.get(b, []) if np.linalg.norm(f[0]-p) < 0.06]
    if not cand: res["sem par na fonte"] += 1; continue
    if any(f[1] for f in cand):
        # o de origem está ligado; o colisor dele estava ligado?
        if all(all(cc["en"] == "0" for cc in f[2]) for f in cand if f[1]) and any(f[2] for f in cand if f[1]): res["origem ligada, colisor desligado"] += 1; lst.append(("COLISOR_DESLIGADO", b, p, cand[0][3], c["cls"]))
        else: res["ok (origem ligada)"] += 1
        continue
    res["ORIGEM DESLIGADA"] += 1; lst.append(("ORIGEM_DESLIGADA", b, p, cand[0][3], c["cls"]))
print(dict(res))
with open(sys.argv[3], "w", encoding="utf-8") as h:
    for k, b, p, cam, cls in sorted(lst, key=lambda a: (a[3].rsplit("/",1)[0], a[1])):
        h.write("%s\t%s\tx %.2f y %.2f z %.2f\tclasse %s\t%s\n" % (k, b, p[0], p[1], p[2], {"64":"MeshCollider","65":"Box","136":"Capsule","135":"Sphere"}.get(cls, cls), cam))
