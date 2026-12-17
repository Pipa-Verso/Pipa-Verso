# P07 / BUG-ROUPA-NPC-AXILA (25/11): validação FORA do Unity da correção de pesos da axila (AxilaRoupa) com os .obj por quadro.
# 1) Lê a peça em repouso (asset YAML: posições, pesos, índices, triângulos, bindposes).
# 2) Ajusta, por mínimos quadrados, uma transformação afim por osso que leva o repouso ao .obj posado (P_i = Σ_b w_ib·A_b·[r_i;1]).
#    O erro desse ajuste é informado: ele mede o quanto a validação é fiel (o repouso do asset não tem a forma do menino).
# 3) Mede a roupa (voltas, sem a costura + 1 aresta): no .obj de verdade, no posado reconstruído com os pesos de antes e com os
#    pesos corrigidos (mesma regra do AxilaRoupa.cs: manga a < Raio do tronco em repouso recebe até Forca dos pesos do tronco).
# Uso: python validar_axila_obj.py <asset> <obj> [Raio=0.04] [Forca=0.6]
import sys, re, struct, numpy as np
asset, obj = sys.argv[1], sys.argv[2]; RAIO = float(sys.argv[3]) if len(sys.argv) > 3 else 0.04; FORCA = float(sys.argv[4]) if len(sys.argv) > 4 else 0.6
txt = open(asset, encoding="utf-8").read()
def campo(n): return re.search(r"\n\s*" + n + r":\s*([0-9a-f]+)", txt).group(1)
nv = int(re.search(r"m_VertexCount: (\d+)", txt).group(1))
bp = [np.array([float(x) for x in m.groups()]).reshape(4, 4) for m in re.finditer(r"- e00: (\S+)\n\s*e01: (\S+)\n\s*e02: (\S+)\n\s*e03: (\S+)\n\s*e10: (\S+)\n\s*e11: (\S+)\n\s*e12: (\S+)\n\s*e13: (\S+)\n\s*e20: (\S+)\n\s*e21: (\S+)\n\s*e22: (\S+)\n\s*e23: (\S+)\n\s*e30: (\S+)\n\s*e31: (\S+)\n\s*e32: (\S+)\n\s*e33: (\S+)", txt)]
nb = len(bp); posOsso = np.array([np.linalg.inv(M)[:3, 3] for M in bp])
data = bytes.fromhex(campo("_typelessdata")); ib = bytes.fromhex(campo("m_IndexBuffer"))
# layout genérico pelos m_Channels (posição = canal 0, pesos = 12, índices = 13)
bloco = txt[txt.index("m_Channels:"):txt.index("m_DataSize:")]
ch = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", bloco)]
TAM = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
FMT = {0: "f", 1: "e", 2: "B", 4: "H", 6: "B", 8: "H", 10: "I"}
passo = {}
for s, o, f, d in ch:
    if d: passo[s] = max(passo.get(s, 0), o + TAM[f] * (d & 15))
ini = {}; pos = 0
for s in sorted(passo): pos = (pos + 15) // 16 * 16; ini[s] = pos; pos += passo[s] * nv
def ler(c):
    s, o, f, d = ch[c]; d &= 15
    return np.array([struct.unpack_from("<%d%s" % (d, FMT[f]), data, ini[s] + i * passo[s] + o) for i in range(nv)], float), f
