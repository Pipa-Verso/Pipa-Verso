# P07 / BUG-ROUPA-NPC-AXILA (25/11): régua NOVA do "deslocamento visível" da correção AxilaRoupa, FORA do Unity.
# A régua antiga (p07_medir.cs: vértice corrigido a > 2 cm do vértice de tronco mais perto) contava a própria dobra da axila.
# Esta: no MESMO quadro (.obj gravado, pesos de antes), reconstrói a peça com os pesos corrigidos (mesmo ajuste afim do
# validar_axila_obj.py) e mede só o que a câmera pode ver:
#   1) deslocamento de cada vértice VISÍVEL: visto de frente, trás, esquerda, direita, de baixo e de cima (câmera ortográfica),
#      não tapado pela própria peça (raio do vértice para a câmera não cruza nenhum triângulo da peça — o corpo fica DENTRO
#      dela, então a face interna da manga encostada no tronco sai como tapada) e com a face virada para a câmera;
#   2) diferença de SILHUETA nas mesmas vistas (contorno antes × depois, rasterizado a 1 mm, distância de Hausdorff).
#   Modo "interna": Força só nos vértices cuja normal aponta para o tronco (reduz a zona, se a parte visível andar > 10 mm).
#   Modo afinar (6º argumento, m): em vez de pesos, a manga fica mais fina por dentro no repouso.
# Uso: python regua_visivel.py <asset> <obj> [Raio=0.10] [Forca=0.9] [interna=0|1] [afinar_m=0]
import sys, numpy as np
from scipy.spatial import cKDTree
RAIO = float(sys.argv[3]) if len(sys.argv) > 3 else 0.10; FORCA = float(sys.argv[4]) if len(sys.argv) > 4 else 0.9
INTERNA = len(sys.argv) > 5 and sys.argv[5] == "1"
ENCOLHER = float(sys.argv[6]) if len(sys.argv) > 6 else 0.0   # m: em vez de pesos, afina a manga por DENTRO no repouso (face virada ao tronco)
_args = sys.argv[:]; sys.argv = sys.argv[:3] + [str(RAIO), str(FORCA)]
exec(open(__file__.replace("regua_visivel.py", "validar_axila_obj.py"), encoding="utf-8").read().split("# 3) a regra")[0])
sys.argv = _args
def normais(Q):
    fn = np.cross(Q[tri[:, 1]] - Q[tri[:, 0]], Q[tri[:, 2]] - Q[tri[:, 0]]); vn = np.zeros_like(Q)
    for k in range(3): np.add.at(vn, tri[:, k], fn)
    return vn / np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)
Q0 = posar(D0)
# referencial do corpo no quadro: lado = centro da manga de um lado − do outro; cima = y do mundo
ladoE = (cls == 1) & (posOsso[I[:, 0], 0] > 0); ladoD = (cls == 1) & (posOsso[I[:, 0], 0] < 0)
lat = P[ladoE].mean(0) - P[ladoD].mean(0); lat[1] = 0; lat /= np.linalg.norm(lat)
cima = np.array([0, 1., 0]); fr = np.cross(lat, cima); fr /= np.linalg.norm(fr)
VISTAS = {"frente": fr, "trás": -fr, "esquerda": lat, "direita": -lat, "de baixo": -cima, "de cima": cima}
centroT = P[cls == 2].mean(0)
# pesos corrigidos (regra do AxilaRoupa.cs); no modo interna só vértices da manga com a normal virada para o tronco
nP = normais(P); tvi = np.where(cls == 2)[0]; D1 = D0.copy(); mud = []
for i in np.where(cls == 1)[0]:
    d = np.linalg.norm(R[tvi] - R[i], axis=1); j = np.argmin(d)
    if d[j] >= RAIO: continue
    if INTERNA:
        para = P[tvi[np.argmin(np.linalg.norm(P[tvi] - P[i], axis=1))]] - P[i]
        if np.dot(nP[i], para) <= 0: continue
    f = FORCA * (1 - d[j] / RAIO); row = (1 - f) * D0[i] + f * D0[tvi[j]]
    top = np.argsort(row)[::-1][:4]; nova = np.zeros(nb); nova[top] = row[top]; D1[i] = nova / nova.sum(); mud.append(i)
