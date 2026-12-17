# P05 (24/11): confere TODOS os cabos do obstaculos_pipa (PVOB1) contra a SUPERFÍCIE (triângulos) da malha visível do fio,
# no estado final dos setores (simular_HI = remendo d19df38e8). A linha de obstáculo é amostrada a cada 5 cm; para cada amostra,
# distância exata ao triângulo mais perto (candidatos: 32 centróides mais próximos). Distância a VÉRTICE engana: os anéis do tubo
# ficam a 1–2 m um do outro, então o meio do vão fica 25–76 cm do vértice mais perto mesmo encostado no fio (medida do P07 de 24/11).
# Uso: python conferir_obstaculos.py [arquivo.bytes]   Saída: medidas/obstaculos_x_malha.txt
import guarda_pesado   # 26/11: não roda com trava/Unity de outro (regra do coordenador)
import sys, io, contextlib, numpy as np
from scipy.spatial import cKDTree
from asset_mesh import dist_ponto_tri
exec(open("obstaculos_disco.py", encoding="utf-8").read().split("# estado final simulado")[0])
ARQ = sys.argv[1] if len(sys.argv) > 1 else "obstaculos_pipa_P05.bytes"
src = open("simular_HI.py", encoding="utf-8").read().split("depois = medir(cabos)")[0]
ns = {}
with contextlib.redirect_stdout(io.StringIO()): exec(src, ns)
cabos, t = ns["cabos"], ns["ns"]["t"]; malha_tri = ns["ns"]["malha_tri"]
import os as _os, sys as _sys
OPS = _os.environ.get("OPS")   # 26/11: fios como ficarão depois do remendo (ex.: OPS=patch_ops_isolador.txt)
if OPS:
    import ops_def; _n = ops_def.aplicar(cabos, OPS); print(f"operações de {OPS}: {_n} cabos deformados", file=_sys.stderr)
ref = {(o["nome"], o["cena"]): o["malha"] for o in t if o["raiz_fio"] and o["malha"]}
A, B, C, dono = [], [], [], []
for c in cabos:
    m = ref.get((c["nome"], c["cena"]))
    if m is None: continue
    _, P, T = malha_tri(m); W = c["W"]
    if T is None or len(T) == 0 or len(P) != len(W): continue
    T = np.asarray(T); A.append(W[T[:, 0]]); B.append(W[T[:, 1]]); C.append(W[T[:, 2]]); dono += [c["nome"]] * len(T)
A, B, C = np.vstack(A), np.vstack(B), np.vstack(C); dono = np.array(dono)
# candidatos: pontos a cada 25 cm sobre cada triângulo (busca por raio, não pelos k mais perto: o centróide/k=32 errava: triângulo de 2 m ao lado de um fio denso some dos 32
# mais perto — deu 60 cm onde o exaustivo dá 1,0 cm)
amos, tri = [(A + B + C) / 3, A, B, C], [np.arange(len(A))] * 4   # centróide + os 3 vértices + pontos nas arestas
for X, Y in ((A, B), (B, C), (A, C)):
    L = np.linalg.norm(Y - X, axis=1); n = np.ceil(L / 0.25).astype(int)
    for k in range(1, int(n.max())):
        m = n > k; amos.append(X[m] + (Y[m] - X[m]) * (k / n[m])[:, None]); tri.append(np.nonzero(m)[0])
amos = np.vstack(amos); tri = np.concatenate(tri); kd = cKDTree(amos)
postes, fios = ler(ARQ)
res = []
for i, l in enumerate(fios):
    seg = [l[j] + (l[j + 1] - l[j]) * s for j in range(len(l) - 1) for s in np.linspace(0, 1, max(2, int(np.ceil(np.linalg.norm(l[j + 1] - l[j]) / 0.05)) + 1))]
    S = np.array(seg)
    # TODOS os triângulos com amostra a <= 30 cm de algum ponto da linha (ponto a <= 5 cm da superfície tem amostra a <= ~15 cm)
    viz = kd.query_ball_point(S, r=0.30); cand = np.unique(tri[np.concatenate([np.asarray(v, int) for v in viz])]) if any(len(v) for v in viz) else np.array([], int)
    if len(cand) == 0: res.append((i, 9.99, 9.99, "-", S[0])); continue
    d = np.array([dist_ponto_tri(q, A[cand], B[cand], C[cand]).min() for q in S]); d[[len(v) == 0 for v in viz]] = np.maximum(d[[len(v) == 0 for v in viz]], 0.30)
    j = int(d.argmax()); res.append((i, float(d.max()), float(np.median(d)), dono[cand[np.argmin(dist_ponto_tri(S[j], A[cand], B[cand], C[cand]))]], S[j]))
import json
oo, ofo = ler("antes/obstaculos_pipa_3010.bytes"); velhos = set(l.astype(np.float32).tobytes() for l in ofo)
mant = set(i for i, l in enumerate(fios) if l.astype(np.float32).tobytes() in velhos)   # linhas que ficaram do arquivo de 30/10
json.dump([dict(linha=i, max=mx, med=md, perto=str(n), ponto=[float(x) for x in p], mantida=i in mant) for i, mx, md, n, p in res], open("medidas/obstaculos_x_malha.json", "w"), indent=0)
res = [r for r in res if r[0] not in mant]
res.sort(key=lambda r: -r[1]); d = np.array([r[1] for r in res])
out = [f"arquivo {ARQ}: {len(postes)} postes, {len(fios)} cabos; malha visível: {len(A)} triângulos de {len(set(dono))} cabos",
       f"distância máx. linha de obstáculo × superfície do fio visível (amostra a cada 5 cm): mediana {np.median(d)*100:.1f} cm, máx {d.max()*100:.1f} cm",
       f"{len(mant)} linhas mantidas do arquivo de 30/10 (linha de transmissão, conferidas à parte) | {len(res)} linhas da rede (P05):",
       f"cabos > 5 cm: {(d > 0.05).sum()} | > 15 cm: {(d > 0.15).sum()} | > 1 m: {(d > 1).sum()}", "piores 15:"]
out += [f"  linha {i}: máx {mx*100:.1f} cm (mediana {md*100:.1f}) em {np.round(p,2)} perto de {n}" for i, mx, md, n, p in res[:15]]
open("medidas/obstaculos_x_malha.txt", "w", encoding="utf-8").write("\n".join(out) + "\n"); print("\n".join(out))
