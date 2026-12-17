# L08: conta postes/fios de um obstaculos_pipa.bytes (formato PVOB1 do p05_obstaculos_gerar.cs) e, com a lista do L08,
# quantos fios ainda têm ponta numa das paredes dos ramais apagados (tem de dar 0 depois).
import struct, sys, os, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
def ler(f):
    b = open(f, "rb").read(); assert b[:5] == b"PVOB1"; o = 5
    n = struct.unpack_from("<i", b, o)[0]; o += 4; P = np.frombuffer(b, "<f4", n * 5, o).reshape(n, 5); o += n * 20
    m = struct.unpack_from("<i", b, o)[0]; o += 4; F = []
    for _ in range(m):
        k = struct.unpack_from("<i", b, o)[0]; o += 4; F.append(np.frombuffer(b, "<f4", k * 3, o).reshape(k, 3)); o += k * 12
    return P, F
paredes = []
for l in open(os.path.join(AQUI, "l08_ramais_apagar.txt"), encoding="utf-8"):
    c = l.split("(")[1].split(")")[0].split(";"); paredes.append([float(x) for x in c])
paredes = np.array(paredes)
for f in sys.argv[1:]:
    P, F = ler(f)
    pontas = np.array([p for l in F for p in (l[0], l[-1])])
    d = np.min(np.linalg.norm(pontas[:, None, :] - paredes[None, :, :], axis=2), axis=1)
    print(f"{os.path.basename(f)}: postes {len(P)}, fios {len(F)}, pontas a <= 0,5 m da parede de um ramal apagado: {int((d <= 0.5).sum())}")