if ENCOLHER > 0:
    # forma de repouso (25/11, 2ª versão): o que entra no tronco é a BARRIGA da manga do braço (embaixo do braço no repouso,
    # normal para baixo, 40–49 mm abaixo da pele do braço: a manga larga do moletom pendurada). Ela sobe em direção à pele do
    # braço até ENCOLHER, sem chegar a menos de 10 mm da pele (PELE_ASSET = malha da pele no mesmo repouso); queda suave pela
    # inclinação da normal; pesos ficam os de antes.
    import os
    if os.environ.get("COMBINAR") != "1": D1 = D0.copy(); mud = []   # COMBINAR=1: pesos do AxilaRoupa + barriga da manga
    nR = normais(R); R2 = R.copy()
    txtS = open(os.environ["PELE_ASSET"], encoding="utf-8").read()
    def _campoS(n): return re.search(r"\n\s*" + n + r":\s*([0-9a-f]+)", txtS).group(1)
    nvS = int(re.search(r"m_VertexCount: (\d+)", txtS).group(1)); dS = bytes.fromhex(_campoS("_typelessdata"))
    blS = txtS[txtS.index("m_Channels:"):txtS.index("m_DataSize:")]
    chS = [tuple(int(x) for x in m) for m in re.findall(r"stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", blS)]
    pS = {}
    for s_, o_, f_, d_ in chS:
        if d_: pS[s_] = max(pS.get(s_, 0), o_ + TAM[f_] * (d_ & 15))
    iS = {}; pp = 0
    for s_ in sorted(pS): pp = (pp + 15) // 16 * 16; iS[s_] = pp; pp += pS[s_] * nvS
    s0, o0, f0, d0 = chS[0]
    RS = np.array([struct.unpack_from("<3f", dS, iS[s0] + i * pS[s0] + o0) for i in range(nvS)])
    arv = cKDTree(RS); cimaBraco = (np.abs(posOsso[:, 0]) > 0.12) & (np.abs(posOsso[:, 0]) < 0.30)
    for i in np.where(cls == 1)[0]:
        if D0[i, cimaBraco].sum() < 0.5 or nR[i, 1] > -0.3: continue
        dist, j = arv.query(R[i]); f = min(1.0, (-nR[i, 1] - 0.3) / 0.4)
        anda = min(ENCOLHER * f, max(0.0, dist - 0.010))
        if anda <= 0: continue
        R2[i] = R[i] + (RS[j] - R[i]) / dist * anda; mud.append(i)
    H2 = np.hstack([R2, np.ones((nv, 1))]); Q1 = ((D1[:, :, None] * H2[:, None, :]).reshape(nv, nb * 4)) @ A
else: Q1 = posar(D1)
desl = np.linalg.norm(Q1 - Q0, axis=1)
P1 = P + (Q1 - Q0)                      # o quadro de verdade com só a diferença da correção somada
def visiveis(Q, d):
    n = normais(Q); A_, B_, C_ = Q[tri[:, 0]], Q[tri[:, 1]], Q[tri[:, 2]]; e1, e2 = B_ - A_, C_ - A_
    pv = np.cross(d, e2); det = np.einsum("ij,ij->i", e1, pv); ok = np.abs(det) > 1e-12; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
    cand = np.where(desl > 0.001)[0]; vis = np.zeros(nv, bool)
    for i in cand:
        o = Q[i] + d * 1e-4; s = o - A_; u = np.einsum("ij,ij->i", s, pv) * inv; qv = np.cross(s, e1); v = np.einsum("j,ij->i", d, qv) * inv
        t = np.einsum("ij,ij->i", e2, qv) * inv
        hit = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 2e-3) & ~(tri == i).any(1)
        vis[i] = not hit.any()
    # face virada para a câmera: a normal (orientada para fora do centro do tronco) olha para a câmera
    fora = np.sign(np.einsum("ij,ij->i", n, Q - centroT)); fora[fora == 0] = 1
    return vis & (np.einsum("ij,j->i", n * fora[:, None], d) > 0)