R, _ = ler(0); R = R[:, :3]
W, fw = ler(12); I, _ = ler(13); I = I.astype(int)
if fw == 4: W = W / 65535.0
elif fw == 2: W = W / 255.0
W = W / W.sum(1, keepdims=True)
tri = np.array(struct.unpack_from("<%dH" % (len(ib) // 2), ib)).reshape(-1, 3)
P = np.array([[float(x) for x in l.split()[1:4]] for l in open(obj) if l.startswith("v ")])
assert len(P) == nv, (len(P), nv)
def denso(W, I):
    D = np.zeros((nv, nb))
    for k in range(4): np.add.at(D, (np.arange(nv), I[:, k]), W[:, k])
    return D
D0 = denso(W, I)
# 2) afim por osso: unknowns A (nb × 3 × 4); P = Σ_b D[i,b] · A_b · h_i   (h = [r;1])
H = np.hstack([R, np.ones((nv, 1))])                       # nv × 4
X = (D0[:, :, None] * H[:, None, :]).reshape(nv, nb * 4)   # nv × (nb·4)
A, *_ = np.linalg.lstsq(X, P, rcond=None)                  # (nb·4) × 3
def posar(D): return ((D[:, :, None] * H[:, None, :]).reshape(nv, nb * 4)) @ A
erro = np.linalg.norm(posar(D0) - P, axis=1)
# classes pela posição do osso dominante (braço: |x| > 0,17 m; tronco: |x| < 0,10 m e acima de 0,85 m)
dom = I[np.arange(nv), np.argmax(W, 1)]; po = posOsso[dom]
cls = np.zeros(nv, int); cls[np.abs(po[:, 0]) > 0.17] = 1; cls[(np.abs(po[:, 0]) < 0.10) & (po[:, 1] > 0.85)] = 2
c = cls[tri]; cost = np.zeros(nv, bool); cost[tri[((c == 1).any(1) & (c == 2).any(1))].ravel()] = True
viz = cost.copy(); viz[tri[cost[tri].any(1)].ravel()] = True
T = tri[(c == 2).all(1)]
def dentro(Q):
    A_, B_, C_ = Q[T[:, 0]], Q[T[:, 1]], Q[T[:, 2]]; tv = Q[cls == 2]; res = []
    for i in np.where((cls == 1) & ~viz)[0]:
        a, b, cc = A_ - Q[i], B_ - Q[i], C_ - Q[i]
        la, lb, lc = np.linalg.norm(a, axis=1), np.linalg.norm(b, axis=1), np.linalg.norm(cc, axis=1)
        num = np.einsum("ij,ij->i", a, np.cross(b, cc)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, cc) * lb + np.einsum("ij,ij->i", b, cc) * la
        if abs((2 * np.arctan2(num, den)).sum() / (4 * np.pi)) > 0.5: res.append((i, float(np.min(np.linalg.norm(tv - Q[i], axis=1)))))
    return res
# 3) a regra do AxilaRoupa nos pesos (em repouso)
D1 = D0.copy(); mud = 0; tvi = np.where(cls == 2)[0]
for i in np.where(cls == 1)[0]:
    d = np.linalg.norm(R[tvi] - R[i], axis=1); j = np.argmin(d)
    if d[j] >= RAIO: continue
    f = FORCA * (1 - d[j] / RAIO); row = (1 - f) * D0[i] + f * D0[tvi[j]]
    top = np.argsort(row)[::-1][:4]; nova = np.zeros(nb); nova[top] = row[top]; D1[i] = nova / nova.sum(); mud += 1
for nome, Q in (("obj de verdade", P), ("reconstruído, pesos de antes", posar(D0)), ("reconstruído, pesos CORRIGIDOS", posar(D1))):
    r = dentro(Q); print(f"{nome:32s}: {len(r):3d} vértices dentro, prof máx {max([x for _, x in r], default=0)*1000:5.1f} mm  {[i for i, _ in r][:12]}")
print(f"ajuste afim por osso: erro mediano {np.median(erro)*1000:.1f} mm, p95 {np.percentile(erro, 95)*1000:.1f} mm; vértices com peso novo: {mud}; Raio {RAIO} Forca {FORCA}")
# o que se vê: deslocamento dos vértices visíveis (fora da axila) entre antes e depois
desl = np.linalg.norm(posar(D1) - posar(D0), axis=1)
print(f"deslocamento pela correção: máx {desl.max()*1000:.1f} mm; vértices fora da zona corrigida que mexeram > 1 mm: {int(((desl > 0.001) & (D1 == D0).all(1)).sum())}")
