# P07 (24/11): teste da peça em REPOUSO pelo disco (asset YAML do Unity), o mesmo teste do Play: vértices do braço (sem a costura e
# vizinhos de 1 aresta) dentro da superfície do tronco da MESMA malha, por número de voltas (winding) > 0,5. Braço/tronco pelo osso de
# maior peso: a posição do osso vem da bindpose (inversa); braço = osso a > 0,17 m do meio (x), tronco = osso a < 0,10 m do meio e
# acima de 0,85 m. Uso: python repouso_disco.py <arquivo.asset>
import sys, re, struct, numpy as np
txt = open(sys.argv[1], encoding="utf-8").read()
def campo(n): return re.search(r"\n\s*" + n + r":\s*([0-9a-f]+)", txt).group(1)
nv = int(re.search(r"m_VertexCount: (\d+)", txt).group(1))
# bindposes
bp = []
for m in re.finditer(r"- e00: (\S+)\n\s*e01: (\S+)\n\s*e02: (\S+)\n\s*e03: (\S+)\n\s*e10: (\S+)\n\s*e11: (\S+)\n\s*e12: (\S+)\n\s*e13: (\S+)\n\s*e20: (\S+)\n\s*e21: (\S+)\n\s*e22: (\S+)\n\s*e23: (\S+)\n\s*e30: (\S+)\n\s*e31: (\S+)\n\s*e32: (\S+)\n\s*e33: (\S+)", txt):
    bp.append(np.array([float(x) for x in m.groups()]).reshape(4, 4))
posOsso = np.array([np.linalg.inv(M)[:3, 3] for M in bp])
data = bytes.fromhex(campo("_typelessdata")); ib = bytes.fromhex(campo("m_IndexBuffer"))
s0 = 40; s1 = 20; off1 = nv * s0; off1 = (off1 + 15) // 16 * 16; off2 = off1 + nv * s1; off2 = (off2 + 15) // 16 * 16
pos = np.array([struct.unpack_from("<3f", data, i * s0) for i in range(nv)])
pes = np.array([struct.unpack_from("<4H", data, off2 + i * 16) for i in range(nv)], float) / 65535.0
ind = np.array([struct.unpack_from("<4H", data, off2 + i * 16 + 8) for i in range(nv)])
tri = np.array(struct.unpack_from("<%dH" % (len(ib) // 2), ib)).reshape(-1, 3)
dom = ind[np.arange(nv), np.argmax(pes, 1)]; po = posOsso[dom]
cls = np.zeros(nv, int); cls[np.abs(po[:, 0]) > 0.17] = 1; cls[(np.abs(po[:, 0]) < 0.10) & (po[:, 1] > 0.85)] = 2
c = cls[tri]; cost = np.zeros(nv, bool)
mix = (c == 1).any(1) & (c == 2).any(1); cost[tri[mix].ravel()] = True
viz = cost.copy(); viz[tri[cost[tri].any(1)].ravel()] = True
T = tri[(c == 2).all(1)]; A, B, C = pos[T[:, 0]], pos[T[:, 1]], pos[T[:, 2]]
dentro = []
for i in np.where((cls == 1) & ~viz)[0]:
    a, b, cc = A - pos[i], B - pos[i], C - pos[i]
    la, lb, lc = np.linalg.norm(a, axis=1), np.linalg.norm(b, axis=1), np.linalg.norm(cc, axis=1)
    num = np.einsum("ij,ij->i", a, np.cross(b, cc)); den = la * lb * lc + np.einsum("ij,ij->i", a, b) * lc + np.einsum("ij,ij->i", a, cc) * lb + np.einsum("ij,ij->i", b, cc) * la
    w = (2 * np.arctan2(num, den)).sum() / (4 * np.pi)
    if abs(w) > 0.5: dentro.append((i, float(np.min(np.linalg.norm(pos[cls == 2] - pos[i], axis=1)))))
print(f"{sys.argv[1].split('/')[-1]}: {nv} vértices, {len(bp)} ossos; braço {int((cls==1).sum())}, tronco {int((cls==2).sum())}, costura+1 aresta {int(viz.sum())}")
print(f"EM REPOUSO: {len(dentro)} vértices do braço dentro do tronco; prof máx {max([d for _, d in dentro], default=0)*1000:.1f} mm; índices {[i for i, _ in dentro][:20]}")