def mascara(Q, d, ox, oy, px=0.001):
    a = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a /= np.linalg.norm(a); b = np.cross(d, a)
    x = (Q @ a - ox) / px; y = (Q @ b - oy) / px; W_, H_ = int(x.max()) + 3, int(y.max()) + 3; M = np.zeros((H_, W_), bool)
    for t in tri:
        X_, Y_ = x[t], y[t]; x0, x1 = int(X_.min()), int(X_.max()) + 1; y0, y1 = int(Y_.min()), int(Y_.max()) + 1
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); den = (Y_[1] - Y_[2]) * (X_[0] - X_[2]) + (X_[2] - X_[1]) * (Y_[0] - Y_[2])
        if abs(den) < 1e-9: continue
        l1 = ((Y_[1] - Y_[2]) * (gx - X_[2]) + (X_[2] - X_[1]) * (gy - Y_[2])) / den; l2 = ((Y_[2] - Y_[0]) * (gx - X_[2]) + (X_[0] - X_[2]) * (gy - Y_[2])) / den
        dentro_ = (l1 >= 0) & (l2 >= 0) & (l1 + l2 <= 1); M[gy[dentro_], gx[dentro_]] = True
    return M
def contorno(M):
    e = M.copy(); e[1:-1, 1:-1] = M[1:-1, 1:-1] & ~(M[:-2, 1:-1] & M[2:, 1:-1] & M[1:-1, :-2] & M[1:-1, 2:]); return np.argwhere(e & M)
r0, r1 = dentro(P), dentro(P1)
print(f"Raio {RAIO} Força {FORCA}{' (só face interna)' if INTERNA else ''}{f' AFINAR manga por dentro {ENCOLHER*1000:.0f} mm' if ENCOLHER else ''}: {len(mud)} vértices com peso novo; roupa dentro do tronco: antes {len(r0)} ({max([x for _, x in r0], default=0)*1000:.1f} mm) -> depois {len(r1)} ({max([x for _, x in r1], default=0)*1000:.1f} mm); ajuste afim erro mediano {np.median(erro)*1000:.1f} mm")
print(f"  régua ANTIGA (todo vértice que mexeu): máx {desl.max()*1000:.1f} mm em {int((desl > 0.001).sum())} vértices")
pior = 0.0; piorS = 0.0
for nome, d in VISTAS.items():
    v0 = visiveis(P, d); v1 = visiveis(P1, d); v = v0 | v1; dv = desl[v].max() if v.any() else 0.0
    a = np.cross(d, [0, 1, 0]) if abs(d[1]) < 0.9 else np.cross(d, fr); a /= np.linalg.norm(a); b = np.cross(d, a)
    allQ = np.vstack([P, P1]); ox, oy = (allQ @ a).min() - 0.002, (allQ @ b).min() - 0.002
    c0, c1 = contorno(mascara(P, d, ox, oy)), contorno(mascara(P1, d, ox, oy))
    hs = max(cKDTree(c1).query(c0)[0].max(), cKDTree(c0).query(c1)[0].max()) * 1.0  # pixels de 1 mm
    pior = max(pior, dv); piorS = max(piorS, hs)
    print(f"  vista {nome:9s}: {int(v.sum()):4d} vértices corrigidos visíveis, deslocamento visível máx {dv*1000:5.1f} mm | silhueta: diferença máx {hs:5.1f} mm")
print(f"RESULTADO: deslocamento visível máx {pior*1000:.1f} mm, silhueta máx {piorS:.1f} mm (limite 10 mm) -> {'PASSA' if pior <= 0.010 and piorS <= 10 else 'NÃO PASSA'}; dentro depois: {len(r1)}")
