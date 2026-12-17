# Passo 2: cada .glb usado na cena, analisado inteiro no espaço do arquivo (todas as peças juntas, como é instanciado).
import numpy as np, os, sys, pickle
from collections import defaultdict
import glb, duplicadas
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
lista = [l.split(" ", 1)[1].strip() for l in open("glbs_usados.txt", encoding="utf-8") if l.strip().endswith(".glb")]
if len(sys.argv) > 1: lista = [l for l in lista if any(a in l for a in sys.argv[1:])]
res = {}
for rel in lista:
    pecas = glb.triangulos(os.path.join(ASSETS, rel))
    if not pecas: continue
    T = np.concatenate([p["tris"] for p in pecas])
    D = np.concatenate([np.full(len(p["tris"]), k) for k, p in enumerate(pecas)])
    # escala da casa: unidade do arquivo pode não ser metro -> tolerância relativa ao tamanho
    tam = np.ptp(T.reshape(-1, 3), axis=0).max()
    esc = 1.0 if tam < 300 else tam / 30.0
    pares, nn, ar = duplicadas.achar(T, D, tol_d=0.012 * esc, celula=2.0 * esc, area_min=0.01 * esc * esc)
    mesma = defaultdict(lambda: [0, 0.0]); entre = defaultdict(lambda: [0, 0.0])
    for i, j, a in pares:
        k = (D[i],) if D[i] == D[j] else tuple(sorted((D[i], D[j])))
        r = (mesma if len(k) == 1 else entre)[k]; r[0] += 1; r[1] += a / (esc * esc)
    res[rel] = dict(pecas=[{k: v for k, v in p.items() if k != "tris"} for p in pecas], pares=pares, esc=esc, D=D)
    tot = sum(v[1] for v in mesma.values()) + sum(v[1] for v in entre.values())
    print(f"### {rel}  tris={len(T)}  pares={len(pares)}  área={tot:.2f} m2(arquivo/esc²) esc={esc:.3g}", flush=True)
    for k, (n, a) in sorted(mesma.items(), key=lambda x: -x[1][1])[:8]:
        p = pecas[k[0]]; print(f"   MESMA {n:4d} pares {a:8.2f}  {p['no']} [{p['malha']}/{p['prim']}] mat={p['material']}")
    for k, (n, a) in sorted(entre.items(), key=lambda x: -x[1][1])[:8]:
        p, q = pecas[k[0]], pecas[k[1]]
        print(f"   ENTRE {n:4d} pares {a:8.2f}  {p['no']} [{p['material']}]  X  {q['no']} [{q['material']}]")
pickle.dump(res, open("res_glb.pkl", "wb"))
