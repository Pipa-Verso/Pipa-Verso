# (arquivo .glb, malha, primitiva) -> nós desenhados na cena (LOD0 e LOD1); usado para só cortar/cobrir com o que aparece.
import json, mundo, glbmap
from collections import defaultdict
it, _ = mundo.montar()
glbmap.CAMS.update(i["caminho"] for i in it)
r = defaultdict(set)
for i in it:
    if not i["arquivo"].endswith(".glb"): continue
    subs, prims = glbmap.malha_glb(i["arquivo"], i["caminho"])
    if prims: 
        for mi, pr in prims: r[i["arquivo"]].add(f"{mi},{pr}")
json.dump({k: sorted(v) for k, v in r.items()}, open("glb_renderizados.json", "w", encoding="utf-8"))
print(len(r), sum(len(v) for v in r.values()))
