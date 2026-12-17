# Preenche as frestas entre superfícies pavimentadas (07/10/2026, Eduardo #1: calçadas com cunhas/frestas). Do mapa de pavimento
# medido no jogo (unity/pavimento.bin, 0,5 m): fresta = o que o fechamento morfológico de 2 m cobre e não é pavimento (faixas de
# até ~4 m entre calçada, lote, piso de bairro). Malha de calçada na altura dos vizinhos (média ponderada pela distância).
# Saída: unity/frestas.bin (vértices x, y, z Unity + triângulos) para importar_frestas.cs.
import struct, os, numpy as np
from scipy import ndimage
PASTA = os.path.dirname(os.path.abspath(__file__)); U = os.path.join(PASTA, "unity")
with open(os.path.join(U, "pavimento.bin"), "rb") as f:
    X0, Z0, S = struct.unpack("<fff", f.read(12)); NX, NZ = struct.unpack("<ii", f.read(8))
    A = np.frombuffer(f.read(NX * NZ * 4), np.float32).reshape(NZ, NX)
    CHAO = np.frombuffer(f.read(NX * NZ), np.uint8).reshape(NZ, NX).astype(bool)
    MAT = np.frombuffer(f.read(NX * NZ * 2), np.int16).reshape(NZ, NX)
pav = ~np.isnan(A)
K = int(round(0.5 / S))                               # 08/10: grade pode ser 0,25 m — vizinhanças em metros, não em células
r = 4 * K                                                  # 4 células = 2 m de raio: fecha frestas de até ~4 m
est = ndimage.generate_binary_structure(2, 1)
fech = ndimage.binary_closing(pav, structure=est, iterations=r)
fresta = fech & ~pav & CHAO              # só o gramado de baixo da cidade (canteiro, praça, parque ficam)
# não cobrir área grande de grama (praça, parque, canteiro largo): fica só o que some com abertura de 3 m (é estreito)
largo = ndimage.binary_opening(fresta, structure=est, iterations=6 * K)
fresta &= ~largo
# valas de piso velho (sobra de asfalto antigo, mais baixa que os dois lados por > 6 cm): também entram
Az = np.nan_to_num(A, nan=-9)
vala = np.zeros_like(pav)
for r_ in range(1, 3 * K + 1):
    for ax in (0, 1):
        a1 = np.roll(Az, r_, axis=ax); a2 = np.roll(Az, -r_, axis=ax)
        vala |= pav & (a1 - Az > 0.06) & (a2 - Az > 0.06) & (a1 - Az < 0.5) & (a2 - Az < 0.5)
vala = ndimage.binary_dilation(vala, iterations=1) & pav & (ndimage.maximum_filter(Az, size=6 * K + 1) - Az > 0.04)
alto = ndimage.maximum_filter(np.where(pav, Az, -9), size=6 * K + 1)
fresta_v = vala
lab, n = ndimage.label(fresta)
tam = ndimage.sum(fresta, lab, range(1, n + 1))
# altura: vizinho pavimentado mais próximo (transformada de distância com índice)
_, (iz, ix) = ndimage.distance_transform_edt(~pav, return_indices=True)
H = A[iz, ix]
Mviz = MAT[iz, ix]                                         # material do pavimento mais próximo: a fresta continua a superfície vizinha
# a malha entra 1 célula por baixo do pavimento vizinho (1,5 cm abaixo dele): a borda em escada da grade fica escondida
borda = ndimage.binary_dilation(fresta, structure=np.ones((3, 3), bool)) & pav
# 07/10 (auditoria de z-fighting): 0,5–1,5 cm abaixo do vizinho piscava de longe — fresta 2 cm, borda escondida 5 cm abaixo
Hf = np.where(fresta, H - 0.004, np.where(borda, A - 0.05, np.nan))   # 08/10: 2 cm virava canaleta escura visível; 4 mm não pisca (D32 invertido) e não se vê
# vala de piso velho: sobe até o vizinho mais baixo dos lados altos (−0,5 cm)
# 08/10: o "lado alto" é o menor vizinho que está ACIMA da vala (> 6 cm) — antes era o menor vizinho de todos, que podia ser a
# rua ao lado (cota 0) e a tampa ficava lá embaixo (tira escura entre as calçadas do Parque)
lado_alto = np.full(Az.shape, 99.0, np.float32); base_ = np.where(pav & ~fresta_v, Az, -9.0).astype(np.float32)
for dj in range(-3 * K, 3 * K + 1):
    for di in range(-3 * K, 3 * K + 1):
        if di == 0 and dj == 0: continue
        v = np.roll(np.roll(base_, dj, axis=0), di, axis=1)
        lado_alto = np.where((v > Az + 0.06) & (v < lado_alto), v, lado_alto)
Hf = np.where(fresta_v & np.isnan(Hf), np.minimum(lado_alto, alto) - 0.004, Hf)
# nunca a menos de 2 cm de piso vizinho (a célula de 0,5 m pode pegar a borda de outro piso por baixo: z-fight)
Amin = ndimage.minimum_filter(np.where(pav & ~fresta_v, A, 99.0), size=3)          # a vala não conta (é o que se está tampando)
Hf = np.where(~np.isnan(Hf) & ~borda & ~fresta_v, np.minimum(Hf, Amin - 0.004), Hf)
BORDA = borda & ~fresta & ~fresta_v
fresta = fresta | borda | fresta_v
Mf = np.where(fresta & pav, MAT, Mviz)                     # borda e vala de piso: material da própria célula
# malha: um quadrado por célula, vértices compartilhados (altura média das células em volta do vértice)
V = {}; T = []
def vid(i, j):
    k = (i, j)
    if k not in V:
        viz = [(ii, jj) for ii, jj in ((i - 1, j - 1), (i, j - 1), (i - 1, j), (i, j)) if 0 <= ii < NX and 0 <= jj < NZ and not np.isnan(Hf[jj, ii])]
        # 08/10: vértice que toca célula de fresta fica na altura da fresta (a borda escondida, 5 cm abaixo, afundava a beira = canaleta)
        fr = [Hf[jj, ii] for ii, jj in viz if not BORDA[jj, ii]]
        hs = fr if fr else [Hf[jj, ii] for ii, jj in viz]
        V[k] = (len(V), (X0 + i * S, float(np.min(hs)), Z0 + j * S))
    return V[k][0]
js, is_ = np.nonzero(fresta)
for j, i in zip(js, is_):
    a, b, c, d = vid(i, j), vid(i + 1, j), vid(i + 1, j + 1), vid(i, j + 1)
    T += [(a, c, b, int(Mf[j, i])), (a, d, c, int(Mf[j, i]))]
verts = [None] * len(V)
for k, (ix_, p) in V.items(): verts[ix_] = p
with open(os.path.join(U, "frestas.bin"), "wb") as f:
    f.write(struct.pack("<ii", len(verts), len(T))); f.write(np.array(verts, np.float32).tobytes()); f.write(np.array(T, np.int32).tobytes())
print("materiais:", sorted(set(t[3] for t in T)))
print(f"frestas: {n} manchas, {int(fresta.sum()) * S * S:.0f} m², malha {len(verts)} vértices {len(T)} triângulos")
if os.environ.get("DEPURA"):
    i = int((681.2 - X0) / S); j = int((211.5 - Z0) / S)
    np.set_printoptions(linewidth=250, precision=3, suppress=True)
    print("vala", fresta_v[j, i - 3:i + 4]); print("borda", BORDA[j, i - 3:i + 4]); print("Hf", Hf[j, i - 3:i + 4]); print("lado_alto", lado_alto[j, i - 3:i + 4])
