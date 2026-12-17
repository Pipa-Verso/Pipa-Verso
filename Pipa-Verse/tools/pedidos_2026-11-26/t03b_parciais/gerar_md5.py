# Grava md5.json: md5 de PARTIDA (projeto atual = depois do T03) e FINAL (copia testada em final/) de cada arquivo do plano.
# Tambem confere que TODA malha dos .asset finais abre no leitor e que os indices estao dentro do vertex buffer.
import os, json, hashlib, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import aplicar, malha, glbw
md5 = lambda p: hashlib.md5(open(p, "rb").read()).hexdigest()
etapas, _ = aplicar.carregar(); arqs = sorted(set().union(*[set(e) for e in etapas]))
base = json.load(open(os.path.join(AQUI, "base_md5.json")))
out = {}; nm = 0
for a in arqs:
    p0 = os.path.join(aplicar.PROJ, "Assets", a); p1 = os.path.join(AQUI, "final", "Assets", a)
    out[a] = dict(partida=md5(p0), final=md5(p1))
    if a in base: assert out[a]["partida"] == base[a]["depois_t03"], a
    if a.endswith(".asset"):
        t = open(p1, encoding="utf-8", newline="").read()
        for f, (i, j) in malha.indice_docs(t).items():
            m = malha.Malha(t[i:j]); nm += 1
            for s in range(len(m.subs)):
                tr = m.tris(s); assert not len(tr) or (tr.min() >= 0 and tr.max() < m.nv), (a, m.nome)
    else:
        G = glbw.Glb(p1)
        for no, l in G.prims.items():
            for si in range(len(l)):
                pr = G.prim(no, si); n = len(G.acc(pr["attributes"]["POSITION"]))
                assert all(len(G.acc(x)) == n for x in pr["attributes"].values()) and G.acc(pr["indices"]).max() < n, (a, no)
json.dump(out, open(os.path.join(AQUI, "md5.json"), "w"), indent=1)
print(len(out), "arquivos; malhas .asset finais abertas e conferidas:", nm, "; 3 .glb conferidos (acessores e indices)")
print("dos 19 arquivos do T03 no plano, md5 de partida = depois_t03:", sum(a in base for a in arqs))
